using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace MagGlow;

/// <summary>The icon next to the clock, where MagGlow stays when its window is closed.</summary>
public sealed class Tray : IDisposable
{
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    readonly Forms.NotifyIcon _icon;
    readonly System.Drawing.Icon _image;

    public Tray(Action open, Action settings, Action exit)
    {
        using var file = Application.GetResourceStream(new Uri("pack://application:,,,/MagGlow.ico")).Stream;
        _image = new System.Drawing.Icon(file, Forms.SystemInformation.SmallIconSize);
        _icon = new() { Icon = _image, Text = "MagGlow", Visible = true };
        _icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) open(); else if (e.Button == Forms.MouseButtons.Right) ShowMenu(open, settings, exit); };
        _icon.BalloonTipClicked += (_, _) => open();
    }

    static void ShowMenu(Action open, Action settings, Action exit)
    {
        var menu = new ContextMenu { Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
        void Add(string text, Action run) { var i = new MenuItem { Header = text }; i.Click += (_, _) => run(); menu.Items.Add(i); }
        Add("Open MagGlow", open); Add("Settings…", settings); menu.Items.Add(new Separator()); Add("Exit", exit);
        // Without this, clicking somewhere else would not close the menu.
        menu.Opened += (_, _) => { if (PresentationSource.FromVisual(menu) is HwndSource h) SetForegroundWindow(h.Handle); };
        menu.IsOpen = true;
    }

    public void Hint() => _icon.ShowBalloonTip(6000, "MagGlow is still running", "You'll find it here, next to the clock. Right-click the icon to exit.", Forms.ToolTipIcon.None);
    public void Dispose() { _icon.Visible = false; _icon.Dispose(); _image.Dispose(); }
}
