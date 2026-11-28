using Siamak.Core.Behavior;
using Siamak.Core.Input;
using Siamak.Core.Scene;

namespace Siamak.Tests;

public class ScanCodeMapTests
{
    [Theory]
    [InlineData(0x21, false, "F")]       // F on QWERTY, «ب» on Persian: same physical key
    [InlineData(0x10, false, "Q")]
    [InlineData(0x39, false, "SPACE")]
    [InlineData(0x1C, false, "↵")]
    [InlineData(0x1D, false, "CTRL")]
    [InlineData(0x1D, true, "CTRLR")]
    [InlineData(0x02, false, "1")]
    [InlineData(0x3B, false, "1")]       // F1 → number row
    [InlineData(0x48, true, "SHIFTR")]   // up arrow
    [InlineData(0x53, true, "⌫")]        // delete
    public void Maps_physical_keys(int scan, bool extended, string expected) =>
        Assert.Equal(expected, ScanCodeMap.ToKeyId(scan, extended));

    [Fact]
    public void Every_mapped_key_exists_on_the_mini_keyboard()
    {
        for (var scan = 0; scan < 0x80; scan++)
            foreach (var ext in new[] { false, true })
                if (ScanCodeMap.ToKeyId(scan, ext) is { } id)
                    Assert.NotNull(KeyboardLayout.Find(id));
    }
}

public class KeyLabelTests
{
    [Fact]
    public void Shows_the_typed_character_including_persian() =>
        Assert.Equal("ب", KeyLabels.Label(0x46, "F", "ب", Modifiers.None));

    [Fact]
    public void Names_special_keys() =>
        Assert.Equal("Space", KeyLabels.Label(0x20, "SPACE", " ", Modifiers.None));

    [Fact]
    public void Combos_use_the_physical_key_even_on_a_persian_layout() =>
        Assert.Equal("Ctrl + C", KeyLabels.Label(0x43, "C", "ز", Modifiers.Ctrl));

    [Fact]
    public void Shift_alone_does_not_make_a_combo() =>
        Assert.Equal("A", KeyLabels.Label(0x41, "A", "A", Modifiers.Shift));

    [Fact]
    public void Modifiers_are_named() =>
        Assert.Equal("Ctrl", KeyLabels.Label(0xA2, "CTRL", null, Modifiers.None));
}

public class TypingTests
{
    private static CatSimulation Sim()
    {
        var s = new CatSimulation(seed: 7);
        s.Update(1 / 30.0);
        return s;
    }

    private static void Run(CatSimulation s, double seconds)
    {
        for (var t = 0.0; t < seconds; t += 1 / 30.0) s.Update(1 / 30.0);
    }

    [Fact]
    public void The_right_paw_presses_keys_on_the_cats_left_half_and_lights_them()
    {
        var s = Sim();
        var f = KeyboardLayout.Find("F")!;   // cat's left hand → viewer's right paw

        s.KeyDown("F", "F");
        Run(s, 0.3);

        Assert.True(s.PawR.Held);
        Assert.Equal(f.Cx, s.PawR.X, 0);
        Assert.Contains("F", s.LitKeys);
        Assert.False(s.PawL.Held);
    }

    [Fact]
    public void A_tap_stays_lit_briefly_then_goes_out()
    {
        var s = Sim();
        s.KeyDown("J", "J");
        s.KeyUp("J");
        s.Update(1 / 30.0);
        Assert.Contains("J", s.LitKeys);
        Run(s, 0.2);
        Assert.DoesNotContain("J", s.LitKeys);
    }

    [Fact]
    public void A_combo_uses_both_paws()
    {
        var s = Sim();
        s.KeyDown("CTRL", "Ctrl");   // cat's left → viewer's right paw
        s.KeyDown("C", "Ctrl + C");  // also cat's left, but that paw is busy
        Run(s, 0.3);

        Assert.True(s.PawR.Held);
        Assert.True(s.PawL.Held);
        Assert.Equal("CTRL", s.PawR.KeyId);
        Assert.Equal("C", s.PawL.KeyId);
    }

    [Fact]
    public void Paws_go_back_to_rest_after_typing()
    {
        var s = Sim();
        s.KeyDown("Q", "Q");
        s.KeyUp("Q");
        Run(s, 2.5);
        Assert.Equal(SceneLayout.RestR.X, s.PawR.X, 0);
        Assert.Equal(SceneLayout.RestR.Y, s.PawR.Y, 0);
    }

    [Fact]
    public void Looks_at_the_keyboard_while_typing()
    {
        var s = Sim();
        for (var i = 0; i < 10; i++) { s.KeyDown("D", "D"); s.KeyUp("D"); Run(s, 0.1); }
        Assert.True(s.Rig.Current.LookY > 0.6);
    }

    [Fact]
    public void Bubbles_pop_cap_at_six_and_fade_out()
    {
        var s = Sim();
        foreach (var k in "ASDFGHJK") { s.KeyDown(k.ToString(), k.ToString()); s.KeyUp(k.ToString()); }
        Assert.Equal(KeyBubble.MaxAlive, s.Bubbles.Count);
        Assert.Equal("K", s.Bubbles[^1].Label);
        Run(s, 1.3);
        Assert.Empty(s.Bubbles);
    }

    [Fact]
    public void Bubble_animation_pops_rises_and_fades()
    {
        var b = new KeyBubble("A", 100, 300, Start: 0, Drift: 0, Tilt: 0);
        var start = b.At(0);
        var mid = b.At(0.5);
        var end = b.At(KeyBubble.Lifetime);
        Assert.Equal(0.4, start.Scale, 6);
        Assert.Equal(1, mid.Scale, 6);
        Assert.True(mid.Y < start.Y);
        Assert.Equal(1, mid.Opacity, 6);
        Assert.Equal(0, end.Opacity, 6);
    }

    [Fact]
    public void Bubbles_can_be_turned_off()
    {
        var s = Sim();
        s.BubblesEnabled = false;
        s.KeyDown("A", "A");
        Assert.Empty(s.Bubbles);
    }
}

public class PrivacyTests
{
    [Fact]
    public void In_a_password_field_nothing_is_shown_and_the_paws_cover_the_eyes()
    {
        var s = new CatSimulation(seed: 1);
        s.KeyDown("A", "a");
        s.Privacy = true;
        s.Update(1 / 30.0);

        Assert.Empty(s.Bubbles);
        Assert.Empty(s.LitKeys);

        s.KeyDown("S", "s");
        for (var i = 0; i < 40; i++) s.Update(1 / 30.0);

        Assert.Empty(s.Bubbles);
        Assert.Empty(s.LitKeys);
        Assert.False(s.PawL.Held || s.PawR.Held);
        Assert.Equal(1, s.Rig.Current.Cover, 6);
        Assert.True(s.OpenNow < 0.05);
    }

    [Fact]
    public void Eyes_stay_shut_until_the_paws_have_cleared()
    {
        var s = new CatSimulation(seed: 1);
        s.Privacy = true;
        for (var i = 0; i < 40; i++) s.Update(1 / 30.0);
        s.Privacy = false;
        s.Update(1 / 30.0);
        Assert.True(s.Rig.Current.Cover > 0.3);
        Assert.True(s.Rig.Current.Open < 0.6);
    }
}

public class MouseTests
{
    private static void Run(CatSimulation s, double seconds)
    {
        for (var t = 0.0; t < seconds; t += 1 / 30.0) s.Update(1 / 30.0);
    }

    [Fact]
    public void Moving_the_mouse_puts_the_cats_right_paw_on_the_mini_mouse()
    {
        var s = new CatSimulation(seed: 2);
        for (var i = 0; i < 15; i++) { s.MouseMoved(500 + i * 3, 400); s.Update(1 / 30.0); }

        Assert.True(s.MouseMode);
        Assert.Equal(SceneLayout.MousePalm.X, s.PawL.TargetX, 0);
    }

    [Fact]
    public void Clicking_lights_the_button_and_presses_the_paw()
    {
        var s = new CatSimulation(seed: 2);
        s.MouseMoved(10, 10);
        s.MouseButtonChanged(MouseButton.Left, down: true);
        Run(s, 0.2);
        Assert.Equal(MouseButton.Left, s.MouseButtonLit);
        Assert.True(s.PawL.Press > 0.9);

        s.MouseButtonChanged(MouseButton.Left, down: false);
        s.Update(1 / 30.0);
        Assert.Null(s.MouseButtonLit);
    }

    [Fact]
    public void The_wheel_lights_up_briefly()
    {
        var s = new CatSimulation(seed: 2);
        s.Wheel();
        s.Update(1 / 30.0);
        Assert.True(s.WheelLit);
        Run(s, 0.4);
        Assert.False(s.WheelLit);
    }

    [Fact]
    public void One_paw_types_while_the_other_stays_on_the_mouse()
    {
        var s = new CatSimulation(seed: 2);
        s.MouseMoved(10, 10);
        s.KeyDown("A", "A");      // cat's left hand (viewer's right paw)
        Run(s, 0.3);
        s.MouseMoved(12, 10);
        s.Update(1 / 30.0);

        Assert.True(s.MouseMode);
        Assert.True(s.PawR.Held);
        Assert.Equal(SceneLayout.MousePalm.X, s.PawL.TargetX, 0);
    }

    [Fact]
    public void Typing_with_the_mouse_paw_takes_it_off_the_mouse()
    {
        var s = new CatSimulation(seed: 2);
        s.MouseMoved(10, 10);
        s.KeyDown("L", "L");      // cat's right hand = mouse paw
        Run(s, 0.3);
        Assert.False(s.MouseMode);
        Assert.Equal("L", s.PawL.KeyId);
    }
}
