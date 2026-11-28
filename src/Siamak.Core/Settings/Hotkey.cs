namespace Siamak.Core.Settings;

[Flags]
public enum HotkeyModifiers { None = 0, Alt = 1, Ctrl = 2, Shift = 4, Win = 8 }

/// <summary>A global shortcut such as "Ctrl+Alt+L" (modifier flags match RegisterHotKey's MOD_* values).</summary>
public readonly record struct Hotkey(HotkeyModifiers Modifiers, int VirtualKey)
{
    public bool IsValid => Modifiers != HotkeyModifiers.None && Modifiers != HotkeyModifiers.Shift && VirtualKey != 0;

    public static Hotkey? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var mods = HotkeyModifiers.None;
        var vk = 0;
        foreach (var raw in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (raw.ToUpperInvariant())
            {
                case "CTRL" or "CONTROL": mods |= HotkeyModifiers.Ctrl; break;
                case "ALT": mods |= HotkeyModifiers.Alt; break;
                case "SHIFT": mods |= HotkeyModifiers.Shift; break;
                case "WIN": mods |= HotkeyModifiers.Win; break;
                default:
                    if (vk != 0) return null;
                    vk = KeyCode(raw.ToUpperInvariant());
                    if (vk == 0) return null;
                    break;
            }
        }
        var hk = new Hotkey(mods, vk);
        return hk.IsValid ? hk : null;
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Ctrl)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        parts.Add(KeyName(VirtualKey));
        return string.Join("+", parts);
    }

    public static int KeyCode(string name) => name switch
    {
        { Length: 1 } when char.IsAsciiLetterUpper(name[0]) || char.IsAsciiDigit(name[0]) => name[0],
        ['F', .. var n] when int.TryParse(n, out var f) && f is >= 1 and <= 12 => 0x6F + f,
        _ => 0,
    };

    public static string KeyName(int vk) => vk switch
    {
        >= 'A' and <= 'Z' or >= '0' and <= '9' => ((char)vk).ToString(),
        >= 0x70 and <= 0x7B => "F" + (vk - 0x6F),
        _ => "?",
    };
}
