using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using WiFiInspector.Models;

namespace WiFiInspector.Controls;

/// <summary>
/// Radar view: distance from center = signal strength (closer = stronger), angle is a stable hash of the BSSID.
/// Modern take on the original "Radar" gadget (Gadget-Radar_dBm.svg).
/// </summary>
public sealed class RadarControl : DrawingCanvas
{
    public IReadOnlyList<NetworkItem> Items { get; set; } = [];
    public bool ShowLabels { get; set; } = true;
    public event EventHandler<NetworkItem>? ItemClicked;

    private readonly RotateTransform _sweepRotation = new();
    private Storyboard? _sweep;

    public RadarControl()
    {
        Loaded += (_, _) => StartSweep();
        Unloaded += (_, _) => _sweep?.Stop();
    }

    private void StartSweep()
    {
        var anim = new DoubleAnimation { From = 0, To = 360, Duration = TimeSpan.FromSeconds(4), RepeatBehavior = RepeatBehavior.Forever };
        Storyboard.SetTarget(anim, _sweepRotation);
        Storyboard.SetTargetProperty(anim, "Angle");
        _sweep = new Storyboard();
        _sweep.Children.Add(anim);
        _sweep.Begin();
    }

    protected override void Draw(double w, double h)
    {
        double cx = w / 2, cy = h / 2, R = Math.Min(w, h) / 2 - 18;
        if (R < 20) return;
        var ring = FgBrush(40);

        // Rings at -30 / -50 / -70 / -90 dBm
        int[] levels = [-40, -55, -70, -85, -100];
        foreach (int dbm in levels)
        {
            double r = RadiusFor(dbm, R);
            var e = new Ellipse { Width = r * 2, Height = r * 2, Stroke = ring, StrokeThickness = 1 };
            Canvas.SetLeft(e, cx - r); Canvas.SetTop(e, cy - r);
            Root.Children.Add(e);
            if (dbm > -100) Text($"{dbm}", cx + 3, cy - r - 1, 9, 90);
        }
        Line(cx - R, cy, cx + R, cy, ring);
        Line(cx, cy - R, cx, cy + R, ring);

        // Sweep wedge
        var sweep = new Path
        {
            Data = Wedge(cx, cy, R, -35, 0),
            Fill = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0), EndPoint = new Point(1, 0),
                GradientStops = { new GradientStop { Color = WithAlpha(Accent, 0), Offset = 0 }, new GradientStop { Color = WithAlpha(Accent, 90), Offset = 1 } },
            },
            RenderTransform = _sweepRotation,
            RenderTransformOrigin = new Point(0, 0),
            IsHitTestVisible = false,
        };
        _sweepRotation.CenterX = cx; _sweepRotation.CenterY = cy;
        Root.Children.Add(sweep);

        // Center dot (you)
        var me = new Ellipse { Width = 10, Height = 10, Fill = new SolidColorBrush(Accent) };
        Canvas.SetLeft(me, cx - 5); Canvas.SetTop(me, cy - 5);
        Root.Children.Add(me);

        foreach (var n in Items.OrderBy(i => i.Rssi))
        {
            double r = RadiusFor(n.Rssi, R);
            double angle = (uint)StableHash(n.Bssid) % 360 * Math.PI / 180;
            double x = cx + r * Math.Cos(angle), y = cy + r * Math.Sin(angle);
            double size = n.IsConnected ? 16 : 11;
            var dot = new Ellipse
            {
                Width = size, Height = size, Fill = n.Brush,
                Stroke = n.IsConnected ? FgBrush(230) : null, StrokeThickness = 2,
                Opacity = n.IsStale ? 0.35 : 1,
            };
            ToolTipService.SetToolTip(dot, $"{n.DisplaySsid}\n{n.Bssid}\n{n.Rssi} dBm · canal {n.Channel} · {n.Band}");
            dot.Tapped += (_, _) => ItemClicked?.Invoke(this, n);
            Canvas.SetLeft(dot, x - size / 2); Canvas.SetTop(dot, y - size / 2);
            Root.Children.Add(dot);
            if (ShowLabels && (n.IsConnected || n.Rssi > -75))
                Text(n.DisplaySsid.Length > 18 ? n.DisplaySsid[..17] + "…" : n.DisplaySsid, x + size / 2 + 3, y - 8, 10, 190).IsHitTestVisible = false;
        }
    }

    private static double RadiusFor(int dbm, double R) => R * Math.Clamp((-dbm - 25) / 75.0, 0.06, 1.0);

    private static int StableHash(string s)
    {
        unchecked
        {
            int h = 23;
            foreach (char c in s) h = h * 31 + c;
            return h;
        }
    }

    private static Geometry Wedge(double cx, double cy, double r, double fromDeg, double toDeg)
    {
        double a0 = fromDeg * Math.PI / 180, a1 = toDeg * Math.PI / 180;
        var fig = new PathFigure { StartPoint = new Point(cx, cy), IsClosed = true };
        fig.Segments.Add(new LineSegment { Point = new Point(cx + r * Math.Cos(a0), cy + r * Math.Sin(a0)) });
        fig.Segments.Add(new ArcSegment { Point = new Point(cx + r * Math.Cos(a1), cy + r * Math.Sin(a1)), Size = new Size(r, r), SweepDirection = SweepDirection.Clockwise });
        var g = new PathGeometry();
        g.Figures.Add(fig);
        return g;
    }
}
