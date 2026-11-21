using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WiFiInspector.Services;

namespace WiFiInspector.Pages;

public sealed partial class TestsPage : Page
{
    private readonly WifiMonitor _m = WifiMonitor.Instance;

    public TestsPage()
    {
        InitializeComponent();
        InternetTarget.Text = AppSettings.PingTarget;
    }

    private async void Run_Click(object sender, RoutedEventArgs e)
    {
        RunButton.IsEnabled = false;
        PingProgress.Visibility = Visibility.Visible;
        PingResults.Children.Clear();
        Verdict.IsOpen = false;
        AppSettings.PingTarget = InternetTarget.Text.Trim();
        try
        {
            var ip = _m.Adapter is { } a ? NetworkDiagnostics.GetIpDetails(a.Id) : null;
            var targets = new List<(string name, string? host)>
            {
                ("Gateway (roteador)", ip?.Gateway),
                ("Servidor DNS", ip?.Dns.FirstOrDefault(d => !d.Contains(':')) ?? ip?.Dns.FirstOrDefault()),
                ("Internet", string.IsNullOrWhiteSpace(InternetTarget.Text) ? "1.1.1.1" : InternetTarget.Text.Trim()),
            };
            var results = new List<PingResult?>();
            foreach (var (name, host) in targets)
            {
                if (host is null)
                {
                    AddRow(name, "não disponível neste adaptador", null);
                    results.Add(null);
                    continue;
                }
                var r = await NetworkDiagnostics.PingAsync(name, host);
                results.Add(r);
                AddRow($"{name} · {host}",
                    r.Ok ? $"{r.AvgMs:0} ms médio (mín {r.MinMs:0} / máx {r.MaxMs:0}) · jitter {r.JitterMs:0.0} ms · perda {r.LossPercent:0}%" : "sem resposta",
                    r.Ok && r.LossPercent < 20);
            }

            var (sev, title, msg) = Diagnose(results);
            Verdict.Severity = sev;
            Verdict.Title = title;
            Verdict.Message = msg;
            Verdict.IsOpen = true;
        }
        finally
        {
            RunButton.IsEnabled = true;
            PingProgress.Visibility = Visibility.Collapsed;
        }
    }

    private static (InfoBarSeverity, string, string) Diagnose(List<PingResult?> r)
    {
        var gw = r[0]; var dns = r[1]; var inet = r[2];
        if (gw is { Ok: false }) return (InfoBarSeverity.Error, "Roteador inacessível", "O gateway não respondeu. Verifique se está conectado ao Wi-Fi correto e se o sinal está adequado.");
        if (inet is { Ok: false }) return (InfoBarSeverity.Error, "Sem acesso à internet", "A rede local funciona, mas a internet não responde. O problema provavelmente está no provedor ou no modem.");
        if (dns is { Ok: false }) return (InfoBarSeverity.Warning, "DNS não responde a ping", "Alguns servidores DNS bloqueiam ping; se os sites abrem normalmente, está tudo bem.");
        if (gw is { Ok: true } && (gw.AvgMs > 30 || gw.LossPercent > 5 || gw.JitterMs > 15))
            return (InfoBarSeverity.Warning, "Wi-Fi instável", $"Latência até o roteador de {gw.AvgMs:0} ms com {gw.LossPercent:0}% de perda. Aproxime-se do AP ou troque de canal.");
        if (inet is { Ok: true } && inet.AvgMs > 100)
            return (InfoBarSeverity.Warning, "Internet lenta", $"Latência de {inet.AvgMs:0} ms até a internet.");
        return (InfoBarSeverity.Success, "Conexão saudável", "Roteador, DNS e internet respondendo normalmente.");
    }

    private void AddRow(string title, string detail, bool? ok)
    {
        var g = new Grid { ColumnSpacing = 12 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        string glyph = ok switch { true => "", false => "", _ => "" };
        var brush = ok switch
        {
            true => (Brush)Application.Current.Resources["SystemFillColorSuccessBrush"],
            false => (Brush)Application.Current.Resources["SystemFillColorCriticalBrush"],
            _ => (Brush)Application.Current.Resources["TextFillColorTertiaryBrush"],
        };
        g.Children.Add(new FontIcon { Glyph = glyph, Foreground = brush, FontSize = 16, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 0, 0) });
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"] });
        sp.Children.Add(new TextBlock { Text = detail, Style = (Style)Application.Current.Resources["LabelStyle"], TextWrapping = TextWrapping.Wrap });
        Grid.SetColumn(sp, 1);
        g.Children.Add(sp);
        PingResults.Children.Add(g);
    }

    private async void Speed_Click(object sender, RoutedEventArgs e)
    {
        SpeedButton.IsEnabled = false;
        SpeedProgress.Visibility = Visibility.Visible;
        SpeedProgress.Value = 0;
        try
        {
            var progress = new Progress<double>(p => SpeedProgress.Value = p);
            double mbps = await NetworkDiagnostics.MeasureDownloadMbpsAsync(progress);
            SpeedValue.Text = $"{mbps:0.0} Mbps";
        }
        catch (Exception ex)
        {
            SpeedValue.Text = "falhou";
            App.MainWindow?.ShowError("Teste de velocidade falhou: " + ex.Message);
        }
        finally
        {
            SpeedButton.IsEnabled = true;
            SpeedProgress.Visibility = Visibility.Collapsed;
        }
    }

    private async void Ip_Click(object sender, RoutedEventArgs e)
    {
        IpButton.IsEnabled = false;
        IpValue.Text = "consultando…";
        try { IpValue.Text = await NetworkDiagnostics.GetExternalIpAsync(); }
        catch (Exception ex) { IpValue.Text = "indisponível"; App.MainWindow?.ShowError("Falha ao obter IP público: " + ex.Message); }
        finally { IpButton.IsEnabled = true; }
    }
}
