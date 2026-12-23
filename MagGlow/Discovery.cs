using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace MagGlow;

public record Found(string Name, string Host, int Port, string Id);

/// <summary>Finds strips that announce _nanoleafapi._tcp over mDNS.</summary>
public static class Discovery
{
    const string Service = "_nanoleafapi._tcp.local";

    public static async Task<List<Found>> FindAsync(TimeSpan time, CancellationToken stop = default)
    {
        var found = new Dictionary<string, Found>();
        var ips = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.SupportsMulticast)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(a => a.Address).Where(a => a.AddressFamily == AddressFamily.InterNetwork);
        await Task.WhenAll(ips.Select(ip => Query(ip)));
        return [.. found.Values];

        async Task Query(IPAddress ip)
        {
            try
            {
                using var u = new UdpClient(new IPEndPoint(ip, 0));
                u.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface, ip.GetAddressBytes());
                using var end = CancellationTokenSource.CreateLinkedTokenSource(stop); end.CancelAfter(time);
                var ask = Task.Run(async () =>
                {
                    while (true) { await u.SendAsync(Question(), new IPEndPoint(IPAddress.Parse("224.0.0.251"), 5353), end.Token); await Task.Delay(1000, end.Token); }
                }, end.Token);
                while (true)
                {
                    var r = await u.ReceiveAsync(end.Token);
                    if (Parse(r.Buffer, r.RemoteEndPoint.Address.ToString()) is { } f) { lock (found) found[f.Host] = f; end.CancelAfter(700); }
                }
            }
            catch (Exception e) when (e is OperationCanceledException or SocketException) { }
        }
    }

    static byte[] Question()
    {
        var b = new List<byte>([0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0]);
        foreach (var l in Service.Split('.')) { b.Add((byte)l.Length); b.AddRange(Encoding.ASCII.GetBytes(l)); }
        b.AddRange([0, 0, 12, 0x80, 1]);   // PTR, unicast reply wanted
        return [.. b];
    }

    public static Found? Parse(byte[] d, string from)
    {
        try
        {
            int U(int o) => d[o] << 8 | d[o + 1];
            string Name(ref int o)
            {
                var parts = new List<string>(); int p = o, hops = 0; bool jumped = false;
                while (d[p] != 0)
                {
                    if (d[p] >= 0xC0) { if (++hops > 20) throw new FormatException(); int t = (d[p] & 63) << 8 | d[p + 1]; if (!jumped) o = p + 2; jumped = true; p = t; }
                    else { parts.Add(Encoding.UTF8.GetString(d, p + 1, d[p])); p += d[p] + 1; }
                }
                if (!jumped) o = p + 1;
                return string.Join('.', parts);
            }
            int pos = 12, qs = U(4), rs = U(6) + U(8) + U(10); string? name = null; string id = ""; int port = 16021;
            for (; qs > 0; qs--) { Name(ref pos); pos += 4; }
            for (; rs > 0; rs--)
            {
                var owner = Name(ref pos); int type = U(pos), len = U(pos + 8), data = pos + 10; pos = data + len;
                if (type == 12 && owner.Equals(Service, StringComparison.OrdinalIgnoreCase)) { int o = data; name = Name(ref o); }
                else if (!owner.EndsWith(Service, StringComparison.OrdinalIgnoreCase)) continue;
                else if (type == 33) port = U(data + 4);
                else if (type == 16)
                    for (int o = data; o < pos; o += d[o] + 1)
                    { var t = Encoding.UTF8.GetString(d, o + 1, d[o]); if (t.StartsWith("eui64=", StringComparison.Ordinal)) id = t[6..]; }
            }
            return name is null ? null : new(name.Replace("." + Service, "", StringComparison.OrdinalIgnoreCase), from, port, id);
        }
        catch (Exception e) when (e is IndexOutOfRangeException or FormatException or ArgumentException) { return null; }
    }
}
