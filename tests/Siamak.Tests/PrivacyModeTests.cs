using System.Reflection;
using Siamak.Core;
using Siamak.Core.Behavior;
using Siamak.Core.Scene;

namespace Siamak.Tests;

public class PrivacyModeTests
{
    private static void Run(CatSimulation s, double seconds)
    {
        for (var t = 0.0; t < seconds; t += 1 / 30.0) s.Update(1 / 30.0);
    }

    [Fact]
    public void Only_the_hand_is_known_no_key_lights_and_no_bubble()
    {
        var s = new CatSimulation(seed: 1) { PrivacyMode = true };
        s.KeyDown("Q", "q");      // far corner on the cat's left hand
        Run(s, 0.3);

        Assert.Empty(s.LitKeys);
        Assert.Empty(s.Bubbles);
        Assert.True(s.PawR.Held);
        var home = KeyboardLayout.Find("F")!;    // the paw taps its home key, not Q
        Assert.Equal(home.Cx, s.PawR.X, 0);
    }

    [Fact]
    public void Both_keys_on_one_side_look_the_same()
    {
        var a = new CatSimulation(seed: 1) { PrivacyMode = true };
        var b = new CatSimulation(seed: 1) { PrivacyMode = true };
        a.KeyDown("Q", "q");
        b.KeyDown("V", "v");
        Run(a, 0.3);
        Run(b, 0.3);
        Assert.Equal(a.PawR.X, b.PawR.X, 6);
        Assert.Equal(a.PawR.Y, b.PawR.Y, 6);
    }

    [Fact]
    public void Turning_it_on_clears_what_was_showing()
    {
        var s = new CatSimulation(seed: 1);
        s.KeyDown("A", "a");
        Assert.NotEmpty(s.Bubbles);
        s.PrivacyMode = true;
        Assert.Empty(s.Bubbles);
        Assert.Empty(s.LitKeys);
    }

    [Fact]
    public void The_core_has_no_network_code()
    {
        var refs = typeof(CatSimulation).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? "");
        Assert.DoesNotContain(refs, n => n.StartsWith("System.Net", StringComparison.Ordinal));
        var types = typeof(FileLog).Assembly.GetTypes()
            .SelectMany(t => t.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
            .Select(f => f.FieldType.Namespace ?? "");
        Assert.DoesNotContain(types, n => n.StartsWith("System.Net", StringComparison.Ordinal));
    }
}
