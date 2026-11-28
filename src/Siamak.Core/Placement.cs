namespace Siamak.Core;

/// <summary>A rectangle in device-independent units (WPF coordinates).</summary>
public readonly record struct Area(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;
    public double Bottom => Y + Height;
}

/// <summary>Where the cat window goes on screen.</summary>
public static class Placement
{
    /// <summary>
    /// Bottom-right corner of the work area, sitting right on top of the taskbar,
    /// <paramref name="margin"/> units in from the right edge.
    /// </summary>
    public static (double X, double Y) BottomRight(Area workArea, double width, double height, double margin = 16) =>
        (workArea.Right - width - margin, workArea.Bottom - height);

    /// <summary>Moves a window back inside <paramref name="area"/> if any part of it sticks out.</summary>
    public static (double X, double Y) ClampInto(Area area, double x, double y, double width, double height)
    {
        var cx = Math.Min(Math.Max(x, area.X), Math.Max(area.X, area.Right - width));
        var cy = Math.Min(Math.Max(y, area.Y), Math.Max(area.Y, area.Bottom - height));
        return (cx, cy);
    }
}
