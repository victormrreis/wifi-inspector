using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace WiFiInspector.Services;

public sealed record IpDetails(string Name, string Mac, string? IPv4, string? IPv6, string? Gateway, IReadOnlyList<string> Dns, string? Dhcp, long SpeedBps);

public sealed record PingResult(string Name, string Target, int Sent, int Received, double AvgMs, double MinMs, double MaxMs, double JitterMs)
{
    public double LossPercent => Sent == 0 ? 100 : 100.0 * (Sent - Received) / Sent;
    public bool Ok => Received > 0;
}

public static class NetworkDiagnostics
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    public static IpDetails? GetIpDetails(Guid adapterId)
    {
        if (AppSettings.DemoMode) return DemoData.GetIpDetails();
        string id = adapterId.ToString("B");
        var nic = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(n => string.Equals(n.Id, id, StringComparison.OrdinalIgnoreCase));
        if (nic is null) return null;
        var props = nic.GetIPProperties();
        string? v4 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString();
        string? v6 = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6 && !a.Address.IsIPv6LinkLocal)?.Address.ToString()
                  ?? props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6)?.Address.ToString();
        string? gw = props.GatewayAddresses.Select(g => g.Address).FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any))?.ToString();
        var dns = props.DnsAddresses.Select(d => d.ToString()).ToList();
        string? dhcp = null;
        try { dhcp = props.DhcpServerAddresses.FirstOrDefault()?.ToString(); } catch (PlatformNotSupportedException) { }
        string mac = string.Join(":", nic.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2")));
        long speed = nic.OperationalStatus == OperationalStatus.Up ? nic.Speed : 0;
        return new IpDetails(nic.Name, mac, v4, v6, gw, dns, dhcp, speed);
    }

    public static async Task<PingResult> PingAsync(string name, string target, int count = 8, CancellationToken ct = default)
    {
        if (AppSettings.DemoMode)
        {
            var (minRange, maxRange) = target.StartsWith("192.168.", StringComparison.Ordinal)
                ? (2, 7)
                : name.Contains("DNS", StringComparison.OrdinalIgnoreCase)
                    ? (8, 16)
                    : (11, 24);
            var simTimes = new List<long>(count);
            for (int i = 0; i < count; i++)
            {
                ct.ThrowIfCancellationRequested();
                simTimes.Add(Random.Shared.Next(minRange, maxRange + 1));
                await Task.Delay(50, ct);
            }
            double simJitter = simTimes.Count > 1 ? simTimes.Zip(simTimes.Skip(1), (a, b) => Math.Abs(a - b)).Average() : 0;
            return new PingResult(name, target, count, simTimes.Count, simTimes.Average(), simTimes.Min(), simTimes.Max(), simJitter);
        }

        using var ping = new Ping();
        var times = new List<long>();
        for (int i = 0; i < count; i++)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var reply = await ping.SendPingAsync(target, 2000);
                if (reply.Status == IPStatus.Success) times.Add(reply.RoundtripTime);
            }
            catch (PingException) { }
            await Task.Delay(200, ct);
        }
        if (times.Count == 0) return new PingResult(name, target, count, 0, 0, 0, 0, 0);
        double jitter = times.Count > 1 ? times.Zip(times.Skip(1), (a, b) => Math.Abs(a - b)).Average() : 0;
        return new PingResult(name, target, count, times.Count, times.Average(), times.Min(), times.Max(), jitter);
    }

    /// <summary>Public IP lookup (on demand only). Replaces the defunct whatismyip.org scrape.</summary>
    public static async Task<string> GetExternalIpAsync(CancellationToken ct = default)
    {
        if (AppSettings.DemoMode)
        {
            await Task.Delay(150, ct);
            return "198.51.100.42";
        }
        string ip = (await Http.GetStringAsync("https://api.ipify.org", ct)).Trim();
        return IPAddress.TryParse(ip, out _) ? ip : throw new InvalidOperationException("Resposta inválida.");
    }

    /// <summary>Download throughput test against Cloudflare's public speed endpoint.</summary>
    public static async Task<double> MeasureDownloadMbpsAsync(IProgress<double> progress, CancellationToken ct = default)
    {
        if (AppSettings.DemoMode)
        {
            for (int i = 1; i <= 10; i++)
            {
                ct.ThrowIfCancellationRequested();
                await Task.Delay(60, ct);
                progress.Report(i / 10.0);
            }
            return 348.4;
        }
        const long bytes = 25_000_000;
        using var resp = await Http.GetAsync($"https://speed.cloudflare.com/__down?bytes={bytes}", HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        await using var stream = await resp.Content.ReadAsStreamAsync(ct);
        var buf = new byte[81920];
        long total = 0;
        var sw = Stopwatch.StartNew();
        int n;
        while ((n = await stream.ReadAsync(buf, ct)) > 0)
        {
            total += n;
            progress.Report(Math.Min(1.0, (double)total / bytes));
        }
        sw.Stop();
        return total * 8 / sw.Elapsed.TotalSeconds / 1_000_000;
    }
}
