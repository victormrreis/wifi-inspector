using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;

namespace WiFiInspector.Controls;

/// <summary>Base for lightweight vector visualizations drawn into a Canvas; redraws on resize/theme change.</summary>
public abstract class DrawingCanvas : UserControl
{
    protected readonly Canvas Root = new() { Background = new SolidColorBrush(Colors.Transparent) };

    protected DrawingCanvas()
    {
        Content = Root;
        SizeChanged += (_, _) => Redraw();
        ActualThemeChanged += (_, _) => Redraw();
        Loaded += (_, _) => Redraw();
    }

    protected bool Dark => ActualTheme == ElementTheme.Dark;
    protected Color Fg(byte alpha) => Dark ? Color.FromArgb(alpha, 255, 255, 255) : Color.FromArgb(alpha, 0, 0, 0);
    protected SolidColorBrush FgBrush(byte alpha) => new(Fg(alpha));
    protected static Color Accent => (Color)Application.Current.Resources["SystemAccentColor"];

    public void Redraw()
    {
        Root.Children.Clear();
        double w = ActualWidth, h = ActualHeight;
        if (w < 10 || h < 10) return;
        Draw(w, h);
    }

    protected abstract void Draw(double w, double h);

    protected void Line(double x1, double y1, double x2, double y2, Brush stroke, double thickness = 1, DoubleCollection? dash = null)
    {
        Root.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = stroke, StrokeThickness = thickness, StrokeDashArray = dash });
    }

    protected TextBlock Text(string text, double x, double y, double size = 11, byte alpha = 150, HorizontalAlignment align = HorizontalAlignment.Left, Brush? brush = null, bool bold = false)
    {
        var tb = new TextBlock { Text = text, FontSize = size, Foreground = brush ?? FgBrush(alpha), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal };
        tb.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double dx = align switch { HorizontalAlignment.Center => tb.DesiredSize.Width / 2, HorizontalAlignment.Right => tb.DesiredSize.Width, _ => 0 };
        Canvas.SetLeft(tb, x - dx);
        Canvas.SetTop(tb, y);
        Root.Children.Add(tb);
        return tb;
    }

    protected static Color WithAlpha(Color c, byte a) => Color.FromArgb(a, c.R, c.G, c.B);
}
