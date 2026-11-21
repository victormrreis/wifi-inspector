using System.ComponentModel;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Devices.Geolocation;
using WiFiInspector.Pages;
using WiFiInspector.Services;

namespace WiFiInspector;

public sealed partial class MainWindow : Window
{
    private readonly WifiMonitor _monitor = WifiMonitor.Instance;

    private static readonly Dictionary<string, Type> Pages = new()
    {
        ["Dashboard"] = typeof(DashboardPage),
        ["Networks"] = typeof(NetworksPage),
        ["History"] = typeof(HistoryPage),
        ["Channels"] = typeof(ChannelsPage),
        ["Locate"] = typeof(LocatePage),
        ["Tests"] = typeof(TestsPage),
        ["Settings"] = typeof(SettingsPage),
    };

    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon("Assets/AppIcon.ico");
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1360, 880));
        if (AppWindow.Presenter is OverlappedPresenter p) { p.PreferredMinimumWidth = 900; p.PreferredMinimumHeight = 600; }

        ApplyTheme(AppSettings.Theme);
        Nav.SelectedItem = Nav.MenuItems[0];

        _monitor.PropertyChanged += Monitor_PropertyChanged;
        _monitor.Updated += (_, _) => UpdateStatus();
        Activated += OnFirstActivated;
        Closed += (_, _) => _monitor.Dispose();
    }

    private async void OnFirstActivated(object sender, WindowActivatedEventArgs args)
    {
        Activated -= OnFirstActivated;
        if (AppSettings.DemoMode)
        {
            ErrorBar.IsOpen = false;
            await _monitor.RefreshAsync(requestScan: true);
            return;
        }
        // Since Windows 11 24H2, Wi-Fi scan results (SSID/BSSID) require location consent.
        try
        {
            var access = await Geolocator.RequestAccessAsync();
            if (access != GeolocationAccessStatus.Allowed)
                ShowError("A Localização está desativada para este app. O Windows 11 só entrega a lista de redes Wi-Fi com essa permissão.", showLocationButton: true);
            else
                await _monitor.RefreshAsync(requestScan: true);
        }
        catch (Exception ex)
        {
            ShowError("Não foi possível solicitar a permissão de Localização: " + ex.Message, showLocationButton: true);
        }
    }

    private void Monitor_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(WifiMonitor.Error)) return;
        if (_monitor.Error is { } err) ShowError(err, err.Contains("Localização"));
        else if (ErrorBar.Severity == InfoBarSeverity.Warning && ErrorBar.Tag as string == "monitor") ErrorBar.IsOpen = false;
    }

    public void ShowError(string message, bool showLocationButton = false)
    {
        ErrorBar.Message = message;
        ErrorBar.Tag = "monitor";
        ErrorAction.Visibility = showLocationButton ? Visibility.Visible : Visibility.Collapsed;
        ErrorBar.IsOpen = true;
    }

    private void UpdateStatus()
    {
        if (AppSettings.DemoMode && _monitor.Error is null) ErrorBar.IsOpen = false;
        int n = _monitor.Networks.Count(x => !x.IsStale);
        NetworkCountBadge.Value = n;
        NetworkCountBadge.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
        string conn = _monitor.Connection is { } c ? $"Conectado a {c.Ssid}" : "Não conectado";
        StatusText.Text = $"·  {_monitor.Adapter?.Description}  ·  {conn}  ·  {n} BSS  ·  {_monitor.LastScan:HH:mm:ss}";
    }

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        string tag = args.IsSettingsSelected ? "Settings" : (args.SelectedItem as NavigationViewItem)?.Tag as string ?? "Dashboard";
        if (Pages.TryGetValue(tag, out var type) && ContentFrame.CurrentSourcePageType != type)
            ContentFrame.Navigate(type, null, new EntranceNavigationTransitionInfo());
    }

    public void NavigateTo(string tag)
    {
        var item = Nav.MenuItems.OfType<NavigationViewItem>().FirstOrDefault(i => (string)i.Tag == tag);
        if (item is not null) Nav.SelectedItem = item;
    }

    private void PauseItem_Tapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
    {
        _monitor.IsPaused = !_monitor.IsPaused;
        PauseItem.Content = _monitor.IsPaused ? "Retomar varredura" : "Pausar varredura";
        PauseIcon.Glyph = _monitor.IsPaused ? "" : "";
    }

    private async void OpenLocationSettings_Click(object sender, RoutedEventArgs e) =>
        await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:privacy-location"));

    public void ApplyTheme(int theme)
    {
        RootGrid.RequestedTheme = theme switch { 1 => ElementTheme.Light, 2 => ElementTheme.Dark, _ => ElementTheme.Default };
    }

    public nint Hwnd => WinRT.Interop.WindowNative.GetWindowHandle(this);
}
