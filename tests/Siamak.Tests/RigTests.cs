using Siamak.Core.Behavior;
using Siamak.Core.Rig;
using Siamak.Core.Scene;

namespace Siamak.Tests;

public class EasingTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.5, 0.5)]
    [InlineData(1, 1)]
    public void Ease_hits_its_ends_and_middle(double t, double expected) =>
        Assert.Equal(expected, Easing.Ease(t), 6);

    [Fact]
    public void BackOut_overshoots_then_lands_on_one()
    {
        Assert.Equal(0, Easing.BackOut(0), 6);
        Assert.True(Enumerable.Range(1, 99).Select(i => Easing.BackOut(i / 100.0)).Max() > 1);
        Assert.Equal(1, Easing.BackOut(1), 6);
    }

    [Fact]
    public void Trap_rises_holds_and_falls()
    {
        Assert.Equal(0, Easing.Trap(0, 0.3, 0.3), 6);
        Assert.Equal(1, Easing.Trap(0.5, 0.3, 0.3), 6);
        Assert.Equal(0, Easing.Trap(1, 0.3, 0.3), 6);
    }

    [Fact]
    public void Approach_is_frame_rate_independent()
    {
        double a = 0, b = 0;
        for (var i = 0; i < 60; i++) a = Easing.Approach(a, 1, 1 / 60.0, 5);
        for (var i = 0; i < 30; i++) b = Easing.Approach(b, 1, 1 / 30.0, 5);
        Assert.Equal(a, b, 9);
    }

    [Fact]
    public void Spring_settles_on_its_target_after_overshooting()
    {
        var s = new Spring();
        var max = 0.0;
        for (var i = 0; i < 600; i++) { s.Step(10, 1 / 60.0, 170, 13); max = Math.Max(max, s.Value); }
        Assert.True(max > 10);
        Assert.Equal(10, s.Value, 2);
    }
}

public class RigTests
{
    [Fact]
    public void Parameters_move_towards_targets_without_jumping()
    {
        var rig = new CatRig();
        var target = new CatParams { Pupil = 1, Mouth = 1, EarL = 20 };

        rig.Step(target, 1 / 60.0, 0);
        Assert.InRange(rig.Current.Pupil, 0.36, 0.5);
        Assert.InRange(rig.Current.Mouth, 0.01, 0.5);

        for (var i = 0; i < 300; i++) rig.Step(target, 1 / 60.0, i / 60.0);
        Assert.Equal(1, rig.Current.Pupil, 2);
        Assert.Equal(1, rig.Current.Mouth, 2);
        Assert.Equal(20, rig.Current.EarL, 1);
    }

    [Fact]
    public void Cover_moves_at_a_fixed_speed()
    {
        var rig = new CatRig();
        var target = new CatParams { Cover = 1 };
        for (var i = 0; i < 20; i++) rig.Step(target, 1 / 60.0, 0);
        Assert.Equal(20 / 60.0 * 1.5, rig.Current.Cover, 6);
    }

    [Fact]
    public void Bell_swings_when_the_head_moves_and_stays_in_range()
    {
        var rig = new CatRig();
        var target = new CatParams();
        for (var i = 0; i < 120; i++)
        {
            target.Hx = i % 30 < 15 ? 6 : -6;
            rig.Step(target, 1 / 60.0, i / 60.0);
        }
        Assert.NotEqual(0, rig.Bell);
        Assert.InRange(rig.Bell, -35, 35);
    }
}

public class IdleLifeTests
{
    [Fact]
    public void Blinks_within_a_few_seconds_and_lids_stay_in_range()
    {
        var idle = new IdleLife(new Random(1));
        var rig = new CatRig();
        var maxBlink = 0.0;
        for (var t = 0.0; t < 8; t += 1 / 60.0)
        {
            var b = idle.Tick(t, rig, sleeping: false);
            Assert.InRange(b, 0, 1);
            maxBlink = Math.Max(maxBlink, b);
        }
        Assert.True(maxBlink > 0.9);
    }

    [Fact]
    public void Glances_stay_within_their_limits()
    {
        var idle = new IdleLife(new Random(2));
        var rig = new CatRig();
        for (var t = 0.0; t < 30; t += 0.1)
        {
            idle.Tick(t, rig, sleeping: false);
            Assert.InRange(idle.Glance.X, -0.6, 0.6);
            Assert.InRange(idle.Glance.Y, -0.35, 0.25);
        }
    }

    [Fact]
    public void Simulation_runs_a_minute_without_invalid_numbers()
    {
        var sim = new CatSimulation(seed: 3);
        for (var i = 0; i < 3600; i++) sim.Update(1 / 60.0);

        var p = sim.Rig.Current;
        foreach (var v in new[] { p.LookX, p.LookY, p.Pupil, p.EarL, p.EarR, p.Tilt, sim.OpenNow, sim.Breath, sim.TailPhase, sim.Rig.Bell })
            Assert.True(double.IsFinite(v));
        Assert.Equal(60, sim.Time, 6);
    }
}

public class ShapeTests
{
    [Fact]
    public void Tail_narrows_towards_the_tip_and_curls_back()
    {
        var (left, right, tip) = Shapes.Tail(0.02, 0);

        double Width(int i) => Math.Sqrt(Math.Pow(left[i].X - right[i].X, 2) + Math.Pow(left[i].Y - right[i].Y, 2));
        Assert.Equal(Shapes.TailSegments + 1, left.Length);
        Assert.True(Width(0) > Width(Shapes.TailSegments) * 1.8);

        // question-mark curl: the tip comes back left of the tail's furthest point
        var furthest = left.Concat(right).Max(v => v.X);
        Assert.True(tip.X < furthest - 15);
        Assert.True(tip.Y < 352);
    }

    [Fact]
    public void Tail_wave_moves_the_tip_more_than_the_base()
    {
        var a = Shapes.Tail(0.05, 0);
        var b = Shapes.Tail(0.05, 1.4);
        double Move(Vec p, Vec q) => Math.Abs(p.X - q.X) + Math.Abs(p.Y - q.Y);
        Assert.True(Move(a.Left[^1], b.Left[^1]) > Move(a.Left[2], b.Left[2]) * 3);
    }

    [Fact]
    public void Arm_tube_is_wider_at_the_shoulder_than_at_the_wrist()
    {
        var t = Shapes.ArmTube(new Vec(215, 252), new Vec(210, 300), new Vec(222, 342));
        double D(Vec a, Vec b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
        Assert.Equal(26, D(t[0], t[5]), 6);
        Assert.Equal(20, D(t[2], t[3]), 6);
    }

    [Fact]
    public void Lids_and_pupil_follow_the_design_formulas()
    {
        Assert.Equal(-17, Shapes.UpperLidY(1), 6);
        Assert.Equal(14, Shapes.UpperLidY(0), 6);
        Assert.Equal(17, Shapes.LowerLidY(0), 6);
        Assert.Equal((10.4, 13.0), Shapes.Pupil(1));
    }
}

public class KeyboardLayoutTests
{
    [Fact]
    public void Faces_the_cat_space_on_top_numbers_at_the_bottom()
    {
        var space = KeyboardLayout.Find("SPACE")!;
        var one = KeyboardLayout.Find("1")!;
        Assert.True(space.Cy < one.Cy);
    }

    [Fact]
    public void Is_mirrored_the_cats_left_hand_keys_are_on_our_right()
    {
        Assert.True(KeyboardLayout.Find("Q")!.Cx > KeyboardLayout.Find("P")!.Cx);
        Assert.True(KeyboardLayout.Find("A")!.Cx > KeyboardLayout.CenterX);
        Assert.True(KeyboardLayout.Find("L")!.Cx < KeyboardLayout.CenterX);
    }

    [Fact]
    public void Has_perspective_rows_get_wider_towards_the_viewer()
    {
        double RowWidth(string a, string b) => Math.Abs(KeyboardLayout.Find(a)!.Cx - KeyboardLayout.Find(b)!.Cx);
        Assert.True(RowWidth("Z", "/") < RowWidth("1", "="));
        Assert.True(KeyboardLayout.Find("SPACE")!.Scale < KeyboardLayout.Find("ESC")!.Scale);
    }

    [Fact]
    public void Every_key_is_unique_and_inside_the_case()
    {
        var keys = KeyboardLayout.Keys;
        Assert.Equal(keys.Count, keys.Select(k => k.Id).Distinct().Count());
        foreach (var k in keys)
        {
            var halfWidth = KeyboardLayout.Width / 2 * KeyboardLayout.ScaleAt(k.Cy) + 1;
            Assert.True(k.Cx - k.Width / 2 >= KeyboardLayout.CenterX - halfWidth, k.Id);
            Assert.True(k.Cx + k.Width / 2 <= KeyboardLayout.CenterX + halfWidth, k.Id);
            Assert.InRange(k.Cy, KeyboardLayout.Top, KeyboardLayout.Bottom);
        }
    }
}
