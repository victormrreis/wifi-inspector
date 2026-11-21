using WiFiInspector.Models;

namespace WiFiInspector.Services;

/// <summary>
/// Generates realistic synthetic Wi-Fi networks and connection data for Demo Mode and screenshots.
/// All BSSIDs use the locally administered 02:00:00:xx:xx:xx prefix and RFC 1918 / RFC 5737 IP addresses.
/// </summary>
public static class DemoData
{
    public static readonly Guid DemoAdapterGuid = Guid.Parse("02000000-0000-0000-0000-000000AABBCC");

    public static readonly WlanAdapter Adapter = new(
        DemoAdapterGuid,
        "Intel(R) Wi-Fi 6E AX211 160MHz",
        "Conectado");

    public const string ConnectedBssid = "02:00:00:44:01:A0";

    private sealed record SeedSpec(
        string Ssid,
        string Bssid,
        int BaseRssi,
        int Channel,
        int FrequencyMHz,
        string Band,
        int WidthMHz,
        string Standard,
        string Security,
        string Cipher,
        int Stations,
        int Utilization,
        double MaxRateMbps,
        bool ChartByDefault = false);

    // 18 networks: 9 in 2.4 GHz (ch 1, 3, 6, 9, 11), 7 in 5 GHz (ch 36, 44, 100, 149, 157), 2 in 6 GHz (ch 37, 69)
    private static readonly SeedSpec[] Specs =
    [
        // --- 5 GHz (7 networks) ---
        new("Casa_Silva",        ConnectedBssid,      -42,  44, 5220, "5 GHz",    80, "Wi-Fi 6 (802.11ax)",  "WPA3-Personal",        "AES-CCMP", 6,  22, 54, ChartByDefault: true),
        new("Escritório-5G",     "02:00:00:36:02:B1", -51,  36, 5180, "5 GHz",    80, "Wi-Fi 6 (802.11ax)",  "WPA2-Enterprise",      "AES-CCMP", 18, 41, 54, ChartByDefault: true),
        new("Café Central",      "02:00:00:95:03:C2", -58, 149, 5745, "5 GHz",    80, "Wi-Fi 6 (802.11ax)",  "WPA2/WPA3-Personal",   "AES-CCMP", 14, 35, 54, ChartByDefault: true),
        new("Condomínio_Fibra",  "02:00:00:64:04:D3", -65, 100, 5500, "5 GHz",   160, "Wi-Fi 6 (802.11ax)",  "WPA2-Personal",        "AES-CCMP", 9,  28, 54),
        new("Lab_Engenharia",    "02:00:00:9D:05:E4", -71, 157, 5785, "5 GHz",    40, "Wi-Fi 5 (802.11ac)",  "WPA2-Enterprise",      "AES-CCMP", 11, 33, 54),
        new("Apto_302_5G",       "02:00:00:24:06:F5", -77,  36, 5180, "5 GHz",    40, "Wi-Fi 5 (802.11ac)",  "WPA2-Personal",        "AES-CCMP", 4,  19, 54),
        new("",                  "02:00:00:64:07:A6", -82, 100, 5500, "5 GHz",    80, "Wi-Fi 6 (802.11ax)",  "WPA3-Personal",        "AES-CCMP", 2,  12, 54),

        // --- 6 GHz (2 networks) ---
        new("Studio 6E",         "02:00:00:25:08:B7", -47,  37, 6135, "6 GHz",   160, "Wi-Fi 6E (802.11ax)", "WPA3-Personal",        "AES-CCMP", 3,  14, 54, ChartByDefault: true),
        new("Mesh_WiFi7_6G",     "02:00:00:45:09:C8", -63,  69, 6295, "6 GHz",   160, "Wi-Fi 7 (802.11be)",  "WPA3-Personal",        "GCMP-256", 5,  18, 54),

        // --- 2,4 GHz (9 networks: ch 1, 3, 6, 9, 11) ---
        new("Casa_Silva_2G",     "02:00:00:01:0A:D9", -48,   1, 2412, "2,4 GHz",  20, "Wi-Fi 6 (802.11ax)",  "WPA2/WPA3-Personal",   "AES-CCMP", 8,  29, 54, ChartByDefault: true),
        new("NET_2G_A1B2",       "02:00:00:06:0B:EA", -55,   6, 2437, "2,4 GHz",  20, "Wi-Fi 4 (802.11n)",   "WPA2-Personal",        "AES-CCMP", 7,  48, 54),
        new("Visitantes",        "02:00:00:0B:0C:FB", -61,  11, 2462, "2,4 GHz",  20, "Wi-Fi 6 (802.11ax)",  "Enhanced Open (OWE)",  "AES-CCMP", 12, 37, 54),
        new("IoT-Sala",          "02:00:00:06:0D:1C", -64,   6, 2437, "2,4 GHz",  20, "Wi-Fi 4 (802.11n)",   "WPA2-Personal",        "AES-CCMP", 15, 52, 54),
        new("Café Central_Free", "02:00:00:03:0E:2D", -68,   3, 2422, "2,4 GHz",  40, "Wi-Fi 4 (802.11n)",   "Aberta",               "",         19, 61, 54),
        new("VIVO-FIBRA-4C90",   "02:00:00:06:0F:3E", -73,   6, 2437, "2,4 GHz",  20, "Wi-Fi 4 (802.11n)",   "WPA2-Personal",        "AES-CCMP", 5,  44, 54),
        new("CLARO_2G_78D1",     "02:00:00:09:10:4F", -76,   9, 2452, "2,4 GHz",  40, "Wi-Fi 4 (802.11n)",   "WPA2-Personal",        "AES-CCMP", 6,  39, 54),
        new("Portaria_2G",       "02:00:00:0B:11:5A", -81,  11, 2462, "2,4 GHz",  20, "Wi-Fi 4 (802.11n)",   "WPA2-Personal",        "AES-CCMP", 3,  25, 54),
        new("Impressora_HP",     "02:00:00:06:12:6B", -87,   6, 2437, "2,4 GHz",  20, "Wi-Fi 4 (802.11n)",   "WPA2-Personal",        "AES-CCMP", 1,  15, 54),
    ];

    public static int RssiAt(int index, int baseRssi, DateTime time)
    {
        double t = (time - DateTime.UnixEpoch).TotalSeconds;
        double wave = Math.Sin(t * 0.22 + index * 1.15) * 2.2 + Math.Cos(t * 0.09 + index * 0.7) * 0.9;
        return Math.Clamp((int)Math.Round(baseRssi + wave), -92, -32);
    }

    public static IReadOnlyList<BssInfo> GetBssList(DateTime? at = null)
    {
        var now = at ?? DateTime.Now;
        var list = new List<BssInfo>(Specs.Length);
        for (int i = 0; i < Specs.Length; i++)
        {
            var s = Specs[i];
            int rssi = RssiAt(i, s.BaseRssi, now);
            int quality = NetworkItem.DbmToPercent(rssi);
            list.Add(new BssInfo
            {
                Ssid = s.Ssid,
                Bssid = s.Bssid,
                Rssi = rssi,
                LinkQuality = quality,
                FrequencyMHz = s.FrequencyMHz,
                Channel = s.Channel,
                Band = s.Band,
                ChannelWidthMHz = s.WidthMHz,
                Standard = s.Standard,
                Security = s.Security,
                Cipher = s.Cipher,
                IsInfrastructure = true,
                StationCount = s.Stations,
                ChannelUtilization = s.Utilization,
                Country = "BR",
                BeaconIntervalMs = 102,
                MaxRateMbps = s.MaxRateMbps,
                RandomizedMac = true,
            });
        }
        return list;
    }

    public static bool ShouldChartByDefault(string bssid) =>
        Specs.Any(s => s.ChartByDefault && string.Equals(s.Bssid, bssid, StringComparison.OrdinalIgnoreCase));

    public static void SeedHistory(NetworkItem item, DateTime now)
    {
        int idx = Array.FindIndex(Specs, s => string.Equals(s.Bssid, item.Bssid, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) return;
        int baseRssi = Specs[idx].BaseRssi;
        item.History.Clear();
        for (int sec = 300; sec >= 0; sec -= 2)
        {
            var t = now.AddSeconds(-sec);
            item.History.Add(new SignalSample(t, RssiAt(idx, baseRssi, t)));
        }
    }

    public static ConnectionInfo GetCurrentConnection(DateTime? at = null)
    {
        var now = at ?? DateTime.Now;
        int rssi = RssiAt(0, Specs[0].BaseRssi, now);
        return new ConnectionInfo
        {
            ProfileName = "Casa_Silva",
            Ssid = "Casa_Silva",
            Bssid = ConnectedBssid,
            SignalQuality = NetworkItem.DbmToPercent(rssi),
            Rssi = rssi,
            Channel = 44,
            RxRateMbps = 866,
            TxRateMbps = 780,
            Phy = "Wi-Fi 6 (802.11ax)",
            Auth = "WPA3-Personal",
            Cipher = "AES-CCMP",
        };
    }

    public static IpDetails GetIpDetails() => new(
        Name: "Wi-Fi",
        Mac: "02:00:00:AA:BB:CC",
        IPv4: "192.168.0.42",
        IPv6: "fd00::42",
        Gateway: "192.168.0.1",
        Dns: ["1.1.1.1", "1.0.0.1"],
        Dhcp: "192.168.0.1",
        SpeedBps: 866_700_000);
}
