using Microsoft.UI.Xaml.Controls;
using WiFiInspector.Services;

namespace WiFiInspector.Pages;

public sealed partial class ChannelsPage : Page
{
    private readonly WifiMonitor _m = WifiMonitor.Instance;

    public ChannelsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => { _m.Updated += OnUpdated; OnUpdated(null, EventArgs.Empty); };
        Unloaded += (_, _) => _m.Updated -= OnUpdated;
    }

    private void BandBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args) => OnUpdated(null, EventArgs.Empty);

    private void OnUpdated(object? sender, EventArgs e)
    {
        string band = BandBar.SelectedItem?.Text ?? "2,4 GHz";
        var live = _m.Networks.Where(n => !n.IsStale).ToList();
        Graph.Band = band;
        Graph.Items = live;
        Graph.Redraw();

        int count = live.Count(n => n.Band == band);
        var mine = _m.ConnectedNetwork;
        string message;
        if (band == "2,4 GHz")
        {
            var best = ChannelAdvisor.Best24(live);
            message = $"{count} redes nesta banda. Use apenas os canais 1, 6 ou 11 para evitar sobreposição. Sugestão: canal {best.channel} ({best.reason}).";
        }
        else if (band == "5 GHz")
        {
            var best = ChannelAdvisor.Best5(live);
            message = $"{count} redes nesta banda. Sugestão: canal {best.channel} ({best.reason}). Canais 52–144 usam DFS e podem mudar com radares.";
        }
        else
        {
            message = count == 0
                ? "Nenhuma rede de 6 GHz detectada. O Wi-Fi 6E/7 exige adaptador e roteador compatíveis."
                : $"{count} redes em 6 GHz — espectro amplo e pouco congestionado.";
        }
        if (mine is not null && mine.Band == band)
        {
            int neighbours = live.Count(n => n != mine && n.Band == band && Math.Abs(n.Channel - mine.Channel) < (band == "2,4 GHz" ? 5 : 1 + mine.Width / 10));
            message += $" Sua rede “{mine.DisplaySsid}” está no canal {mine.Channel} com {neighbours} vizinho(s) sobrepostos.";
        }
        Advice.Message = message;
    }
}
