using Forms = System.Windows.Forms;

namespace Siamak.App.Tray;

/// <summary>The icon next to the clock: left-click shows/hides the cat, right-click opens the menu.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private bool _disposed;

    public TrayIcon(CatWindow cat, Action exit)
    {
        var toggle = new Forms.ToolStripMenuItem();
        toggle.Click += (_, _) => cat.ToggleVisibility();

        var settings = new Forms.ToolStripMenuItem("تنظیمات…") { Enabled = false, ToolTipText = "به‌زودی" };

        var exitItem = new Forms.ToolStripMenuItem("خروج");
        exitItem.Click += (_, _) => exit();

        var menu = new Forms.ContextMenuStrip { RightToLeft = Forms.RightToLeft.Yes };
        menu.Items.AddRange(new Forms.ToolStripItem[] { toggle, settings, new Forms.ToolStripSeparator(), exitItem });
        menu.Opening += (_, _) => toggle.Text = cat.IsVisible ? "پنهان کردن سیامک" : "نمایش سیامک";

        _icon = new Forms.NotifyIcon
        {
            Icon = IconFactory.CreateTrayIcon(),
            Text = "سیامک",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) cat.ToggleVisibility();
        };
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Icon?.Dispose();
        _icon.Dispose();
    }
}
