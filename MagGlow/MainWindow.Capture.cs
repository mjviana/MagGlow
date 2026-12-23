using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagGlow;

/// <summary>Developer aid: --shots FOLDER checks every screen in demo mode and saves pictures; --record FOLDER saves the README's pictures and demo frames.</summary>
public partial class MainWindow
{
    Task Capture() => Environment.GetCommandLineArgs().Contains("--record") ? Record() : TakeShots();

    void SavePicture(string path, double scale)
    {
        var b = new RenderTargetBitmap((int)(960 * scale), (int)(700 * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32); b.Render(Root); b.Freeze();
        _saves.Add(Task.Run(() => { var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); using var f = File.Create(path); p.Save(f); }));
    }
    readonly List<Task> _saves = [];

    async Task Record()
    {
        // The first-time screen, before any strip is connected
        Directory.CreateDirectory(_shots!); ShowPairing("Secretlab MAGRGB"); await Task.Delay(500); SavePicture(Path.Combine(_shots!, "pair.png"), 2);
        await Connect(); NameText.Text = "Secretlab MAGRGB"; Status("Connected"); Dimmer(); await Task.Delay(600);
        string At(string n) => Path.Combine(_shots!, n + ".png");
        void Tab(int i) => ((RadioButton)Tabs.Children[i]).IsChecked = true;
        void Press(Button b) => b.RaiseEvent(new(Button.ClickEvent));
        Button Named(string n) => Scenes.Children.OfType<Button>().First(b => System.Windows.Automation.AutomationProperties.GetName(b) == n);
        async Task Still(string n) { await Task.Delay(700); SavePicture(At(n), 2); }

        // Still pictures
        await Still("colour"); Press(Gear); await Still("settings"); Press(Done); Tab(1); Press(Named("Rivendell")); await Still("scenes");
        Tab(2); Press(Named("The Shire")); await SendEffect(false); await Still("create");
        Tab(3); Rainbow_Click(this, new()); await Still("paint");
        Clear_Click(this, new()); Tab(0); Aim(Rgb.FromHsv(265, .85)); PickColour(); await Task.Delay(500);

        // Animated demo, with a drawn mouse pointer. Recorded in slow motion so large frames keep up; times.txt has normal speed.
        const double Slow = 2.3; Task Wait(int ms) => Task.Delay((int)(ms * Slow));
        _drift.BeginAnimation(TranslateTransform.XProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromSeconds(9 * Slow)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever });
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
        await Go(1); foreach (var n in new[] { "The Shire", "Minas Tirith", "The Balrog", "Paths of the Dead" }) { await To(Mid(Named(n))); Press(Named(n)); await Wait(1300); }
        await Go(2); var play = CreateTab.Children.OfType<DockPanel>().Last().Children.OfType<Button>().First(); await To(Mid(play)); Press(play); await Wait(1500);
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
        Tab(3); Rainbow_Click(this, new()); await Task.Delay(1000); await Expect("paint survives lost frames", () => { lock (_fake!.Leds) return _fake.Leds.Count == 300 && _fake.Leds[150].G == 255 && _fake.Frames > 6; }); await Shot("4-paint");
        Tab(0); Click((Button)Swatches.Children[0]); await Task.Delay(400); int sent = _fake!.Frames; await Expect("colour ends painting", () => !_streaming && _fake.Frames == sent && Marked() == "");
        await _api!.PlaySceneAsync("Candy"); _touched = DateTime.MinValue; await Refresh(); await Expect("scene started from the phone is marked", () => Marked() == "Candy" && NowText.Text == "Candy"); Tab(3);
        Power.IsChecked = false; Power_Click(this, new()); await Expect("power", () => !_fake!.State["on"]!["value"]!.GetValue<bool>());
        bool On() => _fake!.State["on"]!["value"]!.GetValue<bool>();
        await _api!.SetStateAsync(on: true); OffSwitch.IsChecked = false; OffSwitch_Click(this, new()); TurnOffForShutdown(); await Expect("lights stay on at shutdown when switched off", On);
        OffSwitch.IsChecked = true; OffSwitch_Click(this, new()); TurnOffForShutdown(); await Expect("lights turn off at shutdown", () => !On());
        Close(); await Expect("closing hides the window", () => !IsVisible); Reveal(); await Expect("opening shows it again", () => IsVisible);
        Min_Click(this, new()); await Expect("minimising hides the window", () => !IsVisible); await _api!.SetStateAsync(on: true); TurnOffForShutdown(); await Expect("lights turn off at shutdown while hidden", () => !On()); Reveal();
        Tab(1); Click(Gear); await Expect("settings open", () => SettingsPanel.IsVisible && OffSwitch.IsChecked == true); await Shot("6-settings");
        Click(Done); await Expect("settings close", () => !SettingsPanel.IsVisible); await Shot("7-closed");
        ShowPairing("Secretlab MAGRGB 50C"); await Shot("5-pair");
        File.WriteAllLines(Path.Combine(_shots!, "log.txt"), log); Exit();
    }
}
