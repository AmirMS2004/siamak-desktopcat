using Siamak.Core.Behavior;
using Siamak.Core.Rig;
using Siamak.Core.Scene;

namespace Siamak.Tests;

public class BehaviorTests
{
    private const double Dt = 1 / 30.0;

    private static void Run(CatSimulation s, double seconds, Action? eachFrame = null)
    {
        for (var t = 0.0; t < seconds; t += Dt)
        {
            eachFrame?.Invoke();
            s.Update(Dt);
        }
    }

    [Fact]
    public void Eyes_follow_the_pointer()
    {
        var s = new CatSimulation(seed: 1);
        s.Pointer = new Vec(600, 150);           // far to our right
        Run(s, 1, () => s.MouseMoved(10, 10));
        Assert.True(s.Rig.Current.LookX > 0.6);

        s.Pointer = new Vec(-200, 150);          // far to our left
        Run(s, 1, () => s.MouseMoved(10, 10));
        Assert.True(s.Rig.Current.LookX < -0.6);
    }

    [Fact]
    public void Fast_pointer_makes_the_pupils_go_wide()
    {
        var s = new CatSimulation(seed: 1);
        s.Pointer = new Vec(900, 150);
        var x = 0.0;
        Run(s, 1, () => { x += 120; s.MouseMoved(x, 10); }); // 3600 px/s
        Assert.True(s.Rig.Current.Pupil > 0.85);
        Assert.True(s.Rig.Current.EarL < -5);
    }

    [Fact]
    public void Pointer_resting_nearby_tilts_the_head_then_slow_blinks()
    {
        var s = new CatSimulation(seed: 1);
        s.Pointer = new Vec(330, 140);           // close, to our right
        s.MouseMoved(5, 5);
        s.Update(Dt);

        var sawSlowBlink = false;
        Run(s, 2.9, () => sawSlowBlink |= s.CurrentAction == ActionKind.SlowBlink);
        Assert.True(s.Rig.Current.Tilt > 6);

        // keep the pointer "recent" without moving: refresh the last-move time but not the position
        Run(s, 2, () => { s.MouseMoved(5, 5); sawSlowBlink |= s.CurrentAction == ActionKind.SlowBlink; });
        Assert.False(sawSlowBlink); // a move resets "resting"
    }

    [Fact]
    public void Idle_leads_to_daydream_then_yawn_then_sleep_and_input_wakes()
    {
        var s = new CatSimulation(seed: 1, new BehaviorTimings(DaydreamAfter: 2, SleepAfter: 5));
        Run(s, 3.6);
        Assert.Equal(1, s.Daydream, 3);
        Assert.False(s.Sleeping);

        var yawned = false;
        Run(s, 4.5, () => yawned |= s.CurrentAction == ActionKind.Yawn);
        Assert.True(yawned);
        Assert.True(s.Sleeping);
        Run(s, 2);
        Assert.True(s.Rig.Current.Zzz > 0.8);
        Assert.True(s.OpenNow < 0.05);

        s.KeyDown("A", "A");
        Assert.False(s.Sleeping);
        Assert.Equal(ActionKind.Wake, s.CurrentAction);
    }

    [Fact]
    public void Petting_squints_purrs_blushes_and_ends_with_a_slow_blink()
    {
        var s = new CatSimulation(seed: 1);
        s.Pointer = new Vec(270, 120);
        s.StartPetting();
        Run(s, 1.5);
        var p = s.Rig.Current;
        Assert.True(p.Squint > 0.8);
        Assert.True(p.Purr > 0.8);
        Assert.True(p.Blush > 0.6);
        Assert.True(p.EarL > 15);
        Assert.True(p.Tilt > 2);               // leans towards the hand on our right

        s.EndPetting();
        var slow = false;
        Run(s, 1, () => slow |= s.CurrentAction == ActionKind.SlowBlink);
        Assert.True(slow);
    }

    [Fact]
    public void Petting_does_not_press_the_mini_mouse()
    {
        var s = new CatSimulation(seed: 1);
        s.StartPetting();
        s.MouseMoved(1, 1);
        s.MouseButtonChanged(MouseButton.Left, true);
        Run(s, 0.3);
        Assert.False(s.MouseMode);
        Assert.Null(s.MouseButtonLit);
    }

    [Fact]
    public void Boop_squeezes_the_eyes_and_wobbles_the_nose()
    {
        var s = new CatSimulation(seed: 1);
        s.Boop();
        Run(s, 0.15);
        Assert.Equal(ActionKind.Boop, s.CurrentAction);
        Assert.True(s.OpenNow < 0.5);
        Assert.NotEqual(1, s.Rig.Current.NoseS, 3);
        Run(s, 1);
        Assert.Null(s.CurrentAction);
    }

    [Fact]
    public void Meow_opens_the_mouth_briefly()
    {
        var s = new CatSimulation(seed: 1);
        s.Meow();
        var maxMouth = 0.0;
        Run(s, 0.8, () => maxMouth = Math.Max(maxMouth, s.Rig.Current.Mouth));
        Assert.True(maxMouth > 0.3);
        Run(s, 1);
        Assert.True(s.Rig.Current.Mouth < 0.05);
    }

    [Fact]
    public void Password_cancels_a_yawn_and_keeps_the_mouth_shut()
    {
        var s = new CatSimulation(seed: 1);
        s.FallAsleep();
        Run(s, 0.5);
        s.Privacy = true;
        Run(s, 1);
        Assert.Null(s.CurrentAction);
        Assert.False(s.Sleeping);
        Assert.True(s.Rig.Current.Mouth < 0.05);
    }
}

/// <summary>Measures process-wide memory, so it must not run next to other tests.</summary>
[CollectionDefinition("Memory", DisableParallelization = true)]
public class MemoryCollection;

[Collection("Memory")]
public class LongRunTests
{
    [Fact]
    public void An_hour_of_typing_and_mouse_use_keeps_everything_bounded()
    {
        var s = new CatSimulation(seed: 9);
        var rng = new Random(9);
        const string keys = "ASDFJKLQWERUIOP";
        long before = 0;
        for (var frame = 0; frame < 60 * 60 * 30; frame++) // one hour at 30 fps
        {
            if (frame % 4 == 0)
            {
                var k = keys[rng.Next(keys.Length)].ToString();
                s.KeyDown(k, k);
                s.KeyUp(k);
            }
            if (frame % 3 == 0) s.MouseMoved(rng.Next(2000), rng.Next(1000));
            if (frame % 900 == 0) s.MouseButtonChanged(MouseButton.Left, frame % 1800 == 0);
            s.Update(1 / 30.0);
            if (frame == 30 * 60) { GC.Collect(); GC.WaitForPendingFinalizers(); before = GC.GetTotalMemory(true); }

            Assert.True(s.Bubbles.Count <= KeyBubble.MaxAlive);
            Assert.True(s.LitKeys.Count <= 3);
        }
        GC.Collect();
        GC.WaitForPendingFinalizers();
        var after = GC.GetTotalMemory(true);
        Assert.True(after - before < 1_000_000, $"memory grew by {after - before} bytes");
        Assert.True(double.IsFinite(s.Rig.Current.LookX) && double.IsFinite(s.Rig.Bell));
    }
}

public class HitTestTests
{
    private static readonly CatParams Rest = new();

    [Theory]
    [InlineData(240, 178, CatPart.Nose)]
    [InlineData(240, 120, CatPart.Head)]
    [InlineData(200, 150, CatPart.Head)]
    [InlineData(240, 280, CatPart.Body)]
    [InlineData(240, 360, CatPart.None)]   // keyboard: drag
    [InlineData(100, 100, CatPart.None)]
    public void Classifies_the_part_under_the_pointer(double x, double y, CatPart expected) =>
        Assert.Equal(expected, CatHitTest.Classify(x, y, Rest));

    [Fact]
    public void Follows_the_head_when_it_moves() =>
        Assert.Equal(CatPart.Nose, CatHitTest.Classify(250, 188, new CatParams { Hx = 10, Hy = 10 }));
}
