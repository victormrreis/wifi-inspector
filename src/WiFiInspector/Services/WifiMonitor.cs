using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Dispatching;
using WiFiInspector.Models;

namespace WiFiInspector.Services;

/// <summary>
/// Central live state: scans on a timer, keeps per-BSS history, tracks the current connection.
/// Equivalent of NetworkItems + RibbonFormMain polling logic in the original app.
/// </summary>
public sealed partial class WifiMonitor : ObservableObject, IDisposable
{
    public static WifiMonitor Instance { get; } = new();

    private readonly Dictionary<string, NetworkItem> _byBssid = new(StringComparer.OrdinalIgnoreCase);
    private WlanClient? _client;
    private DispatcherQueueTimer? _timer;
    private DispatcherQueue? _dispatcher;
    private int _tick;
    private bool _busy;

    public ObservableCollection<NetworkItem> Networks { get; } = [];
    public ObservableCollection<WlanAdapter> Adapters { get; } = [];

    [ObservableProperty] private WlanAdapter? _adapter;
    [ObservableProperty] private ConnectionInfo? _connection;
    [ObservableProperty] private IpDetails? _ip;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private bool _isPaused;
    [ObservableProperty] private DateTime _lastScan;
    [ObservableProperty] private NetworkItem? _locateTarget;

    public NetworkItem? ConnectedNetwork => Connection is null ? null : _byBssid.GetValueOrDefault(Connection.Bssid);

    /// <summary>Raised on the UI thread after every refresh.</summary>
    public event EventHandler? Updated;

    public void Start(DispatcherQueue dispatcher)
    {
        _dispatcher = dispatcher;
        try
        {
            _client = new WlanClient();
            ReloadAdapters();
        }
        catch (WlanException ex)
        {
            Error = ex.Message;
        }
        _timer = dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += async (_, _) => await TickAsync();
        _timer.Start();
        _ = RefreshAsync(requestScan: true);
    }

    public void ReloadAdapters()
    {
        if (_client is null) return;
        Adapters.Clear();
        foreach (var a in _client.GetAdapters()) Adapters.Add(a);
        Adapter = Adapters.FirstOrDefault(a => a.Id.ToString() == AppSettings.AdapterId) ?? Adapters.FirstOrDefault();
        if (Adapter is null) Error = "Nenhum adaptador Wi-Fi foi encontrado neste computador.";
    }

    partial void OnAdapterChanged(WlanAdapter? value)
    {
        if (value is null) return;
        AppSettings.AdapterId = value.Id.ToString();
        _byBssid.Clear();
        Networks.Clear();
        _ = RefreshAsync(requestScan: true);
    }

    private async Task TickAsync()
    {
        if (IsPaused) return;
        _tick++;
        int interval = Math.Max(2, AppSettings.ScanIntervalSeconds);
        // Locate mode reads the cached BSS list every second for a responsive meter.
        if (LocateTarget is not null || _tick % interval == 0)
            await RefreshAsync(requestScan: _tick % interval == 0);
    }

    public async Task RefreshAsync(bool requestScan)
    {
        if (_client is null || Adapter is null || _busy) return;
        _busy = true;
        var id = Adapter.Id;
        var client = _client;
        try
        {
            var (bss, conn, ip) = await Task.Run(() =>
            {
                if (requestScan) client.RequestScan(id);
                var list = client.GetBssList(id);
                return (list, client.GetCurrentConnection(id), NetworkDiagnostics.GetIpDetails(id));
            });
            Apply(bss, conn, ip);
            Error = null;
        }
        catch (WlanException ex)
        {
            Error = ex.Message;
        }
        finally
        {
            _busy = false;
        }
    }

    private void Apply(IReadOnlyList<BssInfo> bss, ConnectionInfo? conn, IpDetails? ip)
    {
        var now = DateTime.Now;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var b in bss)
        {
            seen.Add(b.Bssid);
            if (_byBssid.TryGetValue(b.Bssid, out var item))
            {
                item.Update(b, now);
            }
            else
            {
                item = new NetworkItem(b);
                _byBssid[b.Bssid] = item;
                Networks.Add(item);
            }
            item.IsConnected = conn is not null && string.Equals(conn.Bssid, b.Bssid, StringComparison.OrdinalIgnoreCase);
            if (item.IsConnected && AppSettings.AutoChartConnected) item.IsCharted = true;
        }

        // Age out networks not seen for 60 s (keeps history while briefly out of range).
        foreach (var item in Networks.ToList())
        {
            if (seen.Contains(item.Bssid)) continue;
            item.IsStale = true;
            item.IsConnected = false;
            if ((now - item.LastSeen).TotalSeconds > 60 && item != LocateTarget)
            {
                Networks.Remove(item);
                _byBssid.Remove(item.Bssid);
            }
        }

        Connection = conn;
        Ip = ip;
        LastScan = now;
        OnPropertyChanged(nameof(ConnectedNetwork));
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public WlanClient? Client => _client;

    public void ResetHistory()
    {
        foreach (var n in Networks) n.History.Clear();
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _timer?.Stop();
        _client?.Dispose();
    }
}
