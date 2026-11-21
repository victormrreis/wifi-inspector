using System.Collections.ObjectModel;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;
using WiFiInspector.Models;
using WiFiInspector.Services;

namespace WiFiInspector.Pages;

public sealed partial class NetworksPage : Page
{
    private readonly WifiMonitor _m = WifiMonitor.Instance;
    private readonly ObservableCollection<NetworkItem> _view = [];
    private string _sortKey = "rssi";
    private bool _sortDesc = true;
    private NetworkItem? _selected;

    public NetworksPage()
    {
        InitializeComponent();
        List.ItemsSource = _view;
        Loaded += (_, _) => { _m.Updated += OnUpdated; OnUpdated(null, EventArgs.Empty); };
        Unloaded += (_, _) => _m.Updated -= OnUpdated;
    }

    private void OnUpdated(object? sender, EventArgs e)
    {
        Rebuild();
        ShowDetails(_selected);
    }

    private void Rebuild()
    {
        IEnumerable<NetworkItem> q = _m.Networks;
        string band = BandFilter.SelectedItem as string ?? "";
        if (band.Contains("GHz")) q = q.Where(n => n.Band == band);
        string text = Search.Text.Trim();
        if (text.Length > 0)
            q = q.Where(n => n.DisplaySsid.Contains(text, StringComparison.OrdinalIgnoreCase) || n.Bssid.Contains(text, StringComparison.OrdinalIgnoreCase)
                          || n.ChannelText == text || n.Security.Contains(text, StringComparison.OrdinalIgnoreCase));
        if (GroupToggle.IsChecked == true)
            q = q.GroupBy(n => n.IsHidden ? n.Bssid : n.Ssid).Select(g => g.OrderByDescending(n => n.Rssi).First());

        Func<NetworkItem, object> key = _sortKey switch
        {
            "ssid" => n => n.DisplaySsid.ToLowerInvariant(),
            "bssid" => n => n.Bssid,
            "channel" => n => n.Info.FrequencyMHz,
            "band" => n => n.Info.FrequencyMHz,
            "width" => n => n.Width,
            "standard" => n => n.Standard,
            "security" => n => n.Security,
            _ => n => n.Rssi,
        };
        var desired = (_sortDesc ? q.OrderByDescending(key) : q.OrderBy(key)).ThenBy(n => n.Bssid).ToList();
        Sync(_view, desired);

        CountText.Text = $"{desired.Count} de {_m.Networks.Count} pontos de acesso";
        EmptyState.Visibility = _m.Networks.Count == 0 && _m.Error is null ? Visibility.Visible : Visibility.Collapsed;
        if (_selected is not null && !_view.Contains(_selected)) _selected = null;
        if (_selected is null && AppSettings.DemoMode && _view.Count > 0) _selected = _view[0];
        if (_selected is not null && List.SelectedItem != _selected) List.SelectedItem = _selected;
    }

    /// <summary>Minimal in-place reorder so the ListView keeps selection and scroll position.</summary>
    private static void Sync(ObservableCollection<NetworkItem> target, List<NetworkItem> desired)
    {
        var set = desired.ToHashSet();
        for (int i = target.Count - 1; i >= 0; i--)
            if (!set.Contains(target[i])) target.RemoveAt(i);
        for (int i = 0; i < desired.Count; i++)
        {
            var item = desired[i];
            int idx = target.IndexOf(item);
            if (idx == -1) target.Insert(i, item);
            else if (idx != i) target.Move(idx, i);
        }
    }

    private void Search_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args) => Rebuild();
    private void Filter_Changed(object sender, object e) { if (IsLoaded) Rebuild(); }

    private void Sort_Click(object sender, RoutedEventArgs e)
    {
        var b = (Button)sender;
        string k = (string)b.Tag;
        if (_sortKey == k) _sortDesc = !_sortDesc;
        else { _sortKey = k; _sortDesc = k is "rssi" or "width"; }
        foreach (var hb in HeaderRow.Children.OfType<Button>())
            hb.Content = ((string)hb.Content).TrimEnd(' ', '▲', '▼') + ((string)hb.Tag == _sortKey ? (_sortDesc ? " ▼" : " ▲") : "");
        Rebuild();
    }

    private void List_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (List.SelectedItem is NetworkItem n) _selected = n;
        ShowDetails(_selected);
    }

    private void ShowDetails(NetworkItem? n)
    {
        DetailEmpty.Visibility = n is null ? Visibility.Visible : Visibility.Collapsed;
        DetailContent.Visibility = n is null ? Visibility.Collapsed : Visibility.Visible;
        if (n is null) return;

        DSsid.Text = n.DisplaySsid;
        DSub.Text = n.IsConnected ? "Conectado · " + n.Bssid : n.Bssid;
        DSignal.Text = $"{n.Rssi} dBm";
        DBar.Value = n.Quality;
        ChartToggle.IsOn = n.IsCharted;
        ConnectButton.Visibility = n.IsConnected || n.IsHidden ? Visibility.Collapsed : Visibility.Visible;

        var rows = new (string, string)[]
        {
            ("Qualidade", n.QualityText),
            ("Canal", $"{n.Channel} ({n.FrequencyText})"),
            ("Banda", n.Band),
            ("Largura", n.WidthText),
            ("Padrão", n.Standard),
            ("Segurança", n.Security),
            ("Cifra", string.IsNullOrEmpty(n.Info.Cipher) ? "—" : n.Info.Cipher),
            ("Clientes no AP", n.ClientsText),
            ("Uso do canal", n.UtilizationText),
            ("Taxa básica máx.", n.MaxRateText),
            ("Beacon", $"{n.Info.BeaconIntervalMs} ms"),
            ("País", n.Info.Country ?? "—"),
            ("Tipo", n.Info.IsInfrastructure ? "Infraestrutura" : "Ad hoc"),
            ("Endereço", n.VendorText),
            ("Visto em", n.LastSeen.ToString("HH:mm:ss")),
        };
        DGrid.Children.Clear();
        DGrid.RowDefinitions.Clear();
        for (int i = 0; i < rows.Length; i++)
        {
            DGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var l = new TextBlock { Text = rows[i].Item1, Style = (Style)Application.Current.Resources["LabelStyle"] };
            var v = new TextBlock { Text = rows[i].Item2, Style = (Style)Application.Current.Resources["ValueStyle"], TextWrapping = TextWrapping.Wrap };
            Grid.SetRow(l, i); Grid.SetRow(v, i); Grid.SetColumn(v, 1);
            DGrid.Children.Add(l); DGrid.Children.Add(v);
        }
    }

    private void ChartToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_selected is not null) _selected.IsCharted = ChartToggle.IsOn;
    }

    private void Locate_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null) return;
        _m.LocateTarget = _selected;
        App.MainWindow?.NavigateTo("Locate");
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is not { } n) return;
        var dp = new DataPackage();
        dp.SetText($"SSID: {n.DisplaySsid}\nBSSID: {n.Bssid}\nSinal: {n.Rssi} dBm ({n.Quality}%)\nCanal: {n.Channel} ({n.Band}, {n.Width} MHz)\nPadrão: {n.Standard}\nSegurança: {n.Security} {n.Info.Cipher}");
        Clipboard.SetContent(dp);
    }

    private void List_DoubleTapped(object sender, Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs e) => Locate_Click(sender, e);

    private void List_RightTapped(object sender, Microsoft.UI.Xaml.Input.RightTappedRoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is not NetworkItem n) return;
        List.SelectedItem = n;
        var menu = new MenuFlyout();
        void Add(string text, string glyph, RoutedEventHandler h)
        {
            var it = new MenuFlyoutItem { Text = text, Icon = new FontIcon { Glyph = glyph } };
            it.Click += h;
            menu.Items.Add(it);
        }
        Add("Localizar", "", Locate_Click);
        Add(n.IsCharted ? "Remover do histórico" : "Adicionar ao histórico", "", (_, _) => { n.IsCharted = !n.IsCharted; ShowDetails(n); });
        if (!n.IsConnected && !n.IsHidden) Add("Conectar", "", Connect_Click);
        Add("Copiar detalhes", "", Copy_Click);
        menu.ShowAt(List, e.GetPosition(List));
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await _m.RefreshAsync(requestScan: true);

    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is not { } n || _m.Client is null || _m.Adapter is null) return;
        var client = _m.Client;
        var id = _m.Adapter.Id;
        try
        {
            var profiles = client.GetSavedProfiles(id);
            if (!profiles.TryGetValue(n.Ssid, out var profile))
            {
                string? pass = null;
                if (n.Security != "Aberta")
                {
                    if (!n.Security.Contains("Personal") && n.Security != "WPA")
                    {
                        await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-availablenetworks:"));
                        return;
                    }
                    var box = new PasswordBox { PlaceholderText = "Senha da rede", Width = 320 };
                    var dlg = new ContentDialog
                    {
                        Title = $"Conectar a “{n.Ssid}”",
                        Content = new StackPanel { Spacing = 8, Children = { new TextBlock { Text = n.Security, Style = (Style)Application.Current.Resources["LabelStyle"] }, box } },
                        PrimaryButtonText = "Conectar",
                        CloseButtonText = "Cancelar",
                        DefaultButton = ContentDialogButton.Primary,
                        XamlRoot = XamlRoot,
                    };
                    if (await dlg.ShowAsync() != ContentDialogResult.Primary) return;
                    pass = box.Password;
                }
                profile = client.CreateProfile(id, n.Ssid, n.Security, pass);
            }
            client.Connect(id, profile);
        }
        catch (WlanException ex)
        {
            App.MainWindow?.ShowError(ex.Message);
        }
    }

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileSavePicker { SuggestedFileName = $"redes-wifi-{DateTime.Now:yyyyMMdd-HHmm}", SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
        picker.FileTypeChoices.Add("CSV", [".csv"]);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, App.MainWindow!.Hwnd);
        StorageFile? file = await picker.PickSaveFileAsync();
        if (file is null) return;

        static string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder();
        sb.AppendLine("SSID;BSSID;RSSI (dBm);Qualidade (%);Canal;Frequência (MHz);Banda;Largura (MHz);Padrão;Segurança;Cifra;Clientes;Uso do canal (%);País;Conectado;Visto em");
        foreach (var n in _view)
        {
            var i = n.Info;
            sb.AppendLine(string.Join(";", Q(n.DisplaySsid), n.Bssid, n.Rssi, n.Quality, n.Channel, i.FrequencyMHz, Q(n.Band), n.Width, Q(n.Standard),
                Q(n.Security), Q(i.Cipher), i.StationCount?.ToString() ?? "", i.ChannelUtilization?.ToString() ?? "", i.Country ?? "", n.IsConnected ? "sim" : "não", n.LastSeen.ToString("s")));
        }
        await FileIO.WriteTextAsync(file, sb.ToString(), Windows.Storage.Streams.UnicodeEncoding.Utf8);
    }
}
