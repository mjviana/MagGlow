using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MagGlow;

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
    public bool TrayHintShown { get; set; }

    public string? GetToken()
    {
        try { return SecretToken == "" ? null : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(SecretToken), null, DataProtectionScope.CurrentUser)); }
        catch (Exception e) when (e is CryptographicException or FormatException) { return null; }
    }
    public void SetToken(string? t) => SecretToken = t is null ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(t), null, DataProtectionScope.CurrentUser));
    public static Settings Load() { try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); } }
    public void Save() { Directory.CreateDirectory(Dir); File.WriteAllText(FilePath, JsonSerializer.Serialize(this)); }
}
