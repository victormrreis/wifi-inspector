using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WiFiInspector.Services;

namespace WiFiInspector.Pages;

public sealed partial class SettingsPage : Page
{
    private readonly WifiMonitor _m = WifiMonitor.Instance;
    private bool _init = true;

    public SettingsPage()
    {
        InitializeComponent();
        AdapterBox.ItemsSource = _m.Adapters;
        AdapterBox.SelectedItem = _m.Adapter;
        IntervalSlider.Value = AppSettings.ScanIntervalSeconds;
        AutoChart.IsOn = AppSettings.AutoChartConnected;
        UnitRadios.SelectedIndex = AppSettings.ShowPercent ? 1 : 0;
        ThemeRadios.SelectedIndex = AppSettings.Theme;
        DemoToggle.IsOn = AppSettings.DemoMode;
        _init = false;
    }

    private void AdapterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_init && AdapterBox.SelectedItem is WlanAdapter a) _m.Adapter = a;
    }

    private void IntervalSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (!_init) AppSettings.ScanIntervalSeconds = (int)e.NewValue;
    }

    private void AutoChart_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_init) AppSettings.AutoChartConnected = AutoChart.IsOn;
    }

    private void UnitRadios_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_init) AppSettings.ShowPercent = UnitRadios.SelectedIndex == 1;
    }

    private void ThemeRadios_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_init) return;
        AppSettings.Theme = ThemeRadios.SelectedIndex;
        App.MainWindow?.ApplyTheme(ThemeRadios.SelectedIndex);
    }

    private void DemoToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_init) return;
        _m.SetDemoMode(DemoToggle.IsOn);
        AdapterBox.SelectedItem = _m.Adapter;
    }

    private async void Location_Click(object sender, RoutedEventArgs e) =>
        await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:privacy-location"));
}
