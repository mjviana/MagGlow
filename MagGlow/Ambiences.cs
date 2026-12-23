using System.IO;
using System.Text.Json;

namespace MagGlow;

/// <summary>A ready-made mood from scenes.json. Played from the app, so it takes no room on the strip.</summary>
/// <param name="Step">Tenths of a second per step: higher is calmer.</param>
public record Ambience(string Name, string? Mood, List<Rgb> Palette, Motion Motion, int Step);

/// <summary>A named group of scenes, such as "Middle-earth".</summary>
public record Theme(string Name, List<Ambience> Scenes)
{
    public static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "scenes.json");

    sealed record ThemeJson(string? Name, List<SceneJson?>? Scenes);
    sealed record SceneJson(string? Name, string? Description, List<string?>? Colours, string? Motion, double? SecondsPerStep);
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>Reads the scenes. Mistakes are described in Problems, and every scene without one still loads.</summary>
    public static (List<Theme> Themes, List<string> Problems) Load(string path)
    {
        try { return File.Exists(path) ? Parse(File.ReadAllText(path)) : ([], []); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return ([], ["scenes.json could not be opened."]); }
    }

    public static (List<Theme> Themes, List<string> Problems) Parse(string text)
    {
        List<ThemeJson?>? file;
        try { file = JsonSerializer.Deserialize<List<ThemeJson?>>(text, Json); }
        catch (JsonException e) { return ([], [$"scenes.json has a mistake near line {(e.LineNumber ?? 0) + 1}, so its scenes are not shown."]); }

        var themes = new List<Theme>(); var problems = new List<string>(); var names = new HashSet<string>();
        foreach (var t in file ?? [])
        {
            var scenes = new List<Ambience>();
            foreach (var s in t?.Scenes ?? [])
            {
                var name = s?.Name?.Trim() ?? "";
                var colours = (s?.Colours ?? []).Select(c => Rgb.Parse(c ?? "")).ToList();
                var motion = Motion.All.FirstOrDefault(m => m.Name.Equals(s?.Motion ?? "Flow", StringComparison.OrdinalIgnoreCase));
                double seconds = s?.SecondsPerStep ?? 4;
                var problem = name == "" ? "it has no name"
                    : colours.Count is 0 or > 7 ? "it needs 1 to 7 colours"
                    : colours.Contains(null) ? "a colour code is not like #FF8800"
                    : motion is null ? $"the motion \"{s!.Motion}\" does not exist"
                    : seconds is not (>= .1 and <= 60) ? "secondsPerStep must be from 0.1 to 60"
                    : !names.Add(name) ? "another scene has the same name" : null;
                if (problem is null) scenes.Add(new(name, s!.Description, [.. colours.OfType<Rgb>()], motion!, (int)Math.Round(seconds * 10)));
                else problems.Add($"{(name == "" ? "A scene" : $"\"{name}\"")} in scenes.json was skipped: {problem}.");
            }
            if (scenes.Count > 0) themes.Add(new(string.IsNullOrWhiteSpace(t!.Name) ? "My scenes" : t.Name.Trim(), scenes));
        }
        return (themes, problems);
    }
}
