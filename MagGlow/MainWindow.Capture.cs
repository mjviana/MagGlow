using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagGlow;

/// <summary>Developer aid: --shots FOLDER checks every screen in demo mode and saves pictures; --record FOLDER saves the README's pictures and demo frames.</summary>
public partial class MainWindow
{
    static void Hover(UIElement r, bool over) => r.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0) { RoutedEvent = over ? System.Windows.Input.Mouse.MouseEnterEvent : System.Windows.Input.Mouse.MouseLeaveEvent });
    Task Capture() => Environment.GetCommandLineArgs().Contains("--record") ? Record() : TakeShots();

    void SavePicture(string path, double scale)
    {
        var b = new RenderTargetBitmap((int)(960 * scale), (int)(700 * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32); b.Render(Root); b.Freeze();
        _saves.Add(Task.Run(() => { var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); using var f = File.Create(path); p.Save(f); }));
    }
    readonly List<Task> _saves = [];

    async Task Record()
    {
        Appearance.Mode = Appearance.Dark; ShowMode();
        // The first-time screen, before any strip is connected
        Directory.CreateDirectory(_shots!); ShowPairing("Secretlab MAGRGB"); await Task.Delay(500); SavePicture(Path.Combine(_shots!, "pair.png"), 2);
        await Connect(); NameText.Text = "Secretlab MAGRGB"; Status("Connected"); Dimmer(); await Task.Delay(600);
        string At(string n) => Path.Combine(_shots!, n + ".png");
        void Tab(int i) => ((RadioButton)Tabs.Children[i]).IsChecked = true;
        void Press(Button b) => b.RaiseEvent(new(Button.ClickEvent));
        Button Named(string n) => Scenes.Children.OfType<Button>().First(b => System.Windows.Automation.AutomationProperties.GetName(b) == n);
        async Task Still(string n) { await Task.Delay(700); SavePicture(At(n), 2); }

        // Still pictures
        await Still("colour"); StartSwitch.IsChecked = _settings.OnAtStart = true; Press(Gear); await Still("settings"); Press(Done); Tab(1); Press(Named("Rivendell")); await Still("scenes");
        Tab(2); Press(Named("The Shire")); await SendEffect(false); await Still("create");
        Tab(3); Rainbow_Click(this, new()); await Still("paint");
        Tab(1); Press(Named("Rivendell")); Appearance.Mode = Appearance.Light; await Still("light"); Appearance.Mode = Appearance.Dark; Tab(3);
        Clear_Click(this, new()); Tab(0); Aim(Rgb.FromHsv(265, .85)); PickColour(); await Task.Delay(500);

        // Animated demo, with a drawn mouse pointer. Recorded in slow motion so large frames keep up; times.txt has normal speed.
        const double Slow = 2.3; Task Wait(int ms) => Task.Delay((int)(ms * Slow)); Preview.Slow = _slow = Slow;
        var tip = new TranslateTransform(560, 420);
        var pointer = new System.Windows.Shapes.Path { Data = Geometry.Parse("M0,0 L0,22 L5.5,17 L9,25 L13,23.2 L9.6,15.6 L17,15.6 Z"), Fill = Brushes.White, Stroke = Brushes.Black, StrokeThickness = 1.4, RenderTransform = tip, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false };
        Root.Children.Add(pointer);
        bool rolling = true; var times = new List<string>(); var clock = System.Diagnostics.Stopwatch.StartNew();
        async Task Roll() { for (int n = 0; rolling; n++) { long t = clock.ElapsedMilliseconds; times.Add(((int)(t / Slow)).ToString(System.Globalization.CultureInfo.InvariantCulture)); SavePicture(At($"f{n:0000}"), 1.5); await Task.Delay((int)Math.Max(1, 66 * Slow - (clock.ElapsedMilliseconds - t))); } times.Add(((int)(clock.ElapsedMilliseconds / Slow)).ToString(System.Globalization.CultureInfo.InvariantCulture)); }
        var roll = Roll();
        Point Mid(FrameworkElement e, double fx = .5, double fy = .5) => e.TranslatePoint(new(e.ActualWidth * fx, e.ActualHeight * fy), Root);
        async Task Glide(int ms, Func<double, Point> where, Action<double>? act = null)
        {
            var w = System.Diagnostics.Stopwatch.StartNew(); double k;
            do { k = Math.Min(1, w.ElapsedMilliseconds / (ms * Slow)); double e = k * k * (3 - 2 * k); act?.Invoke(e); var p = where(e); tip.X = p.X; tip.Y = p.Y; await Task.Delay(15); } while (k < 1);
        }
        Task To(Point b, int ms = 550) { Point a = new(tip.X, tip.Y); return Glide(ms, e => a + (b - a) * e); }
        Point OnWheel(double h, double s) { double a = h * Math.PI / 180, r = (Wheel.ActualWidth / 2 - 12) * s; var c = Mid(Wheel); return new(c.X + Math.Cos(a) * r, c.Y + Math.Sin(a) * r); }
        async Task Go(int i) { await To(Mid((FrameworkElement)Tabs.Children[i])); Tab(i); await Wait(450); }

        await Wait(500); await To(OnWheel(265, .85));
        await Glide(3000, e => OnWheel((265 + 330 * e) % 360, .85), e => { Wheel.Show((265 + 330 * e) % 360, .85); WheelPicked(); });
        Point OnBar() => Mid(Bri, .03 + .94 * (Bri.Value - 1) / 99); await To(OnBar());
        await Glide(700, _ => OnBar(), e => Bri.Value = Math.Round(80 - 55 * e)); await Glide(700, _ => OnBar(), e => Bri.Value = Math.Round(25 + 70 * e));
        await Go(1); foreach (var n in new[] { "The Shire", "Minas Tirith", "The Balrog", "Paths of the Dead" }) { var c = Named(n); await To(Mid(c)); Hover(c, true); await Wait(1100); Press(c); await Wait(900); Hover(c, false); }
        await Go(2);
        foreach (var n in new[] { "Wheel", "Pulse" }) { var m = Motions.Children.OfType<RadioButton>().First(r => (string)r.Content == n); await To(Mid(m)); Hover(m, true); await Wait(1300); Hover(m, false); }
        var play = CreateTab.Children.OfType<DockPanel>().Last().Children.OfType<Button>().First(); await To(Mid(play)); Press(play); await Wait(1500);
        await Go(3);
        (double H, double From, double To)[] strokes = [(205, 0, .36), (320, .36, .68), (35, .68, 1)];
        foreach (var (h, from, to) in strokes)
        {
            await To(OnWheel(h, .95), 400); Wheel.Show(h, .95); await To(Mid(Paint, from + .015), 400);
            await Glide(600, e => Mid(Paint, from + .015 + (to - from - .03) * e), e => { for (int z = (int)(from * 30); z <= Math.Min(29, (from + (to - from) * e) * 30); z++) Paint.Colours[z] = Wheel.Value; Paint.Changed(); });
        }
        var rainbow = PaintTab.Children.OfType<StackPanel>().Last().Children.OfType<Button>().ElementAt(2); await Wait(400); await To(Mid(rainbow)); Press(rainbow); await Wait(1500);
        rolling = false; await roll; await Task.WhenAll(_saves); File.WriteAllLines(Path.Combine(_shots!, "times.txt"), times); Exit();
    }

    async Task TakeShots()
    {
        Appearance.Mode = Appearance.Dark; ShowMode();
        await Connect(); Directory.CreateDirectory(_shots!); var log = new List<string>();
        async Task Shot(string n)
        {
            await Task.Delay(500); var b = new RenderTargetBitmap(960, 700, 96, 96, PixelFormats.Pbgra32); b.Render(Root);
            var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); using var f = File.Create(Path.Combine(_shots!, n + ".png")); p.Save(f);
        }
        void Tab(int i) => ((RadioButton)Tabs.Children[i]).IsChecked = true;
        void Click(Button b) => b.RaiseEvent(new(Button.ClickEvent));
        async Task Expect(string n, Func<bool> ok) { await Task.Delay(400); log.Add($"{(ok() ? "ok  " : "FAIL")} {n}"); }
        await Shot("1-colour"); Click((Button)Swatches.Children[3]); await Expect("swatch sets hue", () => _fake!.State["hue"]!["value"]!.GetValue<int>() is > 125 and < 150);
        Bri.Value = 35; await Expect("brightness slider", () => _fake!.State["brightness"]!["value"]!.GetValue<int>() == 35);
        Ct.Value = 3000; await Expect("white slider", () => _fake!.State["colorMode"]!.ToString() == "ct"); Bri.Value = 90;
        string Marked() => string.Join(",", _cards.Where(c => c.Mark.Visibility == Visibility.Visible).Select(c => c.Name));
        Tab(1); Button Named(string n) => Scenes.Children.OfType<Button>().First(b => System.Windows.Automation.AutomationProperties.GetName(b) == n);
        foreach (var x in _themes.SelectMany(t => t.Scenes)) { Click(Named(x.Name)); await Expect(x.Name, () => _fake!.Playing == x.Name && Marked() == x.Name); }
        Click(Named("Minas Tirith")); await Shot("2b-bright");
        Click(Named("Mordor")); await Task.Delay(300);
        await Shot("2a-middle-earth"); ScenesTab.ScrollToEnd(); Click(Named("Sunset")); await Expect("scene card", () => _fake!.Playing == "Sunset"); await Shot("2-scenes");
        Tab(2); await SendEffect(true); await Expect("save effect", () => Marked() == "My effect" && _scenes.Any(x => x.Name == "My effect")); await Shot("3-create");

        var row = Chips.Children.Cast<UIElement>().ToArray();
        for (int h = 0; h <= 200; h += 20) { Wheel.Show(h, 1); WheelPicked(); }
        await Task.Delay(100); await Expect("dragging on the wheel recolours one circle and leaves the row alone", () => Chips.Children.Cast<UIElement>().SequenceEqual(row) && _palette[_chip] == Rgb.FromHsv(200, 1) && ((System.Windows.Shapes.Shape)VisualTreeHelper.GetChild(Chips.Children[_chip], 0)).Fill is SolidColorBrush b && b.Color == _palette[_chip].Color());

        // The live preview in Create
        Rgb[] three = [new(255, 0, 0), new(0, 255, 0), new(0, 0, 255)];
        Rgb[] Leds(string motion, double phase, IReadOnlyList<Rgb> p, bool right = true) { var f = new Effect(Motion.All.First(m => m.Name == motion), p, 1, right); return [.. Enumerable.Range(0, 48).Select(i => MotionPreview.At(f, (i + .5) / 48, phase))]; }
        await Expect("preview: Flow pours in from one end, and the other way round for Left", () => { var a = Leds("Flow", .5, three); return a[0] == three[1] && a[47] == three[0] && Leds("Flow", .5, three, false).SequenceEqual(a.Reverse()); });
        await Expect("preview: Wheel keeps moving to the right", () => Leds("Wheel", .25, three)[4] == Leds("Wheel", 0, three)[0] && Leds("Wheel", 3, three).SequenceEqual(Leds("Wheel", 0, three)));
        await Expect("preview: Fade and Pulse move the whole strip together", () => new[] { 0, .4, .8, 1.5 }.All(t => Leds("Fade", t, three).Distinct().Count() == 1 && Leds("Pulse", t, three).Distinct().Count() == 1) && Leds("Pulse", 1, three)[0].G < 20 && Leds("Pulse", 1.5, three)[0].G == 255);
        await Expect("preview: Highlight is mostly the first colour, Random is not", () => { double Share(string m) => Enumerable.Range(0, 400).SelectMany(t => Leds(m, t, three)).Average(c => c.R > 127 ? 1.0 : 0); return Share("Highlight") is > .72 and < .88 && Share("Random") is > .25 and < .42; });
        await Expect("preview: works with 1 to 7 colours", () => { foreach (var m in Motion.All) for (int n = 1; n <= 7; n++) for (double t = 0; t < 20; t += .37) Leds(m.Name, t, [.. Enumerable.Range(0, n).Select(i => Rgb.FromHsv(i * 50, 1))]); return true; });
        var other = Motions.Children.OfType<RadioButton>().First(r => (string)r.Content == "Pulse"); var chosen = _motion;
        Hover(other, true); await Expect("pointing at a motion shows it without choosing it", () => Preview.Source!().Motion.Name == "Pulse" && _motion == chosen); Hover(other, false);
        await Expect("the preview goes back to the chosen motion", () => Preview.Source!().Motion == chosen);
        await Expect("the bar moves for an effect", () => _drifting && _drift.HasAnimatedProperties); SetLook([three[0]]); await Expect("the bar rests for a plain colour", () => !_drifting && !_drift.HasAnimatedProperties); SetLook(three, true); await Expect("the bar moves again", () => _drifting);
        double was = Preview.Phase; await Task.Delay(400); await Expect("the preview moves in Create", () => Preview.Phase > was);
        Tab(1); await Task.Delay(100); was = Preview.Phase; await Task.Delay(400); await Expect("the preview rests on other tabs", () => Preview.Phase == was);
        Tab(3); Rainbow_Click(this, new()); await Task.Delay(1000); await Expect("paint survives lost frames", () => { lock (_fake!.Leds) return _fake.Leds.Count == 300 && _fake.Leds[150].G == 255 && _fake.Frames > 6; }); await Shot("4-paint");
        Tab(0); Click((Button)Swatches.Children[0]); await Task.Delay(400); int sent = _fake!.Frames; await Expect("colour ends painting", () => !_streaming && _fake.Frames == sent && Marked() == "");
        await _api!.PlaySceneAsync("Candy"); _touched = DateTime.MinValue; await Refresh(); await Expect("scene started from the phone is marked", () => Marked() == "Candy" && NowText.Text == "Candy"); Tab(3);
        Power.IsChecked = false; Power_Click(this, new()); await Expect("power", () => !_fake!.State["on"]!["value"]!.GetValue<bool>());
        bool On() => _fake!.State["on"]!["value"]!.GetValue<bool>();
        await _api!.SetStateAsync(on: true); OffSwitch.IsChecked = false; OffSwitch_Click(this, new()); TurnOffForShutdown(); await Expect("lights stay on at shutdown when switched off", On);
        OffSwitch.IsChecked = true; OffSwitch_Click(this, new()); TurnOffForShutdown(); await Expect("lights turn off at shutdown", () => !On());
        Close(); await Expect("closing hides the window", () => !IsVisible); Reveal(); await Expect("opening shows it again", () => IsVisible);
        Min_Click(this, new()); await Expect("minimising hides the window", () => !IsVisible); await _api!.SetStateAsync(on: true); TurnOffForShutdown(); await Expect("lights turn off at shutdown while hidden", () => !On()); Reveal();
        await TurnOnAtStart(); await Expect("lights stay off at startup when switched off", () => !On());
        await Expect("turning on is greyed out without Start with Windows", () => !OnSwitch.IsEnabled); Click(Gear); await Shot("6a-settings-off"); Click(Done);
        StartSwitch.IsChecked = true; StartSwitch_Click(this, new()); await Expect("and available with it", () => OnSwitch.IsEnabled && OnSwitch.IsChecked == false);
        OnSwitch.IsChecked = true; OnSwitch_Click(this, new()); await TurnOnAtStart(); await Expect("lights turn on at startup", On);
        StartSwitch.IsChecked = false; StartSwitch_Click(this, new()); await Expect("not starting with Windows switches both off", () => OnSwitch.IsChecked == false && !OnSwitch.IsEnabled && !_settings.OnAtStart);
        StartSwitch.IsChecked = OnSwitch.IsChecked = true; OnSwitch_Click(this, new());
        // A restart: everything on screen is forgotten, and only what was saved comes back
        async Task Restart(Func<Task>? meanwhile = null)
        {
            TurnOffForShutdown(); var kept = System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(_settings))!;
            _api!.Dispose(); _api = null; _streaming = _open = _painting = false; Array.Fill(Paint.Colours, default); _palette.Clear(); _palette.Add(default); EffectName.Text = ""; _motion = Motion.All[0]; Speed.Value = 0;
            _settings.Painting = kept.Painting; _settings.PaintingOn = kept.PaintingOn; _settings.Effect = kept.Effect; lock (_fake!.Leds) _fake.Leds.Clear();
            RestoreLook(); await Connect(); if (meanwhile != null) await meanwhile();
        }
        bool Lit() { lock (_fake!.Leds) return _fake.Leds.Count == 300 && _fake.Leds[150].G == 255; }
        await _api!.SetStateAsync(on: true); await Refresh(); Rainbow_Click(this, new()); await Task.Delay(700); await Restart();
        await Expect("a painting waits while the strip is off", () => !On() && !Lit() && _streaming);
        await TurnOnAtStart(); await Task.Delay(600); await Expect("a painting comes back after a restart", () => On() && Lit());
        await Restart(() => _api!.PlaySceneAsync("Candy")); await _api!.SetStateAsync(on: true); _touched = DateTime.MinValue; await Refresh(); await Expect("a scene chosen on the phone replaces the painting", () => !_streaming && !_painting && Marked() == "Candy");
        Rainbow_Click(this, new()); await Task.Delay(700); Click(Named("Ice")); await Task.Delay(400); await Restart(); await Expect("a scene chosen after painting stays", () => !_streaming && Marked() == "Ice");
        await Expect("the old painting is still there to use", () => Paint.Colours[15].G == 255);
        _palette.Clear(); _palette.AddRange([new(1, 2, 3), new(200, 100, 50)]); _motion = Motion.All[3]; Speed.Value = 25; EffectName.Text = "Not saved"; await SendEffect(false); await Restart();
        await Expect("an effect from Create stays, with its colours and motion", () => _fake!.Playing == "Not saved" && NowText.Text == "Not saved" && _palette.Count == 2 && _palette[1].R == 200 && _motion.Name == "Pulse" && Speed.Value == 25 && EffectName.Text == "Not saved");
        await _api!.SetStateAsync(on: true); await _api.PlaySceneAsync("Candy"); _touched = DateTime.MinValue; await Refresh(); BuildMotions(Motion.All); BuildChips();
        Tab(1); Click(Gear); await Expect("settings open", () => SettingsPanel.IsVisible && OffSwitch.IsChecked == true); await Shot("6-settings");
        Click(Done); await Expect("settings close", () => !SettingsPanel.IsVisible); await Shot("7-closed");
        ShowPairing("Secretlab MAGRGB 50C"); await Shot("5-pair"); PairPanel.Visibility = Visibility.Collapsed;

        // Scene cards play when pointed at
        PairPanel.Visibility = Visibility.Collapsed; await _api!.SetStateAsync(on: true); _touched = DateTime.MinValue; await Refresh(); Tab(1); ScenesTab.ScrollToTop();
        static MotionPreview Show(Button b) => ((Grid)b.Content).Children.OfType<MotionPreview>().Single();
        var before = _fake!.Playing; var cards = Scenes.Children.OfType<Button>().ToArray(); foreach (var c in cards) Hover(c, true); await Task.Delay(900);
        await Expect("every scene card plays when pointed at", () => cards.Length > 15 && cards.All(c => Show(c) is { Visibility: Visibility.Visible, Opacity: 1, Phase: > .2 }));
        await Expect("cards use their scene's own motion", () => Show(Named("Mordor")).Source!().Motion == _themes[0].Scenes.First(x => x.Name == "Mordor").Motion && Show(Named("My effect")).Source!() is { Right: true, Step: 1, Motion.Name: "Flow" });
        await Shot("6-cards"); await Expect("pointing at a card leaves the lights alone", () => _fake.Playing == before);
        foreach (var c in cards) Hover(c, false); await Task.Delay(500); await Expect("cards rest again", () => cards.All(c => Show(c).Visibility == Visibility.Collapsed && ((Grid)c.Content).Children[0].Visibility == Visibility.Visible));
        Hover(cards[0], true); await Task.Delay(60); Hover(cards[0], false); Hover(cards[0], true); await Task.Delay(500); await Expect("a quick out and in keeps the card playing", () => Show(cards[0]) is { Visibility: Visibility.Visible, Opacity: 1 }); Hover(cards[0], false);

        // Light mode
        void Look(int i) => ((RadioButton)Looks.Children[i]).IsChecked = true;
        bool Readable() => "Ink Dim".Split(' ').All(t => Appearance.Contrast(t, "Page") >= 4.5 && Appearance.Contrast(t, "Page", "Card") >= 4.5 && Appearance.Contrast(t, "Sheet", "Card") >= 4.5 && Appearance.Contrast(t, "Page", "Track") >= 4.5) && Appearance.Contrast("PrimaryInk", "PrimaryFill") >= 7;
        await Expect("text is easy to read in dark mode", () => !Appearance.IsLight && Readable());
        Look(1); await Expect("light mode", () => Appearance.IsLight && _settings.Appearance == "Light" && ((SolidColorBrush)Root.Background).Color.R > 200);
        await Expect("text is easy to read in light mode", Readable);
        await _api!.SetStateAsync(on: true); _touched = DateTime.MinValue; await Refresh();
        Tab(0); await Shot("L1-colour"); Tab(1); ScenesTab.ScrollToTop(); Click(Named("Rivendell")); await Shot("L2-scenes"); Tab(2); await Shot("L3-create"); Tab(3); Rainbow_Click(this, new()); await Shot("L4-paint");
        Click(Gear); await Shot("L5-settings"); Click(Done); Power.IsChecked = false; Power_Click(this, new()); Tab(1); Mark("Mordor"); await Shot("L6-off"); ShowPairing("Secretlab MAGRGB 50C"); await Shot("L7-pair");
        Look(0); await Expect("Automatic follows Windows", () => Appearance.IsLight == Appearance.WindowsIsLight && _settings.Appearance == "Automatic");
        Look(2); await Expect("dark mode again", () => !Appearance.IsLight && ((SolidColorBrush)Root.Background).Color.R < 30);
        File.WriteAllLines(Path.Combine(_shots!, "log.txt"), log); Exit();
    }
}
