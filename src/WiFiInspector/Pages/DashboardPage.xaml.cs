using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WiFiInspector.Models;
using WiFiInspector.Services;

namespace WiFiInspector.Pages;

public sealed partial class DashboardPage : Page
{
    private readonly WifiMonitor _m = WifiMonitor.Instance;
    private readonly Dictionary<string, TextBlock> _details = [];
    private readonly Dictionary<string, (TextBlock value, TextBlock sub)> _tiles = [];

    public DashboardPage()
    {
        InitializeComponent();
        BuildDetails();
        BuildTiles();
        Loaded += (_, _) => { _m.Updated += OnUpdated; OnUpdated(null, EventArgs.Empty); };
        Unloaded += (_, _) => _m.Updated -= OnUpdated;
    }

    private void BuildDetails()
    {
        string[] keys = ["BSSID", "Canal", "Banda / Largura", "Padrão", "Segurança", "Velocidade Rx / Tx", "IPv4", "Gateway", "DNS", "MAC do adaptador", "IPv6", "Clientes no AP"];
        for (int i = 0; i < keys.Length; i++)
        {
            var sp = new StackPanel { Spacing = 2 };
            sp.Children.Add(new TextBlock { Text = keys[i], Style = (Style)Application.Current.Resources["LabelStyle"] });
            var v = new TextBlock { Text = "—", Style = (Style)Application.Current.Resources["ValueStyle"] };
            sp.Children.Add(v);
            Grid.SetRow(sp, i / 3);
            Grid.SetColumn(sp, i % 3);
            DetailsGrid.Children.Add(sp);
            _details[keys[i]] = v;
        }
    }

    private void BuildTiles()
    {
        (string key, string glyph)[] tiles = [("Redes visíveis", ""), ("2,4 GHz", ""), ("5 GHz", ""), ("6 GHz", ""), ("Melhor canal 2,4 GHz", "")];
        for (int i = 0; i < tiles.Length; i++)
        {
            var border = new Border { Style = (Style)Application.Current.Resources["CardStyle"], Padding = new Thickness(16) };
            var sp = new StackPanel { Spacing = 4 };
            var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            head.Children.Add(new FontIcon { Glyph = tiles[i].glyph, FontSize = 14, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["AccentTextFillColorPrimaryBrush"] });
            head.Children.Add(new TextBlock { Text = tiles[i].key, Style = (Style)Application.Current.Resources["LabelStyle"] });
            var value = new TextBlock { Text = "0", Style = (Style)Application.Current.Resources["SubtitleTextBlockStyle"] };
            var sub = new TextBlock { Style = (Style)Application.Current.Resources["LabelStyle"], TextTrimming = TextTrimming.CharacterEllipsis };
            sp.Children.Add(head); sp.Children.Add(value); sp.Children.Add(sub);
            border.Child = sp;
            Grid.SetColumn(border, i);
            Tiles.Children.Add(border);
            _tiles[tiles[i].key] = (value, sub);
        }
    }

    private void OnUpdated(object? sender, EventArgs e)
    {
        var live = _m.Networks.Where(n => !n.IsStale).ToList();
        var conn = _m.Connection;
        var net = _m.ConnectedNetwork;
        var ip = _m.Ip;

        if (conn is null)
        {
            ConnSsid.Text = "Não conectado";
            ConnSub.Text = _m.Adapter?.Description ?? "";
            ConnSignal.Text = "—";
            ConnSignalSub.Text = "";
            ConnGlyph.Glyph = "";
            DisconnectButton.IsEnabled = false;
            foreach (var v in _details.Values) v.Text = "—";
        }
        else
        {
            int rssi = conn.Rssi ?? net?.Rssi ?? -100;
            bool pct = AppSettings.ShowPercent;
            ConnSsid.Text = conn.Ssid;
            ConnSub.Text = $"Perfil “{conn.ProfileName}” · {_m.Adapter?.Description}";
            ConnSignal.Text = pct ? $"{conn.SignalQuality}%" : $"{rssi} dBm";
            ConnSignalSub.Text = pct ? $"{rssi} dBm" : $"qualidade {conn.SignalQuality}% · {Rating(rssi)}";
            ConnGlyph.Glyph = conn.SignalQuality switch { >= 75 => "", >= 50 => "", >= 25 => "", _ => "" };
            DisconnectButton.IsEnabled = true;
            _details["BSSID"].Text = conn.Bssid;
            _details["Canal"].Text = (conn.Channel ?? net?.Channel)?.ToString() ?? "—";
            _details["Banda / Largura"].Text = net is null ? "—" : $"{net.Band} · {net.Width} MHz";
            _details["Padrão"].Text = net?.Standard ?? conn.Phy;
            _details["Segurança"].Text = $"{conn.Auth} · {conn.Cipher}";
            _details["Velocidade Rx / Tx"].Text = $"{conn.RxRateMbps:0} / {conn.TxRateMbps:0} Mbps";
            _details["Clientes no AP"].Text = net?.ClientsText ?? "—";
        }
        _details["IPv4"].Text = ip?.IPv4 ?? "—";
        _details["Gateway"].Text = ip?.Gateway ?? "—";
        _details["DNS"].Text = ip is { Dns.Count: > 0 } ? string.Join(", ", ip.Dns.Take(2)) : "—";
        _details["MAC do adaptador"].Text = ip?.Mac ?? "—";
        _details["IPv6"].Text = ip?.IPv6 ?? "—";

        Radar.Items = live;
        Radar.Redraw();
        RadarCaption.Text = $"{live.Count} pontos de acesso · mais perto do centro = sinal mais forte";

        MiniChart.Series = net is null ? [] : [net];
        MiniChart.Window = TimeSpan.FromMinutes(2);
        MiniChart.ShowPercent = AppSettings.ShowPercent;
        MiniChart.Redraw();

        int ssids = live.Select(n => n.Ssid).Distinct().Count();
        SetTile("Redes visíveis", live.Count.ToString(), $"{ssids} SSIDs distintos");
        foreach (var band in new[] { "2,4 GHz", "5 GHz", "6 GHz" })
        {
            var inBand = live.Where(n => n.Band == band).ToList();
            var busiest = inBand.GroupBy(n => n.Channel).OrderByDescending(g => g.Count()).FirstOrDefault();
            SetTile(band, inBand.Count.ToString(), busiest is null ? "nenhuma rede" : $"canal {busiest.Key} mais ocupado ({busiest.Count()})");
        }
        var best = ChannelAdvisor.Best24(live);
        SetTile("Melhor canal 2,4 GHz", best.channel.ToString(), best.reason);
    }

    private void SetTile(string key, string value, string sub)
    {
        var t = _tiles[key];
        t.value.Text = value;
        t.sub.Text = sub;
    }

    private static string Rating(int rssi) => rssi switch
    {
        >= -55 => "excelente",
        >= -67 => "bom",
        >= -75 => "razoável",
        >= -85 => "fraco",
        _ => "muito fraco",
    };

    private void Disconnect_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_m.Adapter is { } a) _m.Client?.Disconnect(a.Id);
        }
        catch (WlanException ex) { App.MainWindow?.ShowError(ex.Message); }
    }

    private async void OpenWifiSettings_Click(object sender, RoutedEventArgs e) =>
        await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:network-wifi"));

    private void GoTests_Click(object sender, RoutedEventArgs e) => App.MainWindow?.NavigateTo("Tests");

    private void Radar_ItemClicked(object? sender, NetworkItem e)
    {
        _m.LocateTarget = e;
        App.MainWindow?.NavigateTo("Locate");
    }
}
