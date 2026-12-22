namespace MagGlow;

/// <summary>A ready-made mood. Played from the app, so it takes no room on the strip.</summary>
/// <param name="Step">Tenths of a second per step: higher is calmer.</param>
public record Ambience(string Name, string Mood, string Colours, string MotionName, int Step)
{
    public List<Rgb> Palette => [.. Colours.Split(' ').Select(h => Rgb.Parse(h)!.Value)];
    public Motion Motion => Motion.All.First(m => m.Name == MotionName);

    public static readonly Ambience[] MiddleEarth =
    [
        new("The Shire", "Green hills, golden evening", "2E8B1E 7BC62D FFC83D FF9A2E 4FA82A", "Flow", 60),
        new("Rivendell", "Waterfalls at dusk", "FFB35C FFD9A0 5FC9C0 2F7FA8 8E7BD6", "Flow", 80),
        new("Lothlórien", "Silver trees, golden leaves", "FFD36B FFF0C2 C9E4FF E8C15A 9FD8C8", "Fade", 60),
        new("Rohan", "Wind over the grasslands", "E0A526 F6D365 5E8C31 2F6B2B C97B1E", "Flow", 45),
        new("Minas Tirith", "The White City at dawn", "FFFFFF CFE3FF 6FA8FF FFFFFF FFD9B0", "Flow", 70),
        new("The One Ring", "Gold with fire inside", "FFB000 FF7A00 FFC94D FF3C00", "Fade", 25),
        new("Mines of Moria", "Torchlight in deep stone", "0B1E3F 14305C 0B1E3F FF7A1A 0A1530", "Flow", 70),
        new("The Balrog", "Shadow and flame", "FF2A00 1A0300 FF6A00 B30000 FFA500", "Flow", 8),
        new("Mordor", "Lava under black sky", "8A0A00 2A0000 FF3B00 5A0000 1A0000", "Flow", 40),
        new("Eye of Sauron", "It sees you", "FF4500 FFB000 D41400", "Pulse", 14),
        new("Paths of the Dead", "Ghostly green mist", "00FF8C 0B5C3E 7CFFC4 02301F", "Fade", 40),
        new("Grey Havens", "The last ship west", "FF9E6D FFC9A3 9DB8D9 4F7FB5 C79BD1", "Fade", 90),
    ];
}
