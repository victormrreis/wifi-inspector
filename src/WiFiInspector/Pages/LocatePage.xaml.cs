using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WiFiInspector.Models;
using WiFiInspector.Services;

namespace WiFiInspector.Pages;

public sealed partial class LocatePage : Page
{
    private sealed record Choice(NetworkItem Item)
    {
        public string Label => $"{Item.DisplaySsid}  ·  {Item.Bssid}  ·  {Item.Band} canal {Item.Channel}";
    }

    private readonly WifiMonitor _m = WifiMonitor.Instance;
    private readonly DispatcherQueueTimer _beepTimer;
    private bool _suppress;
    private bool _stoppedManually;

    public LocatePage()
    {
        InitializeComponent();
        // Create the timer first: setting IsOn raises Toggled, which uses it.
        _beepTimer = DispatcherQueue.CreateTimer();
        _beepTimer.Tick += (_, _) => Beep();
        SoundToggle.IsOn = AppSettings.LocateSound;
        Loaded += (_, _) => { _m.Updated += OnUpdated; OnUpdated(null, EventArgs.Empty); };
        Unloaded += (_, _) => { _m.Updated -= OnUpdated; _beepTimer.Stop(); };
    }

    private void OnUpdated(object? sender, EventArgs e)
    {
        if (_m.LocateTarget is null && !_stoppedManually && AppSettings.DemoMode && _m.ConnectedNetwork is { } connNet)
            _m.LocateTarget = connNet;
        var choices = _m.Networks.OrderByDescending(n => n.Rssi).Select(n => new Choice(n)).ToList();
        _suppress = true;
        if (TargetBox.Items.Count != choices.Count || !TargetBox.Items.Cast<Choice>().Select(c => c.Item).SequenceEqual(choices.Select(c => c.Item)))
        {
            TargetBox.ItemsSource = choices;
        }
        if (_m.LocateTarget is { } t)
            TargetBox.SelectedItem = TargetBox.Items.Cast<Choice>().FirstOrDefault(c => c.Item == t);
        _suppress = false;

        var target = _m.LocateTarget;
        Gauge.Rssi = target?.IsStale == false ? target.Rssi : -100;
        Gauge.Caption = target is null ? "Nenhuma rede selecionada" : target.IsStale ? "Fora de alcance" : Proximity(target.Rssi);
        Gauge.Redraw();

        Chart.Series = target is null ? [] : [target];
        Chart.Window = TimeSpan.FromSeconds(60);
        Chart.ShowPercent = AppSettings.ShowPercent;
        Chart.Redraw();

        UpdateBeepRate();
    }

    private static string Proximity(int rssi) => rssi switch
    {
        >= -45 => "Muito perto — você está ao lado do AP",
        >= -55 => "Perto",
        >= -65 => "Próximo",
        >= -75 => "Distante",
        _ => "Muito distante",
    };

    private void UpdateBeepRate()
    {
        var t = _m.LocateTarget;
        if (t is null || t.IsStale || !SoundToggle.IsOn) { _beepTimer.Stop(); return; }
        // -40 dBm => 150 ms between beeps, -90 dBm => 1.8 s
        double ms = 150 + (Math.Clamp(-t.Rssi, 40, 90) - 40) * 33;
        _beepTimer.Interval = TimeSpan.FromMilliseconds(ms);
        if (!_beepTimer.IsRunning) _beepTimer.Start();
    }

    private void Beep()
    {
        var t = _m.LocateTarget;
        if (t is null) return;
        int freq = 500 + Math.Clamp(t.Rssi + 100, 0, 70) * 15;
        Tone.Play(freq, 45);
    }

    private void TargetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || TargetBox.SelectedItem is not Choice c) return;
        _stoppedManually = false;
        _m.LocateTarget = c.Item;
        OnUpdated(null, EventArgs.Empty);
    }

    private void SoundToggle_Toggled(object sender, RoutedEventArgs e)
    {
        AppSettings.LocateSound = SoundToggle.IsOn;
        UpdateBeepRate();
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        _stoppedManually = true;
        _m.LocateTarget = null;
        _beepTimer.Stop();
        TargetBox.SelectedItem = null;
        OnUpdated(null, EventArgs.Empty);
    }
}
