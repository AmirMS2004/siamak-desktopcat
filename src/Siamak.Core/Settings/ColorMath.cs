using System.Globalization;

namespace Siamak.Core.Settings;

/// <summary>Small helpers for "#RRGGBB" colours.</summary>
public static class ColorMath
{
    public static bool IsHex(string? s) =>
        s is { Length: 7 } && s[0] == '#' && int.TryParse(s.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _);

    public static (int R, int G, int B) Rgb(string hex)
    {
        var v = int.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return ((v >> 16) & 0xFF, (v >> 8) & 0xFF, v & 0xFF);
    }

    public static string Hex(int r, int g, int b) =>
        $"#{Math.Clamp(r, 0, 255):X2}{Math.Clamp(g, 0, 255):X2}{Math.Clamp(b, 0, 255):X2}";

    /// <summary>Mixes towards white by <paramref name="amount"/> (0..1).</summary>
    public static string Lighten(string hex, double amount)
    {
        var (r, g, b) = Rgb(hex);
        return Hex((int)Math.Round(r + (255 - r) * amount), (int)Math.Round(g + (255 - g) * amount), (int)Math.Round(b + (255 - b) * amount));
    }

    /// <summary>Mixes towards black by <paramref name="amount"/> (0..1).</summary>
    public static string Darken(string hex, double amount)
    {
        var (r, g, b) = Rgb(hex);
        return Hex((int)Math.Round(r * (1 - amount)), (int)Math.Round(g * (1 - amount)), (int)Math.Round(b * (1 - amount)));
    }

    /// <summary>Relative luminance, 0 (black) .. 1 (white).</summary>
    public static double Luminance(string hex)
    {
        var (r, g, b) = Rgb(hex);
        static double Lin(int c) { var s = c / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        return 0.2126 * Lin(r) + 0.7152 * Lin(g) + 0.0722 * Lin(b);
    }
}
