using Siamak.Core.Scene;

namespace Siamak.Core.Settings;

/// <summary>A coat the user designed and named.</summary>
public sealed class CustomCoat
{
    public string Name { get; set; } = "";
    public CoatPattern Pattern { get; set; } = CoatPattern.Solid;
    public string Base { get; set; } = "#1E1C25";
    public string Mark { get; set; } = "#F3F0E9";
}

/// <summary>Everything the user can change (stored as %AppData%\Siamak\settings.json).</summary>
public sealed class AppSettings
{
    public const double MinSize = 0.6, MaxSize = 1.6, MinOpacity = 0.3;

    public int Version { get; set; } = 1;

    // window
    public double? Left { get; set; }
    public double? Top { get; set; }
    public double Size { get; set; } = 1;
    public double Opacity { get; set; } = 1;
    public bool Locked { get; set; }
    public bool PrivacyMode { get; set; }

    /// <summary>Solid green background for chroma-keying the cat in OBS (T7.1.1).</summary>
    public bool GreenScreen { get; set; }

    // looks
    public string Coat { get; set; } = Scene.Coat.Siamak.Name;
    public List<CustomCoat> CustomCoats { get; set; } = [];
    public string KeyboardCase { get; set; } = "#2E2A38";
    public string KeyCaps { get; set; } = "#F4EDDF";
    public string KeyHighlight { get; set; } = "#F5B82E";
    public string MouseBody { get; set; } = "#2E2A38";
    public bool ShowKeyLetters { get; set; } = true;

    // behaviour
    public bool FollowMouse { get; set; } = true;
    public bool Sleep { get; set; } = true;
    public bool Play { get; set; } = true;          // petting, boop, meow
    public bool KeyBubbles { get; set; } = true;
    public bool StartWithWindows { get; set; }
    public double DaydreamAfter { get; set; } = 20;
    public double SleepAfter { get; set; } = 60;

    // shortcuts
    public string LockShortcut { get; set; } = "Ctrl+Alt+L";
    public string PrivacyShortcut { get; set; } = "Ctrl+Alt+P";

    /// <summary>Repairs anything out of range or malformed, so a hand-edited or damaged file can't break the app.</summary>
    public AppSettings Normalize()
    {
        var d = new AppSettings();
        Size = Finite(Size, d.Size, MinSize, MaxSize);
        Opacity = Finite(Opacity, d.Opacity, MinOpacity, 1);
        if (Left is { } l && !double.IsFinite(l)) Left = null;
        if (Top is { } t && !double.IsFinite(t)) Top = null;

        CustomCoats = (CustomCoats ?? [])
            .Where(c => c is not null && !string.IsNullOrWhiteSpace(c.Name) && ColorMath.IsHex(c.Base) && ColorMath.IsHex(c.Mark)
                        && Enum.IsDefined(c.Pattern))
            .GroupBy(c => c.Name.Trim()).Select(g => { var c = g.Last(); c.Name = c.Name.Trim(); return c; })
            .Take(50).ToList();
        if (string.IsNullOrWhiteSpace(Coat) ||
            (Scene.Coat.Presets.All(p => p.Name != Coat) && CustomCoats.All(c => c.Name != Coat)))
            Coat = d.Coat;

        KeyboardCase = Hex(KeyboardCase, d.KeyboardCase);
        KeyCaps = Hex(KeyCaps, d.KeyCaps);
        KeyHighlight = Hex(KeyHighlight, d.KeyHighlight);
        MouseBody = Hex(MouseBody, d.MouseBody);

        DaydreamAfter = Finite(DaydreamAfter, d.DaydreamAfter, 5, 600);
        SleepAfter = Finite(SleepAfter, d.SleepAfter, DaydreamAfter + 5, 3600);

        if (Hotkey.Parse(LockShortcut) is not { } lk) LockShortcut = d.LockShortcut;
        else LockShortcut = lk.ToString();
        if (Hotkey.Parse(PrivacyShortcut) is not { } pk || pk.ToString() == LockShortcut) PrivacyShortcut = d.PrivacyShortcut;
        else PrivacyShortcut = pk.ToString();
        return this;
    }

    public AppSettings Clone() => SettingsStore.Deserialize(SettingsStore.Serialize(this)) ?? new AppSettings();

    private static double Finite(double v, double fallback, double min, double max) =>
        double.IsFinite(v) ? Math.Clamp(v, min, max) : fallback;

    private static string Hex(string? v, string fallback) => ColorMath.IsHex(v) ? v!.ToUpperInvariant() : fallback;
}
