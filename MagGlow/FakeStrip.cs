using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;

namespace MagGlow;

/// <summary>A simulated strip on this PC, for the tests and for --demo.</summary>
public sealed class FakeStrip : IDisposable
{
    public const string Token = "demo-token";
    public int Port, StreamPort; public bool PairingOpen;
    public JsonObject State = JsonNode.Parse("""{"brightness":{"value":80,"max":100,"min":0},"colorMode":"hs","ct":{"value":4000,"max":6500,"min":2127},"hue":{"value":265,"max":360,"min":0},"on":{"value":true},"sat":{"value":85,"max":100,"min":0}}""")!.AsObject();
    public string Playing = ""; public DateTime StreamStarted = DateTime.MaxValue; public int Frames; public JsonObject? LastWrite; public readonly Dictionary<int, Rgb> Leds = [];
    readonly JsonArray _scenes = [];
    readonly HttpListener _http = new(); readonly UdpClient _udp;

    public FakeStrip()
    {
        void S(string n, string p) => _scenes.Add(new JsonObject { ["animName"] = n, ["hexPalette"] = new JsonArray([.. p.Split(' ').Select(x => (JsonNode)x)]) });
        S("Northern Lights", "002EFF 00EDFF 00FF0C EDFF00 FF8300 FF0000 FF00D8"); S("Cyberpunk", "F9F002 00F0FF FF003C"); S("Sunset", "FF5E3A FF2A68 7A2BFF");
        S("Deep Ocean", "001B48 0077B6 00F5D4"); S("Forest", "0B6E4F 73E2A7 F2F230"); S("Cozy Glow", "FCDEB8 F7A259"); S("Candy", "FF61D2 FE9090 9B5DE5"); S("Ice", "FFFFFF A0E9FF 3A86FF");
        _udp = new(new IPEndPoint(IPAddress.Loopback, 0)); StreamPort = ((IPEndPoint)_udp.Client.LocalEndPoint!).Port;
        var t = new TcpListener(IPAddress.Loopback, 0); t.Start(); Port = ((IPEndPoint)t.LocalEndpoint).Port; t.Stop();
        _http.Prefixes.Add($"http://127.0.0.1:{Port}/"); _http.Start();
        _ = Serve(); _ = Listen();
    }

    async Task Listen()
    {
        try
        {
            while (true)
            {
                var b = (await _udp.ReceiveAsync()).Buffer;
                // Be as strict as a real strip may be: frames that arrive during the mode switch are lost.
                if (Playing != "*ExtControl*" || DateTime.UtcNow - StreamStarted < TimeSpan.FromMilliseconds(250)) continue;
                Frames++;
                lock (Leds) for (int i = 0, o = 2; i < (b[0] << 8 | b[1]); i++, o += 8) Leds[b[o] << 8 | b[o + 1]] = new(b[o + 2], b[o + 3], b[o + 4]);
            }
        }
        catch (Exception e) when (e is ObjectDisposedException or SocketException) { }
    }

    async Task Serve()
    {
        try
        {
            while (true)
            {
                var c = await _http.GetContextAsync(); using var rd = new StreamReader(c.Request.InputStream);
                var (code, text) = Handle(c.Request.HttpMethod, c.Request.Url!.AbsolutePath, await rd.ReadToEndAsync());
                var b = Encoding.UTF8.GetBytes(text); c.Response.StatusCode = code;
                if (b.Length > 0) await c.Response.OutputStream.WriteAsync(b);
                c.Response.Close();
            }
        }
        catch (Exception e) when (e is ObjectDisposedException or HttpListenerException) { }
    }

    (int, string) Handle(string verb, string path, string body)
    {
        if (path == "/api/v1/new") return PairingOpen ? (200, $$"""{"auth_token":"{{Token}}"}""") : (403, "");
        if (!path.StartsWith($"/api/v1/{Token}/", StringComparison.Ordinal)) return (401, "");
        path = path[$"/api/v1/{Token}/".Length..];
        var j = body.Length > 0 ? JsonNode.Parse(body)!.AsObject() : null;
        switch (verb, path)
        {
            case ("GET", ""): return (200, new JsonObject { ["name"] = "Secretlab MAGRGB Demo", ["model"] = "NL72S2", ["firmwareVersion"] = "4.0.0", ["state"] = State.DeepClone() }.ToJsonString());
            case ("GET", "length"): return (200, """{"numLEDs":300}""");
            case ("GET", "effects/select"): return (200, JsonValue.Create(Playing)!.ToJsonString());
            case ("PUT", "state"):
                foreach (var (k, v) in j!)
                {
                    if (State[k] is null) return (400, "");
                    State[k]!["value"] = v!["value"]!.DeepClone();
                    if (k is "hue" or "sat") State["colorMode"] = "hs"; if (k == "ct") State["colorMode"] = "ct";
                }
                return (204, "");
            case ("PUT", "effects") when j!["select"] is { } s:
                if (!_scenes.Any(x => x!["animName"]!.ToString() == s.ToString())) return (400, "");
                Playing = s.ToString(); State["colorMode"] = "effect"; return (204, "");
            case ("PUT", "effects"):
                LastWrite = j!["write"]!.AsObject();
                switch (LastWrite["command"]!.ToString())
                {
                    case "requestAll": return (200, new JsonObject { ["animations"] = _scenes.DeepClone() }.ToJsonString());
                    case "requestPlugins": return (200, new JsonArray([.. Motion.All.Select(m => (JsonNode)m.Uuid)]).ToJsonString());
                    case "add": _scenes.Add(LastWrite.DeepClone()); goto case "display";
                    case "display": Playing = LastWrite["animName"]?.ToString() ?? "*ExtControl*"; State["colorMode"] = "effect"; StreamStarted = DateTime.UtcNow; return (204, "");
                }
                return (400, "");
        }
        return (404, "");
    }

    public void Dispose() { _http.Close(); _udp.Dispose(); }
}
