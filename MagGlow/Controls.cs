using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagGlow;

public static class Ui
{
    public static Color Color(this Rgb c) => System.Windows.Media.Color.FromRgb(c.R, c.G, c.B);
    public static SolidColorBrush Brush(this Rgb c) => new(c.Color());
    /// <summary>A gradient that can loop without a seam.</summary>
    public static Brush Gradient(IReadOnlyList<Rgb> p, bool loop = false)
    {
        if (p.Count == 0) return new Rgb(120, 120, 130).Brush();
        if (p.Count == 1) return p[0].Brush();
        var g = new LinearGradientBrush { StartPoint = new(0, .5), EndPoint = new(1, .5), SpreadMethod = GradientSpreadMethod.Repeat };
        int n = loop ? p.Count : p.Count - 1;
        for (int i = 0; i <= n; i++) g.GradientStops.Add(new(p[i % p.Count].Color(), (double)i / n));
        return g;
    }
}

public sealed class ColorWheel : FrameworkElement
{
    static readonly ImageBrush Disk = MakeDisk(540);
    public double Hue { get; private set; } = 265;
    public double Sat { get; private set; } = .85;
    public Rgb Value => Rgb.FromHsv(Hue, Sat);
    public event Action? Picked;

    public ColorWheel() { Focusable = true; Cursor = Cursors.Cross; FocusVisualStyle = null; System.Windows.Automation.AutomationProperties.SetName(this, "Colour wheel. Arrow keys change hue and saturation."); }
    public void Show(double h, double s) { Hue = h; Sat = Math.Clamp(s, 0, 1); InvalidateVisual(); }

    static ImageBrush MakeDisk(int n)
    {
        var px = new byte[n * n * 4]; double r = n / 2.0;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            double dx = x + .5 - r, dy = y + .5 - r;
            var c = Rgb.FromHsv((Math.Atan2(dy, dx) * 180 / Math.PI + 360) % 360, Math.Min(1, Math.Sqrt(dx * dx + dy * dy) / r));
            int o = (y * n + x) * 4; px[o] = c.B; px[o + 1] = c.G; px[o + 2] = c.R; px[o + 3] = 255;
        }
        var b = BitmapSource.Create(n, n, 96, 96, PixelFormats.Bgra32, null, px, n * 4); b.Freeze();
        var br = new ImageBrush(b); br.Freeze(); return br;
    }

    double R => Math.Min(ActualWidth, ActualHeight) / 2 - 12;
    Point C => new(ActualWidth / 2, ActualHeight / 2);
    protected override void OnRender(DrawingContext d)
    {
        d.DrawEllipse(Disk, new Pen(Appearance.Brush(IsKeyboardFocused ? "Focused" : "Edge"), 2), C, R, R);
        double a = Hue * Math.PI / 180; var p = new Point(C.X + Math.Cos(a) * R * Sat, C.Y + Math.Sin(a) * R * Sat);
        d.DrawEllipse(new SolidColorBrush(Color.FromArgb(60, 0, 0, 0)), null, p + new Vector(0, 2), 17, 17);
        d.DrawEllipse(Value.Brush(), new Pen(Brushes.White, 4), p, 13, 13);
    }
    void Pick(Point p)
    {
        var v = p - C; Hue = (Math.Atan2(v.Y, v.X) * 180 / Math.PI + 360) % 360; Sat = Math.Min(1, v.Length / R);
        InvalidateVisual(); Picked?.Invoke();
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Focus(); CaptureMouse(); Pick(e.GetPosition(this)); }
    protected override void OnMouseMove(MouseEventArgs e) { if (IsMouseCaptured) Pick(e.GetPosition(this)); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();
    protected override void OnKeyDown(KeyEventArgs e)
    {
        var (h, s) = e.Key switch { Key.Left => (-5, 0.0), Key.Right => (5, 0), Key.Up => (0, .05), Key.Down => (0, -.05), _ => (0, 0) };
        if (h == 0 && s == 0) return;
        Show((Hue + h + 360) % 360, Sat + s); Picked?.Invoke(); e.Handled = true;
    }
}

/// <summary>A thick, rounded slider. With a Track brush the thumb is a ring; otherwise the bar fills up.</summary>
public sealed class PillSlider : Slider
{
    public Brush? Track { get; set; }
    public PillSlider() { Template = null; Height = 34; Cursor = Cursors.Hand; IsMoveToPointEnabled = true; ValueChanged += (_, _) => InvalidateVisual(); }
    double T => Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0;
    protected override void OnRender(DrawingContext d)
    {
        double w = ActualWidth, h = ActualHeight, r = h / 2, x = r + T * (w - h);
        d.DrawRoundedRectangle(Track ?? Appearance.Brush("Fill"), null, new(0, 0, w, h), r, r);
        if (Track != null && Appearance.IsLight) d.DrawRoundedRectangle(null, new Pen(Appearance.Brush("Edge"), 1), new(.5, .5, w - 1, h - 1), r, r);   // its white end would vanish on a white card
        if (Track is null)
        {
            d.DrawRoundedRectangle(Appearance.Brush("Level"), null, new(0, 0, x + r, h), r, r);
            d.DrawEllipse(null, new Pen(Appearance.Brush("Knob"), 1.5), new(x, r), r - 4, r - 4);
        }
        else { d.DrawEllipse(new SolidColorBrush(Color.FromArgb(50, 0, 0, 0)), null, new(x, r + 1), r - 2, r - 2); d.DrawEllipse(null, new Pen(Brushes.White, 4), new(x, r), r - 5, r - 5); }
        if (IsKeyboardFocused) d.DrawRoundedRectangle(null, new Pen(Appearance.Brush("Focused"), 2), new(-3, -3, w + 6, h + 6), r + 3, r + 3);
    }
    void Pick(Point p) => Value = Math.Round(Minimum + Math.Clamp((p.X - ActualHeight / 2) / (ActualWidth - ActualHeight), 0, 1) * (Maximum - Minimum));
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e) { Focus(); CaptureMouse(); Pick(e.GetPosition(this)); e.Handled = true; }
    protected override void OnMouseMove(MouseEventArgs e) { if (IsMouseCaptured) Pick(e.GetPosition(this)); }
    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();
}

/// <summary>The strip as a row of zones to paint on.</summary>
public sealed class PaintStrip : FrameworkElement
{
    public const int Zones = 30;
    public readonly Rgb[] Colours = Enumerable.Repeat(new Rgb(40, 40, 60), Zones).ToArray();
    public Func<Rgb> Brush = () => default;
    public event Action? Painted;
    int _last = -1;
    public PaintStrip() { Cursor = Cursors.Pen; Height = 92; }
    protected override void OnRender(DrawingContext d)
    {
        d.DrawRectangle(Brushes.Transparent, null, new(0, 0, ActualWidth, ActualHeight));
        double w = ActualWidth / Zones;
        for (int i = 0; i < Zones; i++) d.DrawRoundedRectangle(Colours[i].Brush(), new Pen(Appearance.Brush("Edge"), 1), new(i * w + 1.5, 1, w - 3, ActualHeight - 2), 6, 6);
    }
    void Paint(Point p)
    {
        int z = Math.Clamp((int)(p.X / ActualWidth * Zones), 0, Zones - 1), from = _last < 0 ? z : _last; _last = z;
        for (int i = Math.Min(from, z); i <= Math.Max(from, z); i++) Colours[i] = Brush();
        Changed();
    }
    public void Changed() { InvalidateVisual(); Painted?.Invoke(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { CaptureMouse(); Paint(e.GetPosition(this)); }
    protected override void OnMouseMove(MouseEventArgs e) { if (IsMouseCaptured) Paint(e.GetPosition(this)); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { ReleaseMouseCapture(); _last = -1; }
}
