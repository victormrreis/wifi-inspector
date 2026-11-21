using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WiFiInspector.Models;
using WiFiInspector.Services;

namespace WiFiInspector.Pages;

public sealed partial class HistoryPage : Page
{
    private readonly WifiMonitor _m = WifiMonitor.Instance;
    private static readonly int[] Minutes = [1, 5, 10, 30];

    public HistoryPage()
    {
        InitializeComponent();
        WindowBox.SelectedIndex = Math.Max(0, Array.IndexOf(Minutes, AppSettings.HistoryMinutes));
        Loaded += (_, _) =>
        {
            _m.Updated += OnUpdated;
            foreach (var n in _m.Networks) n.PropertyChanged += Item_PropertyChanged;
            OnUpdated(null, EventArgs.Empty);
        };
        Unloaded += (_, _) =>
        {
            _m.Updated -= OnUpdated;
            foreach (var n in _m.Networks) n.PropertyChanged -= Item_PropertyChanged;
        };
    }

    private void Item_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NetworkItem.IsCharted)) Draw();
    }

    private void OnUpdated(object? sender, EventArgs e)
    {
        var ordered = _m.Networks.OrderByDescending(n => n.IsCharted).ThenByDescending(n => n.Rssi).ToList();
        if (SeriesList.ItemsSource is not List<NetworkItem> cur || !cur.SequenceEqual(ordered))
        {
            foreach (var n in _m.Networks) { n.PropertyChanged -= Item_PropertyChanged; n.PropertyChanged += Item_PropertyChanged; }
            SeriesList.ItemsSource = ordered;
        }
        Draw();
    }

    private void Draw()
    {
        Chart.Series = _m.Networks.Where(n => n.IsCharted).ToList();
        Chart.Window = TimeSpan.FromMinutes(AppSettings.HistoryMinutes);
        Chart.ShowPercent = AppSettings.ShowPercent;
        Chart.Redraw();
    }

    private void WindowBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (WindowBox.SelectedIndex < 0) return;
        AppSettings.HistoryMinutes = Minutes[WindowBox.SelectedIndex];
        if (IsLoaded) Draw();
    }

    private void Reset_Click(object sender, RoutedEventArgs e) => _m.ResetHistory();

    private void Top_Click(object sender, RoutedEventArgs e)
    {
        var top = _m.Networks.Where(n => !n.IsStale).OrderByDescending(n => n.Rssi).Take(5).ToHashSet();
        foreach (var n in _m.Networks) n.IsCharted = top.Contains(n) || n.IsConnected;
    }

    private void None_Click(object sender, RoutedEventArgs e)
    {
        foreach (var n in _m.Networks) n.IsCharted = false;
    }
}
