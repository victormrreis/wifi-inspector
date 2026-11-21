using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using WiFiInspector.Services;

namespace WiFiInspector.Models;

public readonly record struct SignalSample(DateTime Time, int Rssi);

/// <summary>A BSS shown in the UI. Updated in place on every scan so bindings stay live.</summary>
public partial class NetworkItem : ObservableObject
{
    public const int MaxSamples = 600;

    private static readonly Color[] Palette =
    [
        Color.FromArgb(255, 0x00, 0x99, 0xE5), Color.FromArgb(255, 0xF2, 0x6B, 0x3A), Color.FromArgb(255, 0x2E, 0xB8, 0x72),
        Color.FromArgb(255, 0xA8, 0x5C, 0xF0), Color.FromArgb(255, 0xE8, 0x3E, 0x8C), Color.FromArgb(255, 0xE0, 0xB0, 0x00),
        Color.FromArgb(255, 0x1C, 0xC7, 0xC9), Color.FromArgb(255, 0x6B, 0x7C, 0xFF), Color.FromArgb(255, 0xC0, 0x5A, 0x2A),
        Color.FromArgb(255, 0x7A, 0xB8, 0x2E), Color.FromArgb(255, 0xD9, 0x4A, 0x4A), Color.FromArgb(255, 0x4A, 0x9E, 0xD9),
    ];

    public NetworkItem(BssInfo info)
    {
        Bssid = info.Bssid;
        Color = Palette[(int)((uint)info.Bssid.GetHashCode() % (uint)Palette.Length)];
        Brush = new SolidColorBrush(Color);
        Update(info, DateTime.Now);
    }

    public string Bssid { get; }
    public Color Color { get; }
    public SolidColorBrush Brush { get; }
    public List<SignalSample> History { get; } = [];
    public BssInfo Info { get; private set; } = null!;

    [ObservableProperty] private string _ssid = "";
    [ObservableProperty] private int _rssi;
    [ObservableProperty] private int _channel;
    [ObservableProperty] private string _band = "";
    [ObservableProperty] private int _width;
    [ObservableProperty] private string _standard = "";
    [ObservableProperty] private string _security = "";
    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private bool _isCharted;
    [ObservableProperty] private bool _isStale;
    [ObservableProperty] private DateTime _lastSeen;

    public bool IsHidden => string.IsNullOrEmpty(Info.Ssid);
    public string DisplaySsid => IsHidden ? "(rede oculta)" : Ssid;
    public int Quality => DbmToPercent(Rssi);
    public string RssiText => $"{Rssi} dBm";
    public string QualityText => $"{Quality}%";
    public string ChannelText => $"{Channel}";
    public string WidthText => $"{Width} MHz";
    public string FrequencyText => $"{Info.FrequencyMHz} MHz";
    public string ShortStandard => Standard.Contains('(') ? Standard[..Standard.IndexOf('(')].Trim() : Standard;
    public string SignalGlyph => Quality switch { >= 75 => "", >= 50 => "", >= 25 => "", _ => "" };
    public bool IsSecure => Security is not ("Aberta" or "Enhanced Open (OWE)");
    public string SecurityGlyph => IsSecure ? "" : "";
    public string ClientsText => Info.StationCount is int c ? c.ToString() : "—";
    public string UtilizationText => Info.ChannelUtilization is int u ? $"{u}%" : "—";
    public string VendorText => Info.RandomizedMac ? "MAC local/virtual" : "Fabricante (OUI) " + Bssid[..8];
    public string MaxRateText => Info.MaxRateMbps > 0 ? $"{Info.MaxRateMbps:0.#} Mbps (legacy)" : "—";

    public void Update(BssInfo info, DateTime now)
    {
        Info = info;
        Ssid = info.Ssid;
        Rssi = info.Rssi;
        Channel = info.Channel;
        Band = info.Band;
        Width = info.ChannelWidthMHz;
        Standard = info.Standard;
        Security = info.Security;
        LastSeen = now;
        IsStale = false;
        History.Add(new SignalSample(now, info.Rssi));
        if (History.Count > MaxSamples) History.RemoveRange(0, History.Count - MaxSamples);
        OnPropertyChanged(nameof(DisplaySsid));
        OnPropertyChanged(nameof(Quality));
        OnPropertyChanged(nameof(QualityText));
        OnPropertyChanged(nameof(RssiText));
        OnPropertyChanged(nameof(ChannelText));
        OnPropertyChanged(nameof(WidthText));
        OnPropertyChanged(nameof(SignalGlyph));
        OnPropertyChanged(nameof(ClientsText));
        OnPropertyChanged(nameof(UtilizationText));
        OnPropertyChanged(nameof(ShortStandard));
    }

    public static int DbmToPercent(int dbm) => Math.Clamp(2 * (dbm + 100), 0, 100);
}
