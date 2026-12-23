using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MagGlow;

/// <summary>Opens MagGlow quietly next to the clock when this user signs in to Windows.</summary>
public static class AutoStart
{
    public const string Argument = "--startup";
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    static string Command => $"\"{Environment.ProcessPath}\" {Argument}";

    public static bool Enabled
    {
        get
        {
            using var run = Registry.CurrentUser.OpenSubKey(Run); using var approved = Registry.CurrentUser.OpenSubKey(Approved);
            // An odd first byte means it was switched off in Task Manager or Windows Settings.
            bool blocked = approved?.GetValue("MagGlow") is byte[] { Length: > 0 } b && b[0] % 2 == 1;
            return !blocked && string.Equals(run?.GetValue("MagGlow") as string, Command, StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using var run = Registry.CurrentUser.CreateSubKey(Run); using var approved = Registry.CurrentUser.OpenSubKey(Approved, true);
            if (value) run.SetValue("MagGlow", Command); else run.DeleteValue("MagGlow", false);
            approved?.DeleteValue("MagGlow", false);
        }
    }

    [DllImport("user32.dll")] static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
    /// <summary>True on the lock screen, for example after Windows restarted by itself at night to install updates.</summary>
    public static bool Locked { get { const uint SwitchDesktop = 0x100; var d = OpenInputDesktop(0, false, SwitchDesktop); if (d == IntPtr.Zero) return true; CloseDesktop(d); return false; } }
}
