namespace Siamak.Core.Scene;

public enum KeyKind { Letter, Space, Modifier, Enter, Escape }

/// <summary>One key of the mini keyboard, already placed in scene units.</summary>
public sealed record KeyCap(string Id, string Label, KeyKind Kind, double Cx, double Cy, double Width, double Height, double Scale);

/// <summary>
/// The 75% mechanical keyboard (design.md §8). It faces the cat: the space bar is on the cat's side (top),
/// the number row is nearest the viewer, and left/right are mirrored because the cat's left is our right.
/// </summary>
public static class KeyboardLayout
{
    // v1.1: closer to a rectangle (gentler perspective) and a little smaller, so far keys are within reach
    public const double CenterX = 256, Top = 320, Bottom = 388, Width = 232, TopScale = 0.93, RowPitch = 13.6;
    public const double Unit = Width / 15;

    // Rows from the cat's side to the viewer's side; each key: id, width in units, kind, label.
    private static readonly (string Id, double W, KeyKind Kind, string? Label)[][] Rows =
    [
        [("CTRL", 1.25, KeyKind.Modifier, ""), ("WIN", 1.25, KeyKind.Modifier, ""), ("ALT", 1.25, KeyKind.Modifier, ""),
         ("SPACE", 7.5, KeyKind.Space, ""), ("ALTR", 1.25, KeyKind.Modifier, ""), ("FN", 1.25, KeyKind.Modifier, ""), ("CTRLR", 1.25, KeyKind.Modifier, "")],
        [("SHIFT", 2.25, KeyKind.Modifier, "⇧"), .. Letters("ZXCVBNM,./"), ("SHIFTR", 2.75, KeyKind.Modifier, "⇧")],
        [("CAPS", 1.75, KeyKind.Modifier, "⇪"), .. Letters("ASDFGHJKL;'"), ("↵", 2.25, KeyKind.Enter, "↵")],
        [("TAB", 1.5, KeyKind.Modifier, "⇥"), .. Letters("QWERTYUIOP[]"), ("\\", 1.5, KeyKind.Modifier, "\\")],
        [("ESC", 1, KeyKind.Escape, "esc"), .. Letters("1234567890-="), ("⌫", 2, KeyKind.Modifier, "⌫")],
    ];

    public static IReadOnlyList<KeyCap> Keys { get; } = Build();

    public static double ScaleAt(double y) => TopScale + (1 - TopScale) * (y - Top) / (Bottom - Top);

    public static KeyCap? Find(string id) => Keys.FirstOrDefault(k => k.Id == id);

    private static IEnumerable<(string, double, KeyKind, string?)> Letters(string s) =>
        s.Select(c => (c.ToString(), 1.0, KeyKind.Letter, (string?)c.ToString()));

    private static List<KeyCap> Build()
    {
        var keys = new List<KeyCap>();
        for (var r = 0; r < Rows.Length; r++)
        {
            var yc = Top + 7 + r * RowPitch;
            var s = ScaleAt(yc);
            var h = 12 * s;
            var c = -Width / 2;
            foreach (var (id, w, kind, label) in Rows[r])
            {
                var kw = w * Unit * s - 2.2 * s;
                var cxCat = c + w * Unit / 2;
                c += w * Unit;
                keys.Add(new KeyCap(id, label ?? id, kind, CenterX - cxCat * s, yc, kw, h, s));
            }
        }
        return keys;
    }
}
