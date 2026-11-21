using Windows.Storage;

namespace WiFiInspector.Services;

/// <summary>Persists user preferences (replaces HKCU\...\Settings from the 2010 app).</summary>
public static class AppSettings
{
    private static readonly ApplicationDataContainer Store = ApplicationData.Current.LocalSettings;

    private static T Get<T>(string key, T fallback) => Store.Values.TryGetValue(key, out var v) && v is T t ? t : fallback;
    private static void Set<T>(string key, T value) => Store.Values[key] = value;

    public static int ScanIntervalSeconds { get => Get(nameof(ScanIntervalSeconds), 4); set => Set(nameof(ScanIntervalSeconds), value); }
    public static bool ShowPercent { get => Get(nameof(ShowPercent), false); set => Set(nameof(ShowPercent), value); }
    public static bool AutoChartConnected { get => Get(nameof(AutoChartConnected), true); set => Set(nameof(AutoChartConnected), value); }
    public static bool LocateSound { get => Get(nameof(LocateSound), true); set => Set(nameof(LocateSound), value); }
    public static int HistoryMinutes { get => Get(nameof(HistoryMinutes), 5); set => Set(nameof(HistoryMinutes), value); }
    public static string AdapterId { get => Get(nameof(AdapterId), ""); set => Set(nameof(AdapterId), value); }
    public static int Theme { get => Get(nameof(Theme), 0); set => Set(nameof(Theme), value); }
    public static string PingTarget { get => Get(nameof(PingTarget), "1.1.1.1"); set => Set(nameof(PingTarget), value); }
    public static bool DemoMode { get => Get(nameof(DemoMode), false); set => Set(nameof(DemoMode), value); }
}
