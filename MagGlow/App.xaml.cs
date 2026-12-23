using System.Runtime.InteropServices;
using System.Windows;
namespace MagGlow;

public partial class App : Application
{
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);
    EventWaitHandle? _show, _exit;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        int s = Math.Max(Array.IndexOf(e.Args, "--shots"), Array.IndexOf(e.Args, "--record"));   // see MainWindow.Capture.cs
        bool demo = e.Args.Contains("--demo") || s >= 0, quiet = !demo && e.Args.Contains(AutoStart.Argument);
        if (!demo)
        {
            // Opening MagGlow again brings the open window forward instead of starting a second copy.
            _show = new EventWaitHandle(false, EventResetMode.AutoReset, "MagGlow.Show", out bool first);
            if (!first) { if (!quiet) { AllowSetForegroundWindow(-1); _show.Set(); } Shutdown(); return; }
            ThreadPool.RegisterWaitForSingleObject(_show, (_, _) => Dispatcher.BeginInvoke(() =>
            {
                (MainWindow as MagGlow.MainWindow)?.Reveal();
            }), null, Timeout.Infinite, false);
            // Lets install.ps1 close MagGlow, since closing the window only hides it.
            _exit = new EventWaitHandle(false, EventResetMode.AutoReset, "MagGlow.Exit");
            ThreadPool.RegisterWaitForSingleObject(_exit, (_, _) => Dispatcher.BeginInvoke(() => (MainWindow as MagGlow.MainWindow)?.Exit()), null, Timeout.Infinite, false);
        }
        SessionEnding += (_, _) => (MainWindow as MagGlow.MainWindow)?.TurnOffForShutdown();
        Appearance.Watch();
        var window = new MainWindow(demo, s >= 0 ? e.Args[s + 1] : null);
        if (quiet) window.StartHidden(); else window.Show();
    }
}
