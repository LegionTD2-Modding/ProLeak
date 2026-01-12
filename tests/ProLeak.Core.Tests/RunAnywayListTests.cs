using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Core.Tests;

public class RunAnywayListTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-runanyway-" + Guid.NewGuid().ToString("N"));
    private string PathOf => System.IO.Path.Combine(_dir, "run-anyway.json");

    public RunAnywayListTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, true);

    private static Func<string, FeatureState> States(params (string Id, FeatureState State)[] states)
    {
        var d = states.ToDictionary(s => s.Id, s => s.State);
        return id => d.TryGetValue(id, out var s) ? s : FeatureState.Ready;
    }

    private RunAnywayList Saved(params string[] features)
    {
        var list = RunAnywayList.Load(PathOf);
        foreach (var f in features) { list.Add(f); }
        return list;
    }

    [Fact]
    public void ARunAnywayIsKeptAcrossStarts()
    {
        Saved("ui");
        Assert.Equal(new[] { "ui" }, RunAnywayList.Load(PathOf).Features);
    }

    [Fact]
    public void AtStartWhatStillNeedsItIsRunAnywayAndWhatNoLongerDoesIsDropped()
    {
        Saved("ui", "world", "recorder");
        var start = RunAnywayList.Load(PathOf).Start(States(("ui", FeatureState.Changed), ("recorder", FeatureState.Missing)), new List<string>());
        Assert.Equal(new[] { "ui" }, start.Force);
        Assert.Equal(new[] { "world" }, start.NoLongerNeeded);
        Assert.Equal(new[] { "recorder" }, start.CannotRun);
        Assert.Empty(start.Suspended);
        Assert.Equal(new[] { "ui" }, RunAnywayList.Load(PathOf).Features);
    }

    [Fact]
    public void AGameThatDidNotCloseCleanlyWhileRunningAnywayRunsNothingAnywayNext()
    {
        Saved("ui");
        var first = RunAnywayList.Load(PathOf);
        Assert.Equal(new[] { "ui" }, first.Start(States(("ui", FeatureState.Changed)), new List<string>()).Force);
        // No Stopped(): the game went down with ui forced.
        var next = RunAnywayList.Load(PathOf).Start(States(("ui", FeatureState.Changed)), new List<string>());
        Assert.Empty(next.Force);
        Assert.Equal(new[] { "ui" }, next.Suspended);
        Assert.Empty(RunAnywayList.Load(PathOf).Features);
    }

    [Fact]
    public void AGameThatClosedCleanlyRunsItsListAnywayAgain()
    {
        Saved("ui");
        var first = RunAnywayList.Load(PathOf);
        first.Start(States(("ui", FeatureState.Changed)), new List<string>());
        first.Stopped();
        Assert.Equal(new[] { "ui" }, RunAnywayList.Load(PathOf).Start(States(("ui", FeatureState.Changed)), new List<string>()).Force);
    }

    [Fact]
    public void AFeatureThatFailedWhileRunAnywayLeavesTheList()
    {
        var list = Saved("ui", "world");
        list.Remove("world");
        Assert.Equal(new[] { "ui" }, RunAnywayList.Load(PathOf).Features);
    }

    [Fact]
    public void AnOldListInTheConfigMovesOverOnce()
    {
        var start = RunAnywayList.Load(PathOf).Start(States(("ui", FeatureState.Changed)), new List<string> { "ui" });
        Assert.Equal(new[] { "ui" }, start.Force);
        Assert.Equal(new[] { "ui" }, RunAnywayList.Load(PathOf).Features);
    }

    [Fact]
    public void ADamagedFileIsAnEmptyList()
    {
        File.WriteAllText(PathOf, "{not json");
        Assert.Empty(RunAnywayList.Load(PathOf).Features);
    }
}
