using Siamak.Core;

namespace Siamak.Tests;

public class PlacementTests
{
    private static readonly Area WorkArea = new(0, 0, 1920, 1040); // 1080p screen with a 40px taskbar

    [Fact]
    public void BottomRight_sits_on_the_taskbar_with_a_right_margin()
    {
        var (x, y) = Placement.BottomRight(WorkArea, 160, 196, margin: 16);

        Assert.Equal(1920 - 160 - 16, x);
        Assert.Equal(1040 - 196, y);
    }

    [Fact]
    public void BottomRight_respects_a_work_area_that_does_not_start_at_zero()
    {
        var secondScreen = new Area(1920, 100, 1280, 900);
        var (x, y) = Placement.BottomRight(secondScreen, 100, 100, margin: 0);

        Assert.Equal(3100, x);
        Assert.Equal(900, y);
    }

    [Theory]
    [InlineData(-50, -50, 0, 0)]          // off the top-left
    [InlineData(1900, 1000, 1760, 844)]   // off the bottom-right
    [InlineData(500, 400, 500, 400)]      // already inside
    public void ClampInto_pulls_the_window_back_on_screen(double x, double y, double ex, double ey)
    {
        var (cx, cy) = Placement.ClampInto(WorkArea, x, y, 160, 196);

        Assert.Equal(ex, cx);
        Assert.Equal(ey, cy);
    }
}
