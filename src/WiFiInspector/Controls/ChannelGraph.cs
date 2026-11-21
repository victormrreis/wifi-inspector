using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using WiFiInspector.Models;

namespace WiFiInspector.Controls;

/// <summary>Spectrum-style channel occupancy view: each network is a curve spanning its channel width, height = RSSI.</summary>
public sealed class ChannelGraph : DrawingCanvas
{
    public IReadOnlyList<NetworkItem> Items { get; set; } = [];
    public string Band { get; set; } = "2,4 GHz";

    private (int min, int max, int[] labels) Axis => Band switch
    {
        "5 GHz" => (32, 177, [36, 44, 52, 60, 100, 108, 116, 124, 132, 140, 149, 157, 165, 173]),
        "6 GHz" => (-3, 237, [1, 33, 65, 97, 129, 161, 193, 225]),
        _ => (-1, 15, [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14]),
    };

    // MHz per channel number is 5 on every band.
    protected override void Draw(double w, double h)
    {
        double left = 46, right = 14, top = 12, bottom = 28;
        double pw = w - left - right, ph = h - top - bottom;
        if (pw < 30 || ph < 30) return;
        var (min, max, labels) = Axis;
        double X(double ch) => left + pw * (ch - min) / (max - min);
        double Y(int dbm) => top + ph * (-20 - Math.Clamp(dbm, -100, -20)) / 80.0;
        var grid = FgBrush(28);

        for (int dbm = -20; dbm >= -100; dbm -= 10)
        {
            Line(left, Y(dbm), left + pw, Y(dbm), grid);
            Text($"{dbm}", left - 6, Y(dbm) - 7, 10, 130, HorizontalAlignment.Right);
        }
        foreach (int ch in labels)
        {
            Line(X(ch), top + ph, X(ch), top + ph + 4, FgBrush(90));
            Text(ch.ToString(), X(ch), top + ph + 6, 10, 150, HorizontalAlignment.Center);
        }

        foreach (var n in Items.Where(i => i.Band == Band).OrderBy(i => i.Rssi))
        {
            // Center channel for wide channels on 5/6 GHz: approximate from primary channel and width.
            double center = CenterChannel(n);
            double halfSpan = n.Width / 10.0; // width MHz / 5 MHz per channel / 2
            if (Band == "2,4 GHz") halfSpan = Math.Max(halfSpan, 2); // 22 MHz DSSS mask ~ ±2 channels
            double x0 = X(center - halfSpan), x1 = X(center + halfSpan), yTop = Y(n.Rssi), yBase = top + ph;

            var fig = new PathFigure { StartPoint = new Point(x0, yBase) };
            double inset = (x1 - x0) * 0.18;
            fig.Segments.Add(new BezierSegment { Point1 = new Point(x0 + inset * 0.4, yTop), Point2 = new Point(x0 + inset, yTop), Point3 = new Point(x0 + inset * 1.6, yTop) });
            fig.Segments.Add(new LineSegment { Point = new Point(x1 - inset * 1.6, yTop) });
            fig.Segments.Add(new BezierSegment { Point1 = new Point(x1 - inset, yTop), Point2 = new Point(x1 - inset * 0.4, yTop), Point3 = new Point(x1, yBase) });
            var geo = new PathGeometry(); geo.Figures.Add(fig);
            var path = new Path
            {
                Data = geo, Stroke = n.Brush, StrokeThickness = n.IsConnected ? 2.5 : 1.5,
                Fill = new SolidColorBrush(WithAlpha(n.Color, (byte)(n.IsConnected ? 70 : 35))),
            };
            Microsoft.UI.Xaml.Controls.ToolTipService.SetToolTip(path, $"{n.DisplaySsid}\nCanal {n.Channel} · {n.Width} MHz · {n.Rssi} dBm");
            Root.Children.Add(path);
            Text(n.DisplaySsid.Length > 16 ? n.DisplaySsid[..15] + "…" : n.DisplaySsid, X(center), yTop - 16, 10, 220, HorizontalAlignment.Center, n.Brush, n.IsConnected);
        }
    }

    private static double CenterChannel(NetworkItem n)
    {
        int ch = n.Channel;
        if (n.Band == "2,4 GHz" || n.Width <= 20) return ch;
        int block = n.Width / 5; // channel numbers per block (40 MHz -> 8)
        if (n.Band == "5 GHz")
        {
            int baseCh = ch >= 149 ? 149 : 36;
            int offset = (ch - baseCh) / block * block;
            return baseCh + offset + (block - 4) / 2.0;
        }
        int b6 = (ch - 1) / block * block + 1;
        return b6 + (block - 4) / 2.0;
    }
}
