using System.Windows;
using System.Windows.Media;

namespace Siamak.App.Rendering;

/// <summary>Fixed shapes of Siamak, copied from design.md §2.1 (scene units, cat centred on x = 240).</summary>
internal static class BrandGeometry
{
    public const string HeadPath = "M 240 86 C 270 86 296 96 309 118 C 318 134 322 152 320 170 Q 333 175 337 186 Q 327 186 321 190 Q 327 196 325 205 Q 313 200 304 204 C 290 216 266 222 240 222 C 214 222 190 216 176 204 Q 168 199 157 203 Q 154 195 160 190 Q 153 187 145 187 Q 148 176 160 170 C 158 152 162 134 171 118 C 184 96 210 86 240 86 Z";
    public const string BodyPath = "M 240 194 C 213 194 196 210 191 236 C 186 262 175 290 168 318 C 161 346 168 370 198 372 L 282 372 C 312 370 319 346 312 318 C 305 290 294 262 289 236 C 284 210 267 194 240 194 Z";
    public const string HaunchLPath = "M 172 322 C 164 294 182 280 204 290 C 220 300 220 342 210 372 L 186 372 C 168 366 166 344 172 322 Z";
    public const string HaunchRPath = "M 308 322 C 316 294 298 280 276 290 C 260 300 260 342 270 372 L 294 372 C 312 366 314 344 308 322 Z";
    public const string EarPath = "M -31 24 C -39 -4 -41 -33 -35 -53 Q -32 -63 -24 -58 C -8 -44 8 -26 25 -6 Z";
    public const string EarInPath = "M -24 15 C -30 -7 -32 -29 -29 -44 C -17 -34 -4 -20 11 -4 Z";
    public const string EyePath = "M 20 3 C 12 -12 -10 -16 -21 -4 C -14 10 8 14 20 3 Z";
    public const string NosePath = "M -8 -4 C -8 -8 8 -8 8 -4 C 8 0 3 3 0 6.5 C -3 3 -8 0 -8 -4 Z";
    public const string CollarPath = "M 186 206 Q 240 232 294 206 L 296 219 Q 240 246 184 219 Z";

    public static readonly Point EarPivotL = new(198, 104);
    public static readonly Point EarPivotR = new(282, 104);
    public static readonly Point EyeL = new(211, 150);
    public static readonly Point EyeR = new(269, 150);

    public static readonly Geometry Head = Parse(HeadPath);
    public static readonly Geometry Body = Parse(BodyPath);
    public static readonly Geometry HaunchL = Parse(HaunchLPath);
    public static readonly Geometry HaunchR = Parse(HaunchRPath);
    public static readonly Geometry Eye = Parse(EyePath);
    public static readonly Geometry Nose = Parse(NosePath);
    public static readonly Geometry Collar = Parse(CollarPath);

    /// <summary>Left ear (viewer's left) in scene space.</summary>
    public static Geometry EarL(string path = EarPath) => Placed(path, EarPivotL, mirror: false);

    /// <summary>Right ear: the same ear mirrored around its pivot.</summary>
    public static Geometry EarR(string path = EarPath) => Placed(path, EarPivotR, mirror: true);

    public static Geometry Parse(string path)
    {
        var g = Geometry.Parse(path);
        g.Freeze();
        return g;
    }

    private static Geometry Placed(string path, Point pivot, bool mirror)
    {
        var t = new TransformGroup();
        if (mirror) t.Children.Add(new ScaleTransform(-1, 1));
        t.Children.Add(new TranslateTransform(pivot.X, pivot.Y));
        var g = new GeometryGroup { Children = { Geometry.Parse(path) }, Transform = t };
        g.Freeze();
        return g;
    }
}
