using Siamak.Core.Settings;

namespace Siamak.Core.Scene;

/// <summary>Fur markings (design.md §3, brand.md §5.3).</summary>
public enum CoatPattern
{
    Solid,    // یک‌رنگ
    Bicolor,  // دورنگ: white chest, lower face and paws
    Tuxedo,   // کت‌وشلواری: white bib, muzzle and paws
    Stripes,  // راه‌راه
    Calico,   // خال‌خالی: two patch colours
    Points,   // نوک تیره: darker ears, face, paws and tail
}

/// <summary>A fur colour set. Colours are hex strings so Core stays UI-free.</summary>
public sealed record Coat(
    string Name,
    string Base,
    string Light,
    string Shade,
    bool Dark,
    CoatPattern Pattern = CoatPattern.Solid,
    string? Mark = null,
    string? Mark2 = null,
    string? Paw = null,
    string? Whisker = null,
    string? Nose = null,
    bool Custom = false)
{
    /// <summary>The default and official coat: «سیامک».</summary>
    public static Coat Siamak { get; } = new("سیامک", "#1E1C25", "#3E394B", "#0D0C11", Dark: true);

    /// <summary>The ready-made coats (design.md §3).</summary>
    public static IReadOnlyList<Coat> Presets { get; } =
    [
        Siamak,
        new("ذغالی", "#3B3842", "#5C5867", "#24222A", true),
        new("دودی", "#8A8595", "#B0ABBA", "#686373", true, Whisker: "#F2EFF5", Nose: "#5A5466"),
        new("برفی", "#F1EDE4", "#FFFFFF", "#D2CABB", false),
        new("نارنجی", "#E08A3C", "#F4AC66", "#B4641D", false, CoatPattern.Stripes, "#B05E18"),
        new("کرم", "#EBD3A8", "#F8E8CB", "#CBAE7E", false),
        new("شیرقهوه", "#B08463", "#CBA587", "#856045", false, CoatPattern.Stripes, "#76563C"),
        new("سه‌رنگ", "#F1EDE4", "#FFFFFF", "#D2CABB", false, CoatPattern.Calico, "#E08A3C", "#2A2730"),
        new("لاک‌پشتی", "#2B2420", "#4C3F35", "#16120F", true, CoatPattern.Calico, "#B5652B", "#6A4428"),
        new("کت‌وشلواری", "#1E1C25", "#3E394B", "#0D0C11", true, CoatPattern.Tuxedo, "#F3F0E9", Paw: "#F3F0E9"),
        new("سیامی", "#EDE2CF", "#FBF4E8", "#CDBFA6", false, CoatPattern.Points, "#5A4134", Paw: "#5A4134"),
        new("خاکستری‌سفید", "#5E5A66", "#7D7987", "#3F3C46", true, CoatPattern.Bicolor, "#F3F0E9", Paw: "#F3F0E9"),
    ];

    /// <summary>Builds a full coat from a user's choice: pattern, base colour and marking colour.</summary>
    public static Coat FromCustom(CustomCoat c)
    {
        var dark = ColorMath.Luminance(c.Base) < 0.35;
        var paw = c.Pattern is CoatPattern.Tuxedo or CoatPattern.Bicolor or CoatPattern.Points ? c.Mark : null;
        var mark2 = c.Pattern == CoatPattern.Calico ? ColorMath.Darken(c.Mark, 0.55) : null;
        return new Coat(c.Name, c.Base, ColorMath.Lighten(c.Base, 0.18), ColorMath.Darken(c.Base, 0.45), dark,
            c.Pattern, c.Mark, mark2, paw, Custom: true);
    }

    /// <summary>The preset or custom coat with this name, or the default.</summary>
    public static Coat Find(string? name, IEnumerable<CustomCoat> custom) =>
        Presets.FirstOrDefault(p => p.Name == name)
        ?? custom.Where(c => c.Name == name).Select(FromCustom).FirstOrDefault()
        ?? Siamak;
}
