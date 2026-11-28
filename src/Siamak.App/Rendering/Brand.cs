using System.Windows;
using System.Windows.Media;

namespace Siamak.App.Rendering;

/// <summary>Brand colours (brand.md §5) and the default black coat (design.md §3).</summary>
internal static class Brand
{
    public static readonly Color Night = Hex("#17151C");
    public static readonly Color Fur2 = Hex("#2E2A38");
    public static readonly Color Amber = Hex("#F5B82E");
    public static readonly Color Honey = Hex("#C98A12");
    public static readonly Color Turquoise = Hex("#1FA7A0");
    public static readonly Color TurquoiseDark = Hex("#0F6F6A");
    public static readonly Color Cream = Hex("#FAF5EC");
    public static readonly Color Smoke = Hex("#8A8595");
    public static readonly Color Blush = Hex("#D98894");

    // Default coat "سیامک"
    public static readonly Color FurBase = Hex("#1E1C25");
    public static readonly Color FurLight = Hex("#3E394B");
    public static readonly Color FurShade = Hex("#0D0C11");

    public static Color Hex(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static SolidColorBrush Solid(Color c, double opacity = 1)
    {
        var b = new SolidColorBrush(c) { Opacity = opacity };
        b.Freeze();
        return b;
    }

    public static Pen Line(Color c, double thickness, double opacity = 1)
    {
        var p = new Pen(Solid(c, opacity), thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        p.Freeze();
        return p;
    }

    /// <summary>One light for the whole cat: a single absolute gradient from top-left to bottom-right.</summary>
    public static LinearGradientBrush Fur(Color light, Color @base, Color shade)
    {
        var b = new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.Absolute,
            StartPoint = new Point(160, 70),
            EndPoint = new Point(330, 390),
            GradientStops = { new GradientStop(light, 0), new GradientStop(@base, 0.42), new GradientStop(shade, 1) },
        };
        b.Freeze();
        return b;
    }
}
