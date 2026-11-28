using Forms = System.Windows.Forms;

namespace Siamak.App.Tray;

/// <summary>
/// The icon next to the clock: left-click shows/hides the cat, right-click opens Siamak's menu
/// (the same styled menu as right-clicking the cat). The icon shows the state: a padlock when locked,
/// closed eyes in privacy mode.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly AppState _state;
    private bool _disposed;

    public TrayIcon(CatWindow cat, AppState state, Action showMenu)
    {
        _state = state;
        _icon = new Forms.NotifyIcon { Visible = true };
        _icon.MouseUp += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) cat.ToggleVisibility();
            else if (e.Button == Forms.MouseButtons.Right) showMenu();
        };

        UpdateIcon();
        state.Changed += UpdateIcon;
    }

    /// <summary>Redraws the icon, e.g. after the taskbar switched between light and dark.</summary>
    public void Refresh() => UpdateIcon();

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
        _icon.Icon?.Dispose();
        _icon.Dispose();
    }
}
