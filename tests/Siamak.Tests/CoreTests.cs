using Siamak.Core;

namespace Siamak.Tests;

public sealed class FileLogTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "siamak-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Writes_levels_and_messages_and_creates_the_folder()
    {
        var log = new FileLog(_dir);

        log.Info("started");
        log.Error("boom", new InvalidOperationException("details"));

        var text = File.ReadAllText(log.FilePath);
        Assert.Contains("[INFO] started", text);
        Assert.Contains("[ERROR] boom", text);
        Assert.Contains("System.InvalidOperationException", text);
    }

    [Fact]
    public void Never_writes_exception_messages_which_could_hold_typed_keys()
    {
        var log = new FileLog(_dir);
        try { _ = new Dictionary<string, int>()["secret-key-A"]; }
        catch (Exception ex) { log.Error("lookup failed", ex); }

        var text = File.ReadAllText(log.FilePath);
        Assert.Contains("KeyNotFoundException", text);
        Assert.DoesNotContain("secret-key-A", text);
    }

    [Fact]
    public void Rotates_to_a_single_previous_file_when_too_big()
    {
        var log = new FileLog(_dir, maxBytes: 200);

        for (var i = 0; i < 20; i++) log.Info(new string('x', 50));

        Assert.True(File.Exists(log.FilePath + ".1"));
        Assert.True(new FileInfo(log.FilePath).Length < 400);
        Assert.Equal(2, Directory.GetFiles(_dir).Length); // siamak.log + siamak.log.1, nothing older
    }
}

public class SingleInstanceTests
{
    [Fact]
    public void Second_instance_with_the_same_name_is_not_first()
    {
        var name = @"Local\Siamak.Tests." + Guid.NewGuid().ToString("N");

        using var first = new SingleInstance(name);
        Assert.True(first.IsFirst);

        // A second process would see the mutex as taken; on another thread we get the same answer.
        var secondIsFirst = true;
        var t = new Thread(() =>
        {
            using var second = new SingleInstance(name);
            secondIsFirst = second.IsFirst;
        });
        t.Start();
        t.Join();

        Assert.False(secondIsFirst);
    }
}
