// Client for the Nanoleaf Matter WiFi Essentials Open API:
// https://nanoleaf.atlassian.net/wiki/spaces/nlapid/pages/2296381472
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MagGlow;

public class NotPairedException() : Exception("The strip no longer accepts this pairing.");

public readonly record struct Rgb(byte R, byte G, byte B)
{
    public string Hex => $"{R:X2}{G:X2}{B:X2}";
    public static Rgb? Parse(string s)
    {
        s = s.Trim().TrimStart('#');
        return s.Length == 6 && int.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out int v)
            ? new((byte)(v >> 16), (byte)(v >> 8), (byte)v) : null;
    }
    public static Rgb FromHsv(double h, double s, double v = 1)
    {
        double F(int n) { double k = (n + h / 60) % 6; return v - v * s * Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1)); }
        return new((byte)Math.Round(F(5) * 255), (byte)Math.Round(F(3) * 255), (byte)Math.Round(F(1) * 255));
    }
    public (double H, double S) ToHs()
    {
        double r = R, g = G, b = B, max = Math.Max(r, Math.Max(g, b)), d = max - Math.Min(r, Math.Min(g, b));
        if (d == 0) return (0, 0);
        double h = max == r ? (g - b) / d : max == g ? 2 + (b - r) / d : 4 + (r - g) / d;
        return ((h * 60 + 360) % 360, d / max);
    }
    /// <summary>Approximate screen colour of a white with this temperature.</summary>
    public static Rgb FromKelvin(double k)
    {
        k /= 100; static byte C(double v) => (byte)Math.Clamp(v, 0, 255);
        return new(C(k <= 66 ? 255 : 329.7 * Math.Pow(k - 60, -0.1332)),
                   C(k <= 66 ? 99.47 * Math.Log(k) - 161.12 : 288.12 * Math.Pow(k - 60, -0.0755)),
                   C(k >= 66 ? 255 : k <= 19 ? 0 : 138.52 * Math.Log(k - 10) - 305.04));
    }
    public static Rgb Lerp(Rgb a, Rgb b, double t) => new((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
}

public record StripInfo(string Name, string Model, string Firmware, bool On, int Brightness, int BrightnessMin,
                        int Hue, int Sat, int Ct, int CtMin, int CtMax, string Mode);

/// <summary>A scene stored on the strip. The motion is null if MagGlow doesn't know it.</summary>
/// <param name="Step">Tenths of a second per step.</param>
public record Scene(string Name, List<Rgb> Palette, Motion? Motion = null, int Step = 10, bool Right = true);

public record Motion(string Name, string Uuid, bool Directional, bool Delay = true)
{
    public static readonly Motion[] All =
    [
        new("Flow", "027842e4-e1d6-4a4c-a731-be74a1ebd4cf", true),
        new("Wheel", "6970681a-20b5-4c5e-8813-bdaebc4ee4fa", true, false),
        new("Fade", "b3fd723a-aae8-4c99-bf2b-087159e0ef53", false),
        new("Pulse", "0794a6b3-f6cc-452d-a900-30081604b7ec", false),
        new("Highlight", "70b7c636-6bf8-491f-89c1-f4103508d642", false),
        new("Random", "ba632d3e-9c2b-4413-a965-510c839b3f71", false),
    ];

    public JsonArray Options(int transTime, bool right, int colours)
    {
        var a = new JsonArray();
        void Add(string n, JsonNode v) => a.Add(new JsonObject { ["name"] = n, ["value"] = v });
        Add("transTime", Math.Clamp(transTime, 1, 600));
        if (Name is not ("Highlight" or "Random")) Add("loop", true);
        if (Delay) Add("delayTime", 0);
        if (Directional) Add("linDirection", right ? "right" : "left");
        if (Name == "Wheel") Add("nColorsPerFrame", Math.Clamp(colours, 2, 50));
        if (Name == "Highlight") Add("mainColorProb", 80.0);
        return a;
    }
}

public sealed class StripApi(string host, int port, string? token = null, int streamPort = 60222) : IDisposable
{
    readonly HttpClient _http = new(new SocketsHttpHandler { MaxConnectionsPerServer = 1 }) { BaseAddress = new($"http://{host}:{port}/api/v1/"), Timeout = TimeSpan.FromSeconds(5) };
    readonly UdpClient _udp = new();

    /// <summary>Asks for a token. Null means the pairing window is not open.</summary>
    public async Task<string?> TryPairAsync()
    {
        using var r = await _http.PostAsync("new", null);
        if (r.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized) return null;
        r.EnsureSuccessStatusCode();
        return token = JsonNode.Parse(await r.Content.ReadAsStringAsync())?["auth_token"]?.GetValue<string>();
    }

    /// <summary>Drops requests still waiting for an answer, so the next one goes out at once.</summary>
    public void CancelPending() => _http.CancelPendingRequests();

    async Task<string> Send(HttpMethod m, string path, JsonNode? body = null)
    {
        using var q = new HttpRequestMessage(m, $"{token}/{path}");
        if (body != null) q.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        using var r = await _http.SendAsync(q);
        if (r.StatusCode == HttpStatusCode.Unauthorized) throw new NotPairedException();
        // Deliberately not EnsureSuccessStatusCode with the URL: it contains the token.
        if (!r.IsSuccessStatusCode) throw new HttpRequestException($"The strip refused the request ({(int)r.StatusCode}).", null, r.StatusCode);
        return await r.Content.ReadAsStringAsync();
    }

    public async Task<StripInfo> GetInfoAsync()
    {
        var j = JsonNode.Parse(await Send(HttpMethod.Get, ""))!; var s = j["state"]!;
        int N(string k, string f, int d) => s[k]?[f] is JsonValue v && v.TryGetValue(out double n) ? (int)n : d;
        string T(string k) => j[k]?.ToString() ?? "";
        return new(T("name"), T("model"), T("firmwareVersion"), s["on"]?["value"]?.GetValue<bool>() ?? false,
            N("brightness", "value", 100), N("brightness", "min", 0), N("hue", "value", 0), N("sat", "value", 0),
            N("ct", "value", 4000), N("ct", "min", 2127), N("ct", "max", 6500), s["colorMode"]?.ToString() ?? "hs");
    }

    static JsonObject Val(JsonNode v) => new() { ["value"] = v };
    public Task SetStateAsync(bool? on = null, int? brightness = null, (int H, int S)? hs = null, int? ct = null)
    {
        var o = new JsonObject();
        if (on is { } p) o["on"] = Val(p);
        if (brightness is { } b) o["brightness"] = Val(b);
        if (hs is { } c) { o["hue"] = Val(c.H); o["sat"] = Val(c.S); }
        if (ct is { } k) o["ct"] = Val(k);
        return Send(HttpMethod.Put, "state", o);
    }

    public async Task<int> GetLengthAsync() => JsonNode.Parse(await Send(HttpMethod.Get, "length"))?["numLEDs"]?.GetValue<int>() ?? 0;
    public async Task<string> GetSceneAsync() { var t = await Send(HttpMethod.Get, "effects/select"); try { return JsonNode.Parse(t)?.ToString() ?? ""; } catch (JsonException) { return t.Trim(); } }
    public Task PlaySceneAsync(string name) => Send(HttpMethod.Put, "effects", new JsonObject { ["select"] = name });
    Task<string> Write(JsonObject w) => Send(HttpMethod.Put, "effects", new JsonObject { ["write"] = w });

    public async Task<List<Scene>> GetScenesAsync()
    {
        var a = JsonNode.Parse(await Write(new() { ["command"] = "requestAll" }))?["animations"]?.AsArray() ?? [];
        return a.Where(x => x?["animName"] != null).Select(x =>
        {
            string? Option(string n) => (x!["pluginOptions"] as JsonArray ?? []).OfType<JsonObject>().FirstOrDefault(o => o["name"]?.ToString() == n)?["value"]?.ToString();
            return new Scene(x!["animName"]!.ToString(), (x["hexPalette"] as JsonArray ?? []).Select(h => Rgb.Parse(h?.ToString() ?? "")).OfType<Rgb>().ToList(),
                Motion.All.FirstOrDefault(m => m.Uuid == x["pluginUuid"]?.ToString()), int.TryParse(Option("transTime"), out int t) && t > 0 ? t : 10, Option("linDirection") != "left");
        }).ToList();
    }

    public async Task<HashSet<string>> GetMotionsAsync()
    {
        var j = JsonNode.Parse(await Write(new() { ["command"] = "requestPlugins" }));
        var a = j as JsonArray ?? (j as JsonObject)?.Select(p => p.Value).OfType<JsonArray>().FirstOrDefault() ?? [];
        return a.Select(x => x is JsonObject o ? o["pluginUuid"]?.ToString() ?? "" : x?.ToString() ?? "").ToHashSet();
    }

    /// <summary>Plays an effect; with save it is also stored on the strip.</summary>
    public Task WriteEffectAsync(bool save, string name, Motion m, IReadOnlyList<Rgb> colours, int transTime, bool right) => Write(new()
    {
        ["command"] = save ? "add" : "display",
        ["animType"] = "plugin",
        ["animName"] = name,
        ["colorType"] = "HSB",
        ["hexPalette"] = new JsonArray([.. colours.Select(c => (JsonNode)c.Hex)]),
        ["pluginType"] = "color",
        ["pluginUuid"] = m.Uuid,
        ["pluginOptions"] = m.Options(transTime, right, colours.Count),
    });

    public Task StartStreamAsync() => Write(new() { ["command"] = "display", ["animType"] = "extControl", ["extControlVersion"] = "v2" });

    public static byte[] Frame(IReadOnlyList<(int Led, Rgb C)> leds, int transition)
    {
        var f = new byte[2 + 8 * leds.Count]; f[0] = (byte)(leds.Count >> 8); f[1] = (byte)leds.Count;
        for (int i = 0, o = 2; i < leds.Count; i++, o += 8)
        {
            var (n, c) = leds[i];
            f[o] = (byte)(n >> 8); f[o + 1] = (byte)n; f[o + 2] = c.R; f[o + 3] = c.G; f[o + 4] = c.B;
            f[o + 6] = (byte)(transition >> 8); f[o + 7] = (byte)transition;
        }
        return f;
    }

    /// <summary>Spreads the zones over all LEDs. Split so each datagram fits in one Wi-Fi packet.</summary>
    public async Task StreamAsync(IReadOnlyList<Rgb> zones, int ledCount)
    {
        var leds = Enumerable.Range(0, ledCount).Select(i => (i, zones[i * zones.Count / ledCount])).ToList();
        foreach (var part in leds.Chunk(150)) { var f = Frame(part, 1); await _udp.SendAsync(f, f.Length, host, streamPort); }
    }

    public void Dispose() { _http.Dispose(); _udp.Dispose(); }
}
