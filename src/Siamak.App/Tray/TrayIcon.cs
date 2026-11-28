using Forms = System.Windows.Forms;

namespace Siamak.App.Tray;

/// <summary>
/// The icon next to the clock: left-click shows/hides the cat, right-click opens the menu.
/// The icon itself shows the state: a padlock when locked, closed eyes in privacy mode.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly AppState _state;
    private readonly Forms.ToolStripMenuItem _lock, _privacy, _opacity;
    private bool _disposed;

    public TrayIcon(CatWindow cat, AppState state, Action exit)
    {
        _state = state;

        var toggle = new Forms.ToolStripMenuItem();
        toggle.Click += (_, _) => cat.ToggleVisibility();

        _lock = new Forms.ToolStripMenuItem("قفل: کلیک‌ها از رویش رد شوند") { ShortcutKeyDisplayString = "Ctrl+Alt+L" };
        _lock.Click += (_, _) => state.Locked = !state.Locked;

        _privacy = new Forms.ToolStripMenuItem("حالت حریم خصوصی") { ShortcutKeyDisplayString = "Ctrl+Alt+P" };
        _privacy.Click += (_, _) => state.PrivacyMode = !state.PrivacyMode;

        _opacity = new Forms.ToolStripMenuItem("شفافیت");
        foreach (var step in AppState.OpacitySteps)
        {
            var item = new Forms.ToolStripMenuItem($"{step * 100:0}٪") { Tag = step };
            item.Click += (_, _) => state.Opacity = step;
            _opacity.DropDownItems.Add(item);
        }

        var settings = new Forms.ToolStripMenuItem("تنظیمات…") { Enabled = false, ToolTipText = "به‌زودی" };
        var exitItem = new Forms.ToolStripMenuItem("خروج");
        exitItem.Click += (_, _) => exit();

        var menu = new Forms.ContextMenuStrip { RightToLeft = Forms.RightToLeft.Yes };
        menu.Items.AddRange(new Forms.ToolStripItem[]
        {
            toggle, _lock, _privacy, _opacity, settings, new Forms.ToolStripSeparator(), exitItem,
        });
        menu.Opening += (_, _) =>
        {
            toggle.Text = cat.IsVisible ? "پنهان کردن سیامک" : "نمایش سیامک";
            _lock.Checked = state.Locked;
            _privacy.Checked = state.PrivacyMode;
            foreach (Forms.ToolStripMenuItem item in _opacity.DropDownItems)
                item.Checked = Math.Abs((double)item.Tag! - state.Opacity) < 0.001;
        };

        _icon = new Forms.NotifyIcon { ContextMenuStrip = menu, Visible = true };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) cat.ToggleVisibility();
        };

        UpdateIcon();
        state.Changed += UpdateIcon;
    }

    private void UpdateIcon()
    {
        if (_disposed) return;
        var old = _icon.Icon;
        _icon.Icon = IconFactory.CreateTrayIcon(_state.Locked, _state.PrivacyMode);
        old?.Dispose();

        var text = "سیامک";
        if (_state.Locked) text += " — قفل";
        if (_state.PrivacyMode) text += " — حریم خصوصی";
        _icon.Text = text;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _state.Changed -= UpdateIcon;
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Icon?.Dispose();
        _icon.Dispose();
    }
}
