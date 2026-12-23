using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MagGlow;

/// <summary>The last effect played from Create, so it can be changed again later.</summary>
public record EffectDraft(string Name, List<string> Colours, string Motion, double Speed, bool Right);

/// <summary>Remembers the strip. The access token is encrypted for this Windows user.</summary>
public class Settings
{
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".magglow");
    static readonly string FilePath = Path.Combine(Dir, "settings.json");
    public string Id { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public string SecretToken { get; set; } = "";
    public bool OffAtShutdown { get; set; } = true;
    public bool OnAtStart { get; set; }
    public string Appearance { get; set; } = MagGlow.Appearance.Automatic;
    public bool TrayHintShown { get; set; }
    /// <summary>The painting's colours, and whether the strip is showing it. The strip can't remember a painting itself.</summary>
    public List<string>? Painting { get; set; }
    public bool PaintingOn { get; set; }
    public EffectDraft? Effect { get; set; }

    public string? GetToken()
    {
        try { return SecretToken == "" ? null : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(SecretToken), null, DataProtectionScope.CurrentUser)); }
        catch (Exception e) when (e is CryptographicException or FormatException) { return null; }
    }
    public void SetToken(string? t) => SecretToken = t is null ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(t), null, DataProtectionScope.CurrentUser));
    public static Settings Load() { try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); } }
    /// <summary>Writes a new file first, so that a PC switching off halfway can't damage the old one.</summary>
    public void Save() { Directory.CreateDirectory(Dir); File.WriteAllText(FilePath + ".new", JsonSerializer.Serialize(this)); File.Move(FilePath + ".new", FilePath, true); }
}
