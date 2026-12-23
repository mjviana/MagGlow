using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MagGlow;

/// <summary>What to show: a motion, its colours, the seconds each step takes and the direction.</summary>
public readonly record struct Effect(Motion Motion, IReadOnlyList<Rgb> Colours, double Step, bool Right);

/// <summary>A small strip that plays an effect on screen. Drawn from Nanoleaf's descriptions, so the real strip can differ a little.</summary>
public sealed class MotionPreview : FrameworkElement
{
    public const int FrameRate = 30;
    const int Leds = 48, Patches = 12;
    public Func<Effect>? Source { get; set; }
    /// <summary>Above 1 for the README video, which is recorded in slow motion.</summary>
    public double Slow { get; set; } = 1;
    public double Phase { get; private set; }
    /// <summary>The corner radius. Fully round with a thin edge if it isn't set.</summary>
    public double? Corner { get; set; }
    public void Restart() => Phase = 0;
    readonly WriteableBitmap _leds = new(Leds, 1, 96, 96, PixelFormats.Bgr32, null);
    readonly byte[] _pixels = new byte[Leds * 4]; readonly ImageBrush _brush;
    readonly DispatcherTimer _timer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromSeconds(1.0 / FrameRate) }; long _last;

    public MotionPreview()
    {
        _brush = new(_leds) { Stretch = Stretch.Fill }; IsHitTestVisible = false; Height = 24;
        // Only runs while it can be seen.
        _timer.Tick += (_, _) => Tick(); IsVisibleChanged += (_, _) => { _timer.IsEnabled = IsVisible; _last = Environment.TickCount64; if (IsVisible) Tick(); };
    }

    void Tick()
    {
        if (Source is null) return;
        long now = Environment.TickCount64; var f = Source(); Phase += Math.Min(.1, (now - _last) / 1000.0) / (f.Step * Slow); _last = now;
        for (int i = 0; i < Leds; i++) { var c = At(f, (i + .5) / Leds, Phase); _pixels[i * 4] = c.B; _pixels[i * 4 + 1] = c.G; _pixels[i * 4 + 2] = c.R; }
        _leds.WritePixels(new(0, 0, Leds, 1), _pixels, Leds * 4, 0);
    }

    /// <summary>The colour at x (0 is the left end, 1 the right) after a number of steps.</summary>
    public static Rgb At(Effect f, double x, double phase)
    {
        var p = f.Colours; if (!f.Right && f.Motion.Directional) x = 1 - x;
        int i = (int)Math.Floor(phase); double t = phase - i;
        Rgb Turn(double k) => Mix(p[i % p.Count], p[(i + 1) % p.Count], k);
        switch (f.Motion.Name)
        {
            case "Wheel": double w = (x - phase / p.Count) % 1; if (w < 0) w++; w *= p.Count; int a = (int)w; return Mix(p[a % p.Count], p[(a + 1) % p.Count], w - a);
            case "Fade": return Turn(Ease(t * 1.5 - .5));
            case "Pulse": return Mix(default, p[i % p.Count], .06 + .94 * Math.Pow(Math.Sin(Math.PI * t), 2));
            case "Highlight" or "Random":
                int n = Math.Min(Patches - 1, (int)(x * Patches)); double u = phase + Chance(n, -1); int j = (int)Math.Floor(u);
                Rgb Pick(int step) => p[f.Motion.Name == "Random" ? (int)(Chance(n, step) * p.Count) : p.Count == 1 || Chance(n, step) < .8 ? 0 : 1 + (int)(Chance(n, step + 7919) * (p.Count - 1))];
                return Mix(Pick(j), Pick(j + 1), Ease((u - j) * 1.6 - .6));
            default: return Turn(Ease((t * 1.35 - x) / .3));
        }
    }
    static double Ease(double t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    static Rgb Mix(Rgb a, Rgb b, double t) { byte M(byte x, byte y) => (byte)Math.Round(x + (y - x) * t); return new(M(a.R, b.R), M(a.G, b.G), M(a.B, b.B)); }
    /// <summary>Always the same number from 0 up to 1 for the same patch and step.</summary>
    static double Chance(int patch, int step)
    {
        unchecked { uint h = (uint)patch * 374761393u + (uint)step * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; h *= 2246822519u; h ^= h >> 13; return h / 4294967296.0; }
    }

    protected override void OnRender(DrawingContext d)
    {
        double r = Corner ?? ActualHeight / 2; d.DrawRoundedRectangle(_brush, null, new(0, 0, ActualWidth, ActualHeight), r, r);
        if (Corner is null) d.DrawRoundedRectangle(null, new Pen(Appearance.Brush("Edge"), 1), new(.5, .5, ActualWidth - 1, ActualHeight - 1), r, r);
    }
}
