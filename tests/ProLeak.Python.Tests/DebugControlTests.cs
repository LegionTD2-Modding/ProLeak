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

    private readonly System.Collections.Generic.List<Action> _counts = new();
    private long _clock;

    private DebugControl Control() => new(new CoreConfig { Dev = true }, Config, Captures, _counts.Add, () => _clock);

    private static System.Collections.Generic.IReadOnlyDictionary<string, object?> Status(DebugControl c) =>
        Assert.IsAssignableFrom<System.Collections.Generic.IReadOnlyDictionary<string, object?>>(JsonTree.Parse(c.StatusJson()));

    private void RunCounts()
    {
        var now = _counts.ToArray();
        _counts.Clear();
        foreach (var count in now) { count(); }
    }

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
        Assert.NotNull(c.Clear());
        Assert.Equal(2, Directory.GetFiles(Captures).Length);
        c.Finish();
        Assert.Null(c.Clear());
        RunCounts();
        Assert.Equal(new[] { current }, Directory.GetFiles(Captures));
    }

    // Removing hundreds of captures takes longer than a menu click may: the menu shows the work
    // under way, then counts again once it is done.
    [Fact]
    public void ClearingRunsOffTheCallersThreadAndTheMenuCountsAgainAfter()
    {
        var c = Control();
        Capture("20261105-100000-a");
        Status(c);
        RunCounts();
        Assert.Equal("1", JsonTree.Str(Status(c), "games"));
        c.ChangedNow();
        Assert.Null(c.Clear());
        Assert.Single(Directory.GetFiles(Captures));
        Assert.Equal("clear", JsonTree.Str(Status(c), "work"));
        Assert.False(c.Begin("games"));
        RunCounts();
        Assert.Empty(Directory.GetFiles(Captures));
        Assert.True(c.ChangedNow());
        var status = Status(c);
        Assert.Null(JsonTree.Str(status, "work"));
        RunCounts();
        Assert.True(c.ChangedNow());
        Assert.Equal("0", JsonTree.Str(Status(c), "games"));
    }

    // A clear that lands while a count is reading the headers leaves that count out of date: the
    // menu builds again once it ends, and that build counts again.
    [Fact]
    public void ACountOverTakenByAClearAsksForAnotherBuild()
    {
        var c = Control();
        Capture("20261105-100000-a");
        Status(c);
        RunCounts();
        c.ChangedNow();
        _clock += DebugControl.RecountMillis;
        Status(c);                          // a count is due and queued
        var count = _counts[0];
        _counts.Clear();
        c.Set(false);                       // the captures' state changed while it waits
        count();
        Assert.True(c.ChangedNow());
    }

    [Fact]
    public void TheStatusCountsTheCapturesOffTheCallersThread()
    {
        var c = Control();
        Capture("20261105-100000-a");
        var status = Status(c);
        Assert.Null(JsonTree.Str(status, "games"));
        Assert.Single(_counts);
        Status(c);
        Assert.Single(_counts);
        RunCounts();
        Assert.True(c.ChangedNow());
        Assert.Equal(("1", "1"), (JsonTree.Str(Status(c), "games"), JsonTree.Str(Status(c), "official")));
    }

    [Fact]
    public void ACountStandsAWhileUnlessTheCapturesChange()
    {
        var c = Control();
        Capture("20261105-100000-a");
        Status(c);
        RunCounts();
        c.ChangedNow();
        Status(c);
        Assert.Empty(_counts);
        _clock += DebugControl.RecountMillis;
        Status(c);
        RunCounts();
        Assert.False(c.ChangedNow());
        Capture("20261105-110000-b");
        c.Clear();
        RunCounts();
        Status(c);
        RunCounts();
        Assert.True(c.ChangedNow());
        Assert.Equal("0", JsonTree.Str(Status(c), "games"));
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
