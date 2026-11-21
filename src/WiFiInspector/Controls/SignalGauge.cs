using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace WiFiInspector.Controls;

/// <summary>270° arc gauge used in Locate mode.</summary>
public sealed class SignalGauge : DrawingCanvas
{
    public int Rssi { get; set; } = -100;
    public string Caption { get; set; } = "";

    protected override void Draw(double w, double h)
    {
        double cx = w / 2, cy = h / 2 + 10, r = Math.Min(w, h) / 2 - 20;
        if (r < 30) return;
        double pct = Math.Clamp((Rssi + 100) / 70.0, 0, 1);
        Root.Children.Add(Arc(cx, cy, r, 135, 270, FgBrush(30), 16));
        Color c = pct > 0.6 ? Color.FromArgb(255, 0x2E, 0xB8, 0x72) : pct > 0.35 ? Color.FromArgb(255, 0xE0, 0xB0, 0x00) : Color.FromArgb(255, 0xD9, 0x4A, 0x4A);
        if (pct > 0.005) Root.Children.Add(Arc(cx, cy, r, 135, 270 * pct, new SolidColorBrush(c), 16));
        double numSize = Math.Clamp(r / 3.0, 28, 64);
        Text($"{Rssi}", cx, cy - numSize * 0.75, numSize, 255, HorizontalAlignment.Center, bold: true);
        Text("dBm", cx, cy + numSize * 0.38, 15, 160, HorizontalAlignment.Center);
        Text(Caption, cx, cy + r * 0.62, 14, 200, HorizontalAlignment.Center, new SolidColorBrush(c), true);
    }

    private static Path Arc(double cx, double cy, double r, double startDeg, double sweepDeg, Brush stroke, double thickness)
    {
        double a0 = startDeg * Math.PI / 180, a1 = (startDeg + sweepDeg) * Math.PI / 180;
        var fig = new PathFigure { StartPoint = new Point(cx + r * Math.Cos(a0), cy + r * Math.Sin(a0)) };
        fig.Segments.Add(new ArcSegment
        {
            Point = new Point(cx + r * Math.Cos(a1), cy + r * Math.Sin(a1)),
            Size = new Size(r, r), IsLargeArc = sweepDeg > 180, SweepDirection = SweepDirection.Clockwise,
        });
        var g = new PathGeometry(); g.Figures.Add(fig);
        return new Path { Data = g, Stroke = stroke, StrokeThickness = thickness, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
    }
}
