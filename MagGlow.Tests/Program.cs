using MagGlow;
int fails = 0;
void Check(string name, bool ok) { Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}"); if (!ok) fails++; }
async Task<bool> Throws<T>(Func<Task> f) where T : Exception { try { await f(); return false; } catch (T) { return true; } }

// The three LEDs of the example frame in Nanoleaf's documentation
Check("stream frame matches the docs", StripApi.Frame([(128, new(255, 0, 0)), (23, new(255, 0, 255)), (282, new(128, 255, 0))], 5)
    .SequenceEqual(Convert.FromHexString("0003" + "0080FF0000000005" + "0017FF00FF000005" + "011A80FF00000005")));
bool round = true;
for (int h = 0; h < 360; h += 7) { var (h2, s2) = Rgb.FromHsv(h, .8).ToHs(); round &= Math.Abs(h2 - h) < 1 && Math.Abs(s2 - .8) < .01; }
Check("colour conversion round trip", round);
Check("junk mDNS packets are ignored", Discovery.Parse([1, 2, 3], "x") is null && Discovery.Parse(Enumerable.Repeat((byte)0xC0, 60).ToArray(), "x") is null);

var (themes, problems) = Theme.Load(Theme.FilePath);
Check("scenes.json loads", problems.Count == 0 && themes is [{ Name: "Middle-earth", Scenes.Count: 12 }]);
Check("scene details", themes[0].Scenes[7] is { Name: "The Balrog", Mood: "Shadow and flame", Motion.Name: "Flow", Step: 8, Palette: [{ Hex: "FF2A00" }, _, _, _, { Hex: "FFA500" }] });
Check("missing scenes.json is fine", Theme.Load("does-not-exist.json") is { Themes.Count: 0, Problems.Count: 0 });
Check("broken scenes.json is explained", Theme.Parse("[\n{ oops") is { Themes.Count: 0, Problems: [var broken] } && broken.Contains("line 2"));
Check("wrongly shaped scenes.json is explained", Theme.Parse("{}").Problems.Count == 1 && Theme.Parse("[null, {}, { \"scenes\": [null] }]").Problems.Count == 1);
var mixed = Theme.Parse("""
    [{ "name": "Space", "scenes": [
        { "name": "Mars", "colours": ["#FF4400"] },
        { "name": "Mars", "colours": ["#FF4400"] },
        { "name": "Typo", "colours": ["#GG0000"] },
        { "name": "None" },
        { "name": "Dance", "colours": ["#FF4400"], "motion": "Jump" },
        { "name": "Frozen", "colours": ["#FF4400"], "secondsPerStep": 0 },
    ] }, { "name": "Sea", "scenes": [{ "name": "Deep", "colours": ["#0011FF"], "motion": "fade", "secondsPerStep": 2.5 }] }]
    """);
Check("good scenes load beside bad ones", mixed.Themes is [{ Name: "Space", Scenes: [{ Name: "Mars", Step: 40 }] }, { Name: "Sea", Scenes: [{ Motion.Name: "Fade", Step: 25 }] }] && mixed.Problems.Count == 5);

using var fake = new FakeStrip(); using var api = new StripApi("127.0.0.1", fake.Port, null, fake.StreamPort);
Check("pairing refused while window closed", await api.TryPairAsync() is null);
fake.PairingOpen = true; Check("pairing", await api.TryPairAsync() == FakeStrip.Token);
await api.SetStateAsync(true, 42, (300, 77)); var i = await api.GetInfoAsync();
Check("colour and brightness", i is { On: true, Brightness: 42, Hue: 300, Sat: 77, Mode: "hs" });
await api.SetStateAsync(ct: 3000); Check("white", await api.GetInfoAsync() is { Ct: 3000, Mode: "ct" });
var scenes = await api.GetScenesAsync(); Check("scenes with palettes", scenes.Count == 8 && scenes[0].Palette.Count == 7);
await api.PlaySceneAsync("Sunset"); Check("play scene", await api.GetSceneAsync() == "Sunset");
Check("unknown scene reports an error", await Throws<HttpRequestException>(() => api.PlaySceneAsync("nope")));
foreach (var m in Motion.All) await api.WriteEffectAsync(false, "x", m, [new(255, 0, 0), new(0, 0, 255)], 20, true);
Check("motions", (await api.GetMotionsAsync()).Count == 6);
await api.WriteEffectAsync(true, "Mine", Motion.All[0], [new(255, 0, 0)], 20, true);
Check("save effect", (await api.GetScenesAsync()).Any(s => s.Name == "Mine"));
await api.StartStreamAsync(); await Task.Delay(300); await api.StreamAsync([new(255, 0, 0), new(0, 255, 0), new(0, 0, 255)], await api.GetLengthAsync()); await Task.Delay(300);
lock (fake.Leds) Check("paint reaches all 300 LEDs", fake.Leds.Count == 300 && fake.Leds[0].R == 255 && fake.Leds[150].G == 255 && fake.Leds[299].B == 255);
using var bad = new StripApi("127.0.0.1", fake.Port, "wrong"); Check("bad token detected", await Throws<NotPairedException>(() => bad.GetInfoAsync()));
if (args.Contains("--find")) foreach (var f in await Discovery.FindAsync(TimeSpan.FromSeconds(5))) Console.WriteLine($"     found: {f}");
Console.WriteLine(fails == 0 ? "ALL PASSED" : $"{fails} FAILED");
return fails;
