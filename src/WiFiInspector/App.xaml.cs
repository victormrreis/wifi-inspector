using Microsoft.UI.Xaml;
using WiFiInspector.Services;

namespace WiFiInspector;

public partial class App : Application
{
    public static MainWindow? MainWindow { get; private set; }

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) =>
        {
            e.Handled = true;
            MainWindow?.ShowError("Erro inesperado: " + e.Exception.Message);
        };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        MainWindow = new MainWindow();
        MainWindow.Activate();
        WifiMonitor.Instance.Start(MainWindow.DispatcherQueue);
    }
}
