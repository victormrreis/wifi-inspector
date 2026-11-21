using WiFiInspector.Models;
using WiFiInspector.Services;

namespace WiFiInspector;

/// <summary>Static helpers used from x:Bind function bindings.</summary>
public static class Converters
{
    public static double StaleOpacity(bool stale) => stale ? 0.45 : 1.0;
    public static string Signal(int rssi) => AppSettings.ShowPercent ? $"{NetworkItem.DbmToPercent(rssi)}%" : $"{rssi} dBm";
}
