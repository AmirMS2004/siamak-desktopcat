namespace Siamak.App;

/// <summary>Switches shared by the cat window, its menu, the tray icon and the global shortcuts.</summary>
internal sealed class AppState
{
    private bool _locked, _privacyMode;
    private double _opacity = 1;

    /// <summary>Raised on the UI thread whenever a switch changes.</summary>
    public event Action? Changed;

    /// <summary>Locked (Ctrl+Alt+L): every click passes through the cat to the app underneath.</summary>
    public bool Locked
    {
        get => _locked;
        set { if (_locked == value) return; _locked = value; Changed?.Invoke(); }
    }

    /// <summary>Privacy mode (Ctrl+Alt+P): only "left hand / right hand", no key names, no lit keys.</summary>
    public bool PrivacyMode
    {
        get => _privacyMode;
        set { if (_privacyMode == value) return; _privacyMode = value; Changed?.Invoke(); }
    }

    /// <summary>Green screen for streaming: the window gets a solid #00B140 background.</summary>
    public bool GreenScreen
    {
        get => _greenScreen;
        set { if (_greenScreen == value) return; _greenScreen = value; Changed?.Invoke(); }
    }

    private bool _greenScreen;

    /// <summary>Whole-cat opacity, 0.3..1.</summary>
    public double Opacity
    {
        get => _opacity;
        set
        {
            value = Math.Clamp(value, 0.3, 1);
            if (Math.Abs(_opacity - value) < 0.001) return;
            _opacity = value;
            Changed?.Invoke();
        }
    }

    public static readonly double[] OpacitySteps = [1, 0.8, 0.6, 0.4];
}
