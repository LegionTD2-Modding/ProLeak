using System;
using System.IO;
using ProLeak.Core.Config;
using ProLeak.Core.Logging;
using ProLeak.Core.Text;
using ProLeak.Python;
using Xunit;

namespace ProLeak.Python.Tests;

public sealed class DebugControlTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "proleak-debugcontrol-" + Guid.NewGuid().ToString("N"));
    private string Config => Path.Combine(_root, "proleak.yml");
    private string Captures => Path.Combine(_root, "captures");

    public DebugControlTests() => Directory.CreateDirectory(Captures);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private DebugControl Control() => new(new CoreConfig { Dev = true }, Config, Captures);

    private string Capture(string name)
    {
        var path = Path.Combine(Captures, name + DebugGames.Extension);
        File.WriteAllText(path, CaptureFormat.Header(new CaptureHeader { GameVersion = "26.10a", Map = "legiontd2" }) + "\n");
        return path;
    }

    [Fact]
    public void OneJobRunsAtATimeAndItsProgressReachesTheMenu()
    {
        var c = Control();
        Assert.True(c.Begin("report"));
        Assert.False(c.Begin("games"));
        c.Progress(2, 5);
        Assert.True(c.ChangedNow());
        Assert.False(c.ChangedNow());
        var status = Assert.IsAssignableFrom<System.Collections.Generic.IReadOnlyDictionary<string, object?>>(JsonTree.Parse(c.StatusJson()));
        Assert.Equal(("report", "2", "5"), (JsonTree.Str(status, "work"), JsonTree.Str(status, "done"), JsonTree.Str(status, "total")));
        c.Finish();
        Assert.True(c.ChangedNow());
        Assert.True(c.Begin("games"));
    }

    [Fact]
    public void ClearingWaitsForAJobAndKeepsTheGameBeingCaptured()
    {
        var c = Control();
        Capture("20261105-100000-a");
        var current = Capture("20261105-120000-c");
        c.CurrentFile = () => current;
        c.Begin("games");
        Assert.NotNull(c.Clear().Problem);
        Assert.Equal(2, Directory.GetFiles(Captures).Length);
        c.Finish();
        var (removed, problem) = c.Clear();
        Assert.Equal(1, removed);
        Assert.Null(problem);
        Assert.Equal(new[] { current }, Directory.GetFiles(Captures));
    }

    [Fact]
    public void TheSettingIsSavedAndReadBack()
    {
        var c = Control();
        Assert.True(c.On);
        c.Set(false);
        Assert.False(CoreConfig.Load(Config).Capture);
        c.Set(true);
        Assert.True(CoreConfig.Load(Config).Capture);
    }
}
