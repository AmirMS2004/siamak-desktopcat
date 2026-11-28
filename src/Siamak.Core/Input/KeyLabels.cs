namespace Siamak.Core.Input;

/// <summary>Modifier keys currently held.</summary>
[Flags]
public enum Modifiers { None = 0, Ctrl = 1, Alt = 2, Win = 4, Shift = 8 }

/// <summary>
/// What a key bubble says (design.md §8.5): the character actually typed (Persian too), names for special
/// keys, and combos like "Ctrl + C" using the physical key. Lives only in memory, never logged.
/// </summary>
public static class KeyLabels
{
    public static string? NameOf(int vk) => vk switch
    {
        0x20 => "Space",
        0x0D => "Enter",
        0x08 => "⌫",
        0x09 => "Tab",
        0x1B => "Esc",
        0x10 or 0xA0 or 0xA1 => "Shift",
        0x11 or 0xA2 or 0xA3 => "Ctrl",
        0x12 or 0xA4 or 0xA5 => "Alt",
        0x5B or 0x5C => "Win",
        0x14 => "Caps",
        0x25 => "←",
        0x26 => "↑",
        0x27 => "→",
        0x28 => "↓",
        0x2E => "Del",
        0x24 => "Home",
        0x23 => "End",
        0x21 => "PgUp",
        0x22 => "PgDn",
        0x2D => "Ins",
        >= 0x70 and <= 0x87 => "F" + (vk - 0x6F),
        _ => null,
    };

    public static bool IsModifier(int vk) => vk is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C or (>= 0xA0 and <= 0xA5);

    public static Modifiers ModifierOf(int vk) => vk switch
    {
        0x10 or 0xA0 or 0xA1 => Modifiers.Shift,
        0x11 or 0xA2 or 0xA3 => Modifiers.Ctrl,
        0x12 or 0xA4 or 0xA5 => Modifiers.Alt,
        0x5B or 0x5C => Modifiers.Win,
        _ => Modifiers.None,
    };

    /// <param name="vk">Virtual-key code.</param>
    /// <param name="keyId">Physical key on the mini keyboard (from the scan code), if any.</param>
    /// <param name="typed">The character the current layout produces, if any.</param>
    /// <param name="held">Modifiers held at the moment of the press (excluding this key).</param>
    public static string? Label(int vk, string? keyId, string? typed, Modifiers held)
    {
        if (IsModifier(vk)) return NameOf(vk);

        var combo = held & (Modifiers.Ctrl | Modifiers.Alt | Modifiers.Win);
        if (combo != Modifiers.None)
        {
            var physical = NameOf(vk) ?? (keyId is { Length: 1 } ? keyId : null) ?? typed?.ToUpperInvariant();
            if (physical is null) return null;
            var parts = new List<string>();
            if (combo.HasFlag(Modifiers.Ctrl)) parts.Add("Ctrl");
            if (combo.HasFlag(Modifiers.Alt)) parts.Add("Alt");
            if (combo.HasFlag(Modifiers.Win)) parts.Add("Win");
            parts.Add(physical);
            return string.Join(" + ", parts);
        }

        if (NameOf(vk) is { } name) return name;
        if (!string.IsNullOrEmpty(typed) && !char.IsControl(typed[0])) return typed;
        return keyId is { Length: 1 } ? keyId : null;
    }
}
