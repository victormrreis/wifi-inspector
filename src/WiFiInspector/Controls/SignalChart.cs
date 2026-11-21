using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using WiFiInspector.Models;

namespace WiFiInspector.Controls;

/// <summary>Signal (RSSI) history line chart, one series per network. Replaces the DevExpress XtraCharts history chart.</summary>
public sealed class SignalChart : DrawingCanvas
{
    public IReadOnlyList<NetworkItem> Series { get; set; } = [];
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(5);
    public bool ShowPercent { get; set; }
    public bool Compact { get; set; }

    private const int Top = -20, Bottom = -100;

    protected override void Draw(double w, double h)
    {
        double left = Compact ? 30 : 46, right = 12, top = 10, bottom = Compact ? 18 : 26;
        double pw = w - left - right, ph = h - top - bottom;
        if (pw < 20 || ph < 20) return;
        var grid = FgBrush(28);

        // Quality bands
        AddBand(left, top, pw, ph, -20, -60, Windows.UI.Color.FromArgb(18, 0x2E, 0xB8, 0x72));
        AddBand(left, top, pw, ph, -60, -75, Windows.UI.Color.FromArgb(14, 0xE0, 0xB0, 0x00));
        AddBand(left, top, pw, ph, -75, -100, Windows.UI.Color.FromArgb(14, 0xD9, 0x4A, 0x4A));

        for (int dbm = Top; dbm >= Bottom; dbm -= Compact ? 20 : 10)
        {
            double y = Y(dbm, top, ph);
            Line(left, y, left + pw, y, grid);
            string label = ShowPercent ? $"{NetworkItem.DbmToPercent(dbm)}%" : $"{dbm}";
            Text(label, left - 6, y - 7, 10, 130, HorizontalAlignment.Right);
        }

        var now = DateTime.Now;
        var start = now - Window;
        int ticks = Compact ? 2 : 5;
        for (int i = 0; i <= ticks; i++)
        {
            double x = left + pw * i / ticks;
            var t = start + Window * i / ticks;
            Line(x, top, x, top + ph, grid);
            if (!Compact || i == ticks)
                Text(i == ticks ? "agora" : $"-{(now - t).TotalSeconds:0}s", x, top + ph + 4, 10, 130, HorizontalAlignment.Center);
        }

        foreach (var s in Series)
        {
            var pts = new PointCollection();
            foreach (var sample in s.History)
            {
                if (sample.Time < start) continue;
                double x = left + pw * (sample.Time - start).TotalSeconds / Window.TotalSeconds;
                pts.Add(new Point(x, Y(sample.Rssi, top, ph)));
            }
            if (pts.Count == 0) continue;
            if (pts.Count == 1) pts.Add(new Point(pts[0].X + 1, pts[0].Y));

            // soft fill under the connected network
            if (s.IsConnected && !Compact)
            {
                var fill = new PointCollection();
                foreach (var p in pts) fill.Add(p);
                fill.Add(new Point(pts[^1].X, top + ph));
                fill.Add(new Point(pts[0].X, top + ph));
                Root.Children.Add(new Polygon { Points = fill, Fill = new SolidColorBrush(WithAlpha(s.Color, 30)) });
            }

            Root.Children.Add(new Polyline
            {
                Points = pts, Stroke = s.Brush, StrokeThickness = s.IsConnected ? 2.5 : 1.6,
                StrokeLineJoin = PenLineJoin.Round, Opacity = s.IsStale ? 0.45 : 1,
            });
            var last = pts[^1];
            var dot = new Ellipse { Width = 7, Height = 7, Fill = s.Brush };
            Microsoft.UI.Xaml.Controls.Canvas.SetLeft(dot, last.X - 3.5);
            Microsoft.UI.Xaml.Controls.Canvas.SetTop(dot, last.Y - 3.5);
            Root.Children.Add(dot);
        }
    }

    private void AddBand(double left, double top, double pw, double ph, int from, int to, Windows.UI.Color c)
    {
        double y0 = Y(from, top, ph), y1 = Y(to, top, ph);
        var r = new Rectangle { Width = pw, Height = Math.Max(0, y1 - y0), Fill = new SolidColorBrush(c) };
        Microsoft.UI.Xaml.Controls.Canvas.SetLeft(r, left);
        Microsoft.UI.Xaml.Controls.Canvas.SetTop(r, y0);
        Root.Children.Add(r);
    }

    private static double Y(int dbm, double top, double ph) => top + ph * (Top - Math.Clamp(dbm, Bottom, Top)) / (double)(Top - Bottom);
}
