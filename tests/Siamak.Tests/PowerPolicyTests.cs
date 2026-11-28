using Siamak.Core.Behavior;

namespace Siamak.Tests;

public class PowerPolicyTests
{
    [Theory]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, false, true, false)]
    [InlineData(false, false, false, true)]
    public void Pauses_when_nobody_can_see_the_cat_or_it_must_not_distract(bool locked, bool displayOff, bool fullscreen, bool presenting) =>
        Assert.True(PowerPolicy.ShouldPause(new SystemConditions(locked, displayOff, fullscreen, presenting)));

    [Fact]
    public void Keeps_running_normally_and_on_battery() =>
        Assert.False(PowerPolicy.ShouldPause(new SystemConditions(OnBattery: true, BatterySaver: true)));

    [Fact]
    public void Draws_less_when_calm_resting_or_on_battery()
    {
        var plugged = new SystemConditions();
        var battery = new SystemConditions(OnBattery: true);
        var saver = new SystemConditions(BatterySaver: true);

        Assert.Equal(30, PowerPolicy.FrameRate(plugged, busy: true, resting: false));
        Assert.Equal(15, PowerPolicy.FrameRate(plugged, busy: false, resting: false));
        Assert.Equal(12, PowerPolicy.FrameRate(plugged, busy: false, resting: true));
        Assert.True(PowerPolicy.FrameRate(battery, true, false) < 30);
        Assert.True(PowerPolicy.FrameRate(saver, false, false) < 15);
        Assert.True(PowerPolicy.FrameRate(battery, false, true) < 12);
    }
}
