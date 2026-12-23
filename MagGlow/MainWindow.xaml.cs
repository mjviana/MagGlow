using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace MagGlow;

public partial class MainWindow : Window
{
    readonly bool _demo; readonly string? _shots; readonly FakeStrip? _fake;
    readonly Settings _settings; readonly CancellationTokenSource _stop = new();
    readonly TranslateTransform _drift = new();
    readonly List<Rgb> _palette = [new(255, 45, 85), new(175, 82, 222), new(10, 132, 255)];
    StripApi? _api; List<Scene> _scenes = [];
    int _chip, _leds = 300, _tab, _briMin = 1; bool _right = true, _sync, _ready, _streaming;
    Motion _motion = Motion.All[0]; Motion? _peek; List<Rgb> _look = [];
    DateTime _touched = DateTime.MinValue;
    string? _now; readonly List<(string Name, Button Card, UIElement Mark)> _cards = [];

    public MainWindow(bool demo, string? shots)
    {
        _demo = demo; _shots = shots; _settings = demo ? new() : Settings.Load(); if (demo) _fake = new();
        Appearance.Mode = _settings.Appearance; InitializeComponent(); ShowMode();
        Appearance.Changed += () => { foreach (UIElement e in new UIElement[] { Wheel, Paint, Bri, Ct, Speed, Preview }) e.InvalidateVisual(); Dimmer(); };
        if (shots != null) { WindowStartupLocation = WindowStartupLocation.Manual; Left = -5000; ShowInTaskbar = ShowActivated = false; }
        var fit = Math.Min(1, Math.Min(SystemParameters.WorkArea.Width * .95 / 960, SystemParameters.WorkArea.Height * .95 / 700));
        Width = 960 * fit; Height = 700 * fit;
        IsVisibleChanged += (_, _) => Drift(); StateChanged += (_, _) => Drift();
        Ct.Track = Ui.Gradient([.. Enumerable.Range(0, 6).Select(i => Rgb.FromKelvin(2127 + i * 875))]);
        foreach (var h in "FF3B30 FF9500 FFD60A 30D158 64D2FF 0A84FF 5E5CE6 BF5AF2 FF2D55".Split(' '))
        {
            var c = Rgb.Parse(h)!.Value; var b = Dot(c, 34, false); b.Margin = new(0, 0, 9, 9); b.Click += (_, _) => { Aim(c); PickColour(); }; Swatches.Children.Add(b);
        }
        Wheel.Picked += WheelPicked; Paint.Brush = () => Wheel.Value; Paint.Painted += () => { Mark(null); SetLook(Paint.Colours); _want.Paint = true; Painting(true); Push(); };
        EffectName.Text = "My effect"; _keep.Tick += (_, _) => SaveLook(); RestoreLook();
        BuildMotions(Motion.All); BuildChips(); SpeedLabel(); Preview.Source = () => new(_peek ?? _motion, _palette, TransTime / 10.0, _right);
        SetLook([Wheel.Value]); Hex.Text = "#" + Wheel.Value.Hex; BriText.Text = "80%"; OffSwitch.IsChecked = _settings.OffAtShutdown; _ready = true;
        Loaded += (_, _) => Begin();
        if (!demo) _tray = new(Reveal, () => { Reveal(); if (!SettingsPanel.IsVisible) Gear_Click(this, new()); }, Exit);
        Closed += (_, _) => { _tray?.Dispose(); _stop.Cancel(); _api?.Dispose(); _fake?.Dispose(); };
    }

    // ---------------------------------------------------------------- window

    readonly Tray? _tray; bool _exiting, _begun; CancellationTokenSource? _wake;
    async void Begin()
    {
        if (_begun) return; _begun = true;
        await Task.WhenAll(_shots != null ? Capture() : Run(), KeepPainting());
    }
    /// <summary>Used when Windows starts: everything runs, but only the icon next to the clock shows.</summary>
    public async void StartHidden() { Begin(); await TurnOnAtStart(); }
    /// <summary>Closing the window keeps MagGlow running next to the clock, so it can turn the lights off with the PC.</summary>
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_exiting && (_tray != null || _shots != null))
        {
            e.Cancel = true; Hide();
            if (_tray != null && !_settings.TrayHintShown) { _tray.Hint(); _settings.TrayHintShown = true; _settings.Save(); }
        }
        base.OnClosing(e);
    }
    public void Reveal()
    {
        Show(); if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        if (_shots is null) Activate();
        _wake?.Cancel();
    }
    public void Exit() { if (_keep.IsEnabled) SaveLook(); _exiting = true; Close(); Application.Current.Shutdown(); }

    // ---------------------------------------------------------------- connection

    async Task Run()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                if (_api is null) await Connect(); else { await Pause(); await Refresh(); }
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested) { }
            catch (NotPairedException) { Forget(); }
            catch (Exception e) when (Expected(e)) { Lost(); try { await Task.Delay(2000, _stop.Token); } catch (OperationCanceledException) { } }
        }
    }
    /// <summary>Time between looks at the strip: longer while hidden, and cut short when the window opens.</summary>
    async Task Pause()
    {
        using var c = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token); _wake = c;
        try { await Task.Delay(IsVisible ? 3000 : 30000, c.Token); }
        catch (OperationCanceledException) when (!_stop.IsCancellationRequested) { }
        finally { _wake = null; }
    }
    static bool Expected(Exception e) => e is HttpRequestException or SocketException or JsonException or IOException or TaskCanceledException or InvalidOperationException or FormatException;
    void Lost() { _api?.Dispose(); _api = null; _streaming = false; Status("Can't reach the strip. Trying again…"); }
    void Forget() { _api?.Dispose(); _api = null; if (!_demo) { _settings.SetToken(null); _settings.Save(); } }
    void Status(string s) => StatusText.Text = s;

    void Gear_Click(object s, RoutedEventArgs e)
    {
        if (!_demo) StartSwitch.IsChecked = AutoStart.Enabled;   // it can also be changed in Task Manager
        OnSwitch.IsChecked = StartSwitch.IsChecked == true && _settings.OnAtStart;
        SettingsPanel.Visibility = Visibility.Visible; Done.Focus();
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut }; var t = TimeSpan.FromMilliseconds(220);
        SettingsPanel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, t));
        foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) SheetScale.BeginAnimation(p, new DoubleAnimation(.94, 1, t) { EasingFunction = ease });
    }
    void ShowMode() { foreach (RadioButton r in Looks.Children) r.IsChecked = (string)r.Content == Appearance.Mode; }
    void Look_Checked(object s, RoutedEventArgs e)
    {
        if (!_ready) return;
        Appearance.Mode = _settings.Appearance = (string)((RadioButton)s).Content; if (!_demo) _settings.Save();
    }
    void CloseSettings() { SettingsPanel.Visibility = Visibility.Collapsed; Gear.Focus(); }
    void Done_Click(object s, RoutedEventArgs e) => CloseSettings();
    void SettingsPanel_Click(object s, MouseButtonEventArgs e) { if (e.OriginalSource == SettingsPanel) CloseSettings(); }
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && SettingsPanel.IsVisible) { CloseSettings(); e.Handled = true; }
        base.OnPreviewKeyDown(e);
    }

    // The lights can only turn on with the PC if MagGlow starts with it, so that switch is greyed out and off without this one.
    void StartSwitch_Click(object s, RoutedEventArgs e) { if (StartSwitch.IsChecked != true) OnSwitch.IsChecked = false; SaveStart(); }
    void OnSwitch_Click(object s, RoutedEventArgs e) => SaveStart();
    void SaveStart()
    {
        _settings.OnAtStart = OnSwitch.IsChecked == true;
        if (!_demo) { AutoStart.Enabled = StartSwitch.IsChecked == true; _settings.Save(); }
    }
    /// <summary>Waits for someone to sign in, then gives the Wi-Fi and the strip a few minutes to appear.</summary>
    async Task TurnOnAtStart()
    {
        if (!_settings.OnAtStart) return;
        while (AutoStart.Locked && !_exiting) await Task.Delay(2000);
        for (var end = DateTime.UtcNow.AddMinutes(5); _api is null && !_exiting && DateTime.UtcNow < end;) await Task.Delay(300);
        if (_api is null || _exiting) return;
        Power.IsChecked = true; Power_Click(this, new());
    }

    void OffSwitch_Click(object s, RoutedEventArgs e) { _settings.OffAtShutdown = OffSwitch.IsChecked == true; if (!_demo) _settings.Save(); }
    /// <summary>Windows closes the app right after this returns, so it waits (briefly) for the strip to answer.</summary>
    public void TurnOffForShutdown()
    {
        _exiting = _shots is null;
        if (_keep.IsEnabled) SaveLook();
        if (!_settings.OffAtShutdown || _api is not { } a) return;
        _streaming = false;
        a.CancelPending();
        // The strip sometimes needs over a second. Windows gives an app about five.
        try { Task.Run(() => a.SetStateAsync(on: false)).Wait(4000); } catch (AggregateException) { }
    }

    async Task Connect()
    {
        var token = _demo ? FakeStrip.Token : _settings.GetToken();
        if (_demo) { await Use(new StripApi("127.0.0.1", _fake!.Port, token, _fake.StreamPort)); return; }
        if (token != null && _settings.Host != "")
        {
            var a = new StripApi(_settings.Host, _settings.Port, token);
            try { await Use(a); return; } catch (Exception e) when (Expected(e)) { a.Dispose(); Status("Looking for your strip…"); }
        }
        if (token is null) { PairPanel.Visibility = Visibility.Visible; PairText.Text = "Make sure the strip is plugged in and on the same Wi‑Fi as this PC."; PairState.Text = "Looking for your strip…"; }
        var all = await Discovery.FindAsync(TimeSpan.FromSeconds(5), _stop.Token);
        var f = all.FirstOrDefault(x => x.Id == _settings.Id) ?? (token is null ? all.FirstOrDefault(x => x.Name.Contains("MAGRGB", StringComparison.OrdinalIgnoreCase)) ?? all.FirstOrDefault() : null);
        if (f is null) { Status("Can't find the strip on this network. Trying again…"); return; }
        if (token is null) { token = await Pair(f); if (token is null) return; _settings.SetToken(token); }
        _settings.Id = f.Id; _settings.Host = f.Host; _settings.Port = f.Port; _settings.Save();
        await Use(new StripApi(f.Host, f.Port, token));
    }

    void ShowPairing(string name)
    {
        PairPanel.Visibility = Visibility.Visible;
        PairTitle.Text = "Found your strip"; PairText.Text = $"{name}\n\nOn your phone, open the Nanoleaf app, go to this strip's settings and tap “Connect to API”."; PairState.Text = "Waiting for you to tap it…";
    }

    async Task<string?> Pair(Found f)
    {
        ShowPairing(f.Name);
        using var a = new StripApi(f.Host, f.Port);
        for (int bad = 0; bad < 5;)
        {
            _stop.Token.ThrowIfCancellationRequested();
            try { if (await a.TryPairAsync() is { } t) return t; bad = 0; } catch (Exception e) when (Expected(e)) { bad++; }
            await Task.Delay(1500, _stop.Token);
        }
        return null;
    }

    async Task Use(StripApi a)
    {
        var i = await a.GetInfoAsync(); _scenes = await a.GetScenesAsync();
        try { _leds = Math.Max(1, await a.GetLengthAsync()); } catch (Exception e) when (Expected(e)) { }
        try { var m = await a.GetMotionsAsync(); var have = Motion.All.Where(x => m.Contains(x.Uuid)).ToArray(); if (have.Length > 0) BuildMotions(have); } catch (Exception e) when (Expected(e)) { }
        _api = a; NameText.Text = i.Name; Status(_demo ? "Demo — no real strip" : "Connected"); PairPanel.Visibility = Visibility.Collapsed;
        BuildScenes();
        // Carry on with the painting after a restart, unless something else has been chosen since, for example on the phone.
        if (_painting) { if (i.Mode == "effect" && await a.GetSceneAsync() == Painted) { _streaming = true; _open = false; } else Painting(false); }
        await Show(i);
    }

    async Task Refresh()
    {
        if (_api is not { } a) return;
        var began = DateTime.UtcNow;
        // Something else, such as the phone app, took over from the painting.
        if (_streaming && !_pushing && await a.GetSceneAsync() != Painted && _touched < began) { _streaming = false; Painting(false); }
        var i = await a.GetInfoAsync();
        if (began - _touched > TimeSpan.FromSeconds(3) && _touched < began && !_pushing) await Show(i);
        Status(_demo ? "Demo — no real strip" : "Connected");
    }

    async Task Show(StripInfo i)
    {
        _sync = true;
        _briMin = Math.Max(1, i.BrightnessMin); Bri.Minimum = _briMin; Bri.Value = i.Brightness; BriText.Text = $"{i.Brightness}%"; Power.IsChecked = i.On; Ct.Minimum = i.CtMin; Ct.Maximum = i.CtMax;
        if (i.Mode != "effect" || _streaming) Mark(null);
        if (i.Mode == "hs") { if (_tab == 0) { Wheel.Show(i.Hue, i.Sat / 100.0); Hex.Text = "#" + Wheel.Value.Hex; } SetLook([Rgb.FromHsv(i.Hue, i.Sat / 100.0)]); }
        else if (i.Mode == "ct") { Ct.Value = i.Ct; SetLook([Rgb.FromKelvin(i.Ct)]); }
        else if (_streaming) SetLook(Paint.Colours);
        else if (_api is { } a) { var n = await a.GetSceneAsync(); Mark(n.StartsWith('*') || n == "" ? null : n); if (_scenes.FirstOrDefault(s => s.Name == n) is { } s) SetLook(s.Palette, true); else if (_themes.SelectMany(t => t.Scenes).FirstOrDefault(x => x.Name == n) is { } m) SetLook(m.Palette, true); else if (_settings.Effect is { } f && f.Name == n) SetLook(_palette, true); }
        _sync = false; Dimmer();
    }

    // ---------------------------------------------------------------- sending: only the newest value of each kind goes out

    sealed class Want { public bool? On; public int? Bri; public (int, int)? Hs; public int? Ct; public bool Paint; }
    Want _want = new(); bool _pushing;
    async void Push()
    {
        _touched = DateTime.UtcNow; Dimmer();
        if (_pushing) return; _pushing = true;
        await Do(async a =>
        {
            while (true)
            {
                var w = _want; _want = new();
                if (w.Paint && w.Hs is null && w.Ct is null) { if (!_streaming) { await a.StartStreamAsync(); _streaming = _open = true; } await a.StreamAsync(Paint.Colours, _leds); }
                if (w.Hs != null || w.Ct != null) _streaming = false;
                if (w.On != null || w.Bri != null || w.Hs != null || w.Ct != null) await a.SetStateAsync(w.On, w.Bri, w.Hs, w.Ct);
                else if (!w.Paint) return;
                _touched = DateTime.UtcNow; await Task.Delay(40);
            }
        });
        _pushing = false;
    }

    /// <summary>Frames can get lost and the strip shows nothing without them, so the painting is sent continuously.</summary>
    async Task KeepPainting()
    {
        while (!_stop.IsCancellationRequested)
        {
            if (Power.IsChecked != true) _open = false;   // ask the strip to listen again once it is back on
            else if (_streaming && !_pushing && _api is { } a)
                try { if (!_open) { await a.StartStreamAsync(); _open = true; } await a.StreamAsync(Paint.Colours, _leds); }
                catch (Exception e) when (Expected(e) || e is ObjectDisposedException or NotPairedException) { }
            await Task.Delay(100);
        }
    }

    async Task<bool> Do(Func<StripApi, Task> f)
    {
        if (_api is not { } a) { _want = new(); return false; }
        _touched = DateTime.UtcNow;
        try { await f(a); return true; }
        catch (NotPairedException) { Forget(); }
        catch (HttpRequestException e) when (e.StatusCode != null) { Status(e.Message); }   // refused, but still connected
        catch (ObjectDisposedException) { }
        catch (Exception e) when (Expected(e)) { if (_api == a) Lost(); }
        return false;
    }

    // ---------------------------------------------------------------- remembering

    const string Painted = "*ExtControl*";   // what the strip says it plays during a painting
    bool _painting, _open; readonly System.Windows.Threading.DispatcherTimer _keep = new() { Interval = TimeSpan.FromSeconds(1) };
    /// <summary>Notes whether the painting is what the strip should show. Saved a moment later, not on every brush stroke.</summary>
    void Painting(bool on) { if (!on && !_painting) return; _painting = on; _keep.Stop(); _keep.Start(); }
    void SaveLook()
    {
        _keep.Stop(); _settings.PaintingOn = _painting; _settings.Painting = [.. Paint.Colours.Select(c => c.Hex)];
        if (!_demo) try { _settings.Save(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
    void RestoreLook()
    {
        if (_settings.Painting?.Select(Rgb.Parse).OfType<Rgb>().ToArray() is { Length: PaintStrip.Zones } p) { p.CopyTo(Paint.Colours, 0); Paint.InvalidateVisual(); _painting = _settings.PaintingOn; }
        if (_settings.Effect is not { } f) return;
        var colours = (f.Colours ?? []).Select(Rgb.Parse).OfType<Rgb>().Take(7).ToList(); if (colours.Count == 0) return;
        _palette.Clear(); _palette.AddRange(colours); _chip = 0; _motion = Motion.All.FirstOrDefault(m => m.Name == f.Motion) ?? _motion;
        Speed.Value = f.Speed; EffectName.Text = f.Name; if (_right != f.Right) Dir_Click(this, new());
    }

    // ---------------------------------------------------------------- looks

    void SetLook(IReadOnlyList<Rgb> p, bool moving = false)
    {
        if (moving == (Bar.Background is LinearGradientBrush { RelativeTransform: TranslateTransform t } && t == _drift) && p.SequenceEqual(_look)) return;
        _look = [.. p]; var b = Ui.Gradient(p, moving); if (moving && b is GradientBrush g) g.RelativeTransform = _drift;
        Bar.Background = Glow.Background = b; _moving = moving && b is GradientBrush; Drift();
        var c = p.Count == 0 ? default : new Rgb((byte)p.Average(x => x.R), (byte)p.Average(x => x.G), (byte)p.Average(x => x.B));
        _lightness = .299 * c.R + .587 * c.G + .114 * c.B; Lettering();
        Ambient.Fill = new RadialGradientBrush(c.Color(), Color.FromArgb(0, c.R, c.G, c.B));
    }
    bool _moving, _drifting; double _slow = 1;
    /// <summary>
    /// Moves the bar's colours, but only while there's something to see, so MagGlow costs next to nothing beside the clock.
    /// 30 frames a second look the same here as the 144 of a fast screen, for a third of the work.
    /// </summary>
    void Drift()
    {
        bool run = _moving && IsVisible && WindowState != WindowState.Minimized; if (run == _drifting) return; _drifting = run;
        var a = run ? new DoubleAnimation(0, 1, TimeSpan.FromSeconds(9 * _slow)) { RepeatBehavior = RepeatBehavior.Forever } : null;
        if (a != null) Timeline.SetDesiredFrameRate(a, MotionPreview.FrameRate); _drift.BeginAnimation(TranslateTransform.XProperty, a);
    }
    double _lightness; double BarStrength => Power.IsChecked == true ? .3 + .7 * Bri.Value / 100 : .07;
    /// <summary>Dark lettering on light scenes. In light mode, a dimmed bar also lets the light page show through.</summary>
    void Lettering()
    {
        double v = BarStrength; bool bright = (Appearance.IsLight ? _lightness * v + 243 * (1 - v) : _lightness) > 165;
        NowText.Foreground = bright ? new Rgb(22, 22, 28).Brush() : Brushes.White; NowShadow.Color = bright ? Colors.White : Colors.Black; NowShadow.Opacity = bright ? .7 : .9;
    }
    void Dimmer()
    {
        double v = BarStrength; Lettering();
        void To(UIElement e, double o) => e.BeginAnimation(OpacityProperty, new DoubleAnimation(o, TimeSpan.FromMilliseconds(220)));
        To(Bar, v); To(Glow, v * .8); To(Ambient, v * .36);
    }
    static Button Dot(Rgb c, double size, bool ring)
    {
        var f = new FrameworkElementFactory(typeof(System.Windows.Shapes.Ellipse));
        f.SetValue(System.Windows.Shapes.Shape.FillProperty, new TemplateBindingExtension(BackgroundProperty)); f.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, ring ? "Ring" : "Edge"); f.SetValue(System.Windows.Shapes.Shape.StrokeThicknessProperty, ring ? 3.0 : 1.0);
        var b = new Button { Width = size, Height = size, Template = new ControlTemplate(typeof(Button)) { VisualTree = f } };
        Tint(b, c); return b;
    }
    static void Tint(Button dot, Rgb c) { dot.Background = c.Brush(); dot.ToolTip = "#" + c.Hex; System.Windows.Automation.AutomationProperties.SetName(dot, "Colour " + c.Hex); }

    // ---------------------------------------------------------------- shared controls

    void Tab_Checked(object s, RoutedEventArgs e)
    {
        if (!_ready) return;
        _tab = Tabs.Children.IndexOf((UIElement)s); static Visibility V(bool b) => b ? Visibility.Visible : Visibility.Collapsed;
        ColourTab.Visibility = V(_tab == 0); ScenesTab.Visibility = V(_tab == 1); Split.Visibility = V(_tab != 1); CreateTab.Visibility = V(_tab == 2); PaintTab.Visibility = V(_tab == 3);
        if (_tab == 2) Aim(_palette[_chip]);
    }
    void Aim(Rgb c) { var (h, s) = c.ToHs(); Wheel.Show(h, s); Hex.Text = "#" + c.Hex; }
    void WheelPicked()
    {
        Hex.Text = "#" + Wheel.Value.Hex;
        if (_tab == 0) PickColour(); else if (_tab == 2) { _palette[_chip] = Wheel.Value; Tint((Button)Chips.Children[_chip], Wheel.Value); }   // rebuilding the row on every movement would make it flicker
    }
    void PickColour() { Painting(false); Mark(null); SetLook([Wheel.Value]); Power.IsChecked = true; _want.On = true; _want.Ct = null; _want.Hs = ((int)Math.Round(Wheel.Hue) % 360, (int)Math.Round(Wheel.Sat * 100)); Push(); }
    void Power_Click(object s, RoutedEventArgs e) { _want.On = Power.IsChecked == true; Push(); }
    void Bri_Changed(object s, RoutedPropertyChangedEventArgs<double> e) { if (!_ready || _sync) return; BriText.Text = $"{(int)Bri.Value}%"; _want.Bri = (int)Bri.Value; Push(); }
    void Ct_Changed(object s, RoutedPropertyChangedEventArgs<double> e) { if (!_ready || _sync) return; Painting(false); Mark(null); SetLook([Rgb.FromKelvin(Ct.Value)]); Power.IsChecked = true; _want.On = true; _want.Hs = null; _want.Ct = (int)Ct.Value; Push(); }
    void Hex_KeyDown(object s, KeyEventArgs e) { if (e.Key == Key.Enter && Rgb.Parse(Hex.Text) is { } c) { Aim(c); PickColour(); } }
    void Min_Click(object s, RoutedEventArgs e) => Close();
    void Close_Click(object s, RoutedEventArgs e) => Close();

    // ---------------------------------------------------------------- scenes

    readonly (List<Theme> Themes, List<string> Problems) _file = Theme.Load(Theme.FilePath);
    List<Theme> _themes => _file.Themes; List<string> _problems => _file.Problems;
    void BuildScenes()
    {
        Scenes.Children.Clear(); _cards.Clear();
        foreach (var p in _problems) Scenes.Children.Add(new TextBlock { Text = p, Width = 870, TextWrapping = TextWrapping.Wrap, Margin = new(2, 0, 0, 12), Style = (Style)FindResource("Label") });
        foreach (var t in _themes)
        {
            Heading(t.Name);
            foreach (var x in t.Scenes) Card(x.Name, x.Mood, new(x.Motion, x.Palette, x.Step / 10.0, true), async a => { await a.SetStateAsync(on: true); await a.WriteEffectAsync(false, x.Name, x.Motion, x.Palette, x.Step, true); });
        }
        Heading("On your strip");
        foreach (var sc in _scenes) Card(sc.Name, null, new(sc.Motion ?? Motion.All[0], sc.Palette, sc.Step / 10.0, sc.Right), async a => { await a.SetStateAsync(on: true); await a.PlaySceneAsync(sc.Name); });
        if (_scenes.Count == 0) Scenes.Children.Add(new TextBlock { Text = "No scenes on the strip yet. Make one under Create.", Style = (Style)FindResource("Label") });
        Mark(_now);
    }
    /// <summary>Shows which scene is playing: a ring and tick on its card, and its name on the bar.</summary>
    void Mark(string? name)
    {
        _now = name; NowText.Text = name ?? ""; NowText.Visibility = name is null ? Visibility.Collapsed : Visibility.Visible;
        foreach (var (n, card, mark) in _cards)
        {
            mark.Visibility = n == name ? Visibility.Visible : Visibility.Collapsed;
            System.Windows.Automation.AutomationProperties.SetItemStatus(card, n == name ? "Playing" : "");
        }
    }
    void Heading(string t) => Scenes.Children.Add(new TextBlock { Text = t, Width = 870, FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new(2, Scenes.Children.Count == 0 ? 0 : 12, 0, 12) });
    /// <summary>Pointing at a card, or reaching it with the keyboard, plays its scene on the card. The lights don't change.</summary>
    static void PlayOnHover(Button card, UIElement still, MotionPreview show)
    {
        bool on = false;
        void Go(bool start)
        {
            if (on == start) return; on = start; still.Visibility = Visibility.Visible;
            if (start && show.Visibility != Visibility.Visible) { show.Restart(); show.Visibility = Visibility.Visible; }
            var a = new DoubleAnimation(start ? 1 : 0, TimeSpan.FromMilliseconds(220)); a.Completed += (_, _) => { if (on != start) return; if (on) still.Visibility = Visibility.Hidden; else show.Visibility = Visibility.Collapsed; };   // the still picture would shine through at the edges
            show.BeginAnimation(OpacityProperty, a);
        }
        card.MouseEnter += (_, _) => Go(true); card.MouseLeave += (_, _) => Go(false); card.GotKeyboardFocus += (_, _) => Go(true); card.LostKeyboardFocus += (_, _) => Go(card.IsMouseOver);
        card.IsVisibleChanged += (_, _) => { if (!card.IsVisible) Go(false); };
    }
    /// <summary>Scenes can take a minute per step, so cards play slow ones faster to show all their colours.</summary>
    const double LongestStep = 1.5;
    void Card(string title, string? mood, Effect scene, Func<StripApi, Task> play)
    {
        var palette = scene.Colours;
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new(16, 0, 12, 11) };
        text.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = Brushes.White });
        if (mood != null) text.Children.Add(new TextBlock { Text = mood, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = new SolidColorBrush(Color.FromArgb(215, 255, 255, 255)) });
        var card = new Grid { Width = 206, Height = 98 };
        var still = new Border { CornerRadius = new(20), Background = Ui.Gradient(palette) }; card.Children.Add(still);
        var show = new MotionPreview { Corner = 20, Height = double.NaN, Opacity = 0, Visibility = Visibility.Collapsed, Source = () => scene with { Step = Math.Min(LongestStep, scene.Step) * _slow } };
        card.Children.Add(show);
        card.Children.Add(new Border { CornerRadius = new(20), Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(215, 0, 0, 0), 90) });
        card.Children.Add(text);
        var mark = new Grid();
        var edge = new Border { CornerRadius = new(20), BorderThickness = new(3) }; edge.SetResourceReference(Border.BorderBrushProperty, "Ring"); mark.Children.Add(edge);
        mark.Children.Add(new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new(13),
            Background = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new(0, 11, 11, 0),
            Child = new TextBlock { Text = "\uE73E", FontFamily = new("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 13, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        });
        card.Children.Add(mark);
        var b = new Button { Content = card, Padding = new(0), Margin = new(0, 0, 13, 13), Background = Brushes.Transparent };
        System.Windows.Automation.AutomationProperties.SetName(b, title);
        if (palette.Count > 0) PlayOnHover(b, still, show);
        b.Click += async (_, _) => { if (await Do(play)) Playing(title, palette); }; _cards.Add((title, b, mark));
        Scenes.Children.Add(b);
    }
    void Playing(string name, IReadOnlyList<Rgb> p) { _streaming = false; Painting(false); Mark(name); Power.IsChecked = true; SetLook(p, true); Dimmer(); }

    // ---------------------------------------------------------------- create

    /// <summary>Pointing at a motion, or reaching it with the keyboard, shows it in the preview without choosing it.</summary>
    void Peek(RadioButton r, Motion m)
    {
        void Stop() { if (_peek == m) _peek = null; }
        r.MouseEnter += (_, _) => _peek = m; r.MouseLeave += (_, _) => Stop(); r.GotKeyboardFocus += (_, _) => _peek = m; r.LostKeyboardFocus += (_, _) => Stop();
    }
    void BuildMotions(Motion[] all)
    {
        Motions.Children.Clear(); _peek = null; if (!all.Contains(_motion)) _motion = all[0];
        foreach (var m in all) { var r = new RadioButton { Content = m.Name, FontSize = 13, IsChecked = m == _motion }; r.Checked += (_, _) => { _motion = m; Dir.IsEnabled = m.Directional; }; Peek(r, m); Motions.Children.Add(r); }
        Dir.IsEnabled = _motion.Directional;
    }
    void BuildChips()
    {
        Chips.Children.Clear();
        for (int i = 0; i < _palette.Count; i++)
        { int n = i; var b = Dot(_palette[i], 38, i == _chip); b.Margin = new(0, 0, 9, 0); b.Click += (_, _) => { _chip = n; Aim(_palette[n]); BuildChips(); }; Chips.Children.Add(b); }
        void Small(string t, string label, Action f) { var b = new Button { Content = t, Width = 38, Height = 38, Padding = new(0), FontSize = 18, Margin = new(0, 0, 9, 0), ToolTip = label }; System.Windows.Automation.AutomationProperties.SetName(b, label); b.Click += (_, _) => { f(); Aim(_palette[_chip]); BuildChips(); }; Chips.Children.Add(b); }
        if (_palette.Count < 7) Small("+", "Add colour", () => { _palette.Add(Rgb.FromHsv((Wheel.Hue + 50) % 360, Math.Max(.6, Wheel.Sat))); _chip = _palette.Count - 1; });
        if (_palette.Count > 1) Small("−", "Remove selected colour", () => { _palette.RemoveAt(_chip); _chip = Math.Min(_chip, _palette.Count - 1); });
    }
    /// <summary>Slider 0..100 to the strip's 10..0.2 seconds per step, evenly by feel.</summary>
    int TransTime => (int)Math.Round(100 * Math.Pow(.02, Speed.Value / 100));
    void SpeedLabel() => SpeedText.Text = $"Speed — {TransTime / 10.0:0.0} s per step";
    void Speed_Changed(object s, RoutedPropertyChangedEventArgs<double> e) { if (_ready) SpeedLabel(); }
    void Dir_Click(object s, RoutedEventArgs e) { _right = !_right; Dir.Content = _right ? "→ Right" : "← Left"; }
    async void Play_Click(object s, RoutedEventArgs e) => await SendEffect(false);
    async void Save_Click(object s, RoutedEventArgs e) => await SendEffect(true);
    async Task SendEffect(bool save)
    {
        var name = EffectName.Text.Trim(); if (name == "") name = "My effect"; List<Rgb> p = [.. _palette];
        if (save && _scenes.Any(x => x.Name == name)) { Status($"“{name}” already exists. Choose another name."); return; }
        if (await Do(async a =>
        {
            await a.SetStateAsync(on: true); await a.WriteEffectAsync(save, name, _motion, p, TransTime, _right);
            if (save) { _scenes = await a.GetScenesAsync(); BuildScenes(); }
        }))
        {
            _settings.Effect = new(name, [.. p.Select(c => c.Hex)], _motion.Name, Speed.Value, _right); _keep.Start(); Playing(name, p); if (save) Status($"Saved “{name}” to the strip");
        }
    }

    // ---------------------------------------------------------------- paint

    void PaintAll(Func<int, Rgb> f) { for (int i = 0; i < PaintStrip.Zones; i++) Paint.Colours[i] = f(i); Paint.Changed(); }
    void Fill_Click(object s, RoutedEventArgs e) { var c = Wheel.Value; PaintAll(_ => c); }
    void Clear_Click(object s, RoutedEventArgs e) => PaintAll(_ => default);
    void Rainbow_Click(object s, RoutedEventArgs e) => PaintAll(i => Rgb.FromHsv(i * 360.0 / PaintStrip.Zones, 1));
    void Blend_Click(object s, RoutedEventArgs e) { Rgb a = Paint.Colours[0], b = Paint.Colours[^1]; PaintAll(i => Rgb.Lerp(a, b, i / (PaintStrip.Zones - 1.0))); }
}
