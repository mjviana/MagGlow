using System.Runtime.InteropServices;
using System.Windows;
namespace MagGlow;
public partial class App : Application
{
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);
    EventWaitHandle? _show;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        int s = Math.Max(Array.IndexOf(e.Args, "--shots"), Array.IndexOf(e.Args, "--record"));   // see MainWindow.Capture.cs
        bool demo = e.Args.Contains("--demo") || s >= 0;
        if (!demo)
        {
            // Opening MagGlow again brings the open window forward instead of starting a second copy.
            _show = new EventWaitHandle(false, EventResetMode.AutoReset, "MagGlow.Show", out bool first);
            if (!first) { AllowSetForegroundWindow(-1); _show.Set(); Shutdown(); return; }
            ThreadPool.RegisterWaitForSingleObject(_show, (_, _) => Dispatcher.BeginInvoke(() =>
            {
                if (MainWindow is not { } w) return;
                if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
                w.Activate();
            }), null, Timeout.Infinite, false);
        }
        SessionEnding += (_, _) => (MainWindow as MagGlow.MainWindow)?.TurnOffForShutdown();
        new MainWindow(demo, s >= 0 ? e.Args[s + 1] : null).Show();
    }
}
