using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace MagGlow;

/// <summary>Light and dark mode. Every colour of the interface has a name here and a value for each mode.</summary>
public static class Appearance
{
    public const string Automatic = "Automatic", Light = "Light", Dark = "Dark";

    // Light mode uses Apple's own page, card and switch colours. The grey text is darker than Apple's, to reach the contrast Apple asks for.
    static readonly (string Name, string Dark, string Light)[] Colours =
    [
        ("Page", "#0B0B0F", "#F2F2F7"), ("Card", "#14FFFFFF", "#FFFFFF"), ("Sheet", "#1C1C22", "#F2F2F7"),
        ("Ink", "#F5F5F7", "#1D1D1F"), ("Dim", "#A1A1AA", "#636368"), ("Line", "#1CFFFFFF", "#1F3C3C43"),
        ("Scrim", "#B30B0B0F", "#66000000"), ("PairScrim", "#D90B0B0F", "#66000000"),
        ("Fill", "#22FFFFFF", "#1F787880"), ("ChromeFill", "#14FFFFFF", "#1F787880"), ("Field", "#18FFFFFF", "#1F787880"),
        ("PrimaryFill", "#F5F5F7", "#1D1D1F"), ("PrimaryInk", "#111114", "#FFFFFF"),
        ("Track", "#14FFFFFF", "#1F787880"), ("BareTrack", "#00FFFFFF", "#1F787880"), ("Pill", "#30FFFFFF", "#FFFFFF"),
        ("SwitchOff", "#33FFFFFF", "#33787880"), ("SwitchOn", "#30D158", "#34C759"),
        ("Level", "#F5F5F5", "#7C7C80"), ("Knob", "#32000000", "#B3FFFFFF"), ("Ring", "#FFFFFF", "#1D1D1F"),
        ("Edge", "#30FFFFFF", "#1A000000"), ("Focused", "#CCFFFFFF", "#B3000000"), ("Scroll", "#40FFFFFF", "#40000000"),
    ];

    static string _mode = Automatic; static bool? _shown;
    public static event Action? Changed;
    public static bool IsLight => _shown == true;
    /// <summary>What Windows is set to under Personalisation, Colours. Dark if Windows doesn't say.</summary>
    public static bool WindowsIsLight => Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0) is 1;

    public static string Mode { get => _mode; set { _mode = value is Light or Dark ? value : Automatic; Apply(); } }
    /// <summary>Follows Windows while MagGlow is running.</summary>
    public static void Watch() => SystemEvents.UserPreferenceChanged += (_, _) => Application.Current?.Dispatcher.BeginInvoke(Apply);

    static void Apply()
    {
        bool light = _mode == Light || _mode == Automatic && WindowsIsLight;
        if (_shown == light) return; _shown = light;
        foreach (var (name, d, l) in Colours) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(light ? l : d)); b.Freeze(); Application.Current.Resources[name] = b; }
        Changed?.Invoke();
    }

    public static SolidColorBrush Brush(string name) => (SolidColorBrush)Application.Current.Resources[name];

    /// <summary>How well text stands out, from 1 to 21. Apple asks for at least 4.5.</summary>
    public static double Contrast(string text, params string[] layers)
    {
        Color back = Colors.Black; foreach (var l in layers) back = Over(Brush(l).Color, back);
        double a = Luminance(Over(Brush(text).Color, back)), b = Luminance(back); return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
    }
    static Color Over(Color c, Color back) { double k = c.A / 255.0; byte M(byte x, byte y) => (byte)Math.Round(x * k + y * (1 - k)); return Color.FromRgb(M(c.R, back.R), M(c.G, back.G), M(c.B, back.B)); }
    static double Luminance(Color c) { static double F(byte v) { double x = v / 255.0; return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4); } return .2126 * F(c.R) + .7152 * F(c.G) + .0722 * F(c.B); }
}
