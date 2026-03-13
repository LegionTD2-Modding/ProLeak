using System;
using System.Collections.Generic;
using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class PendingWorkTests
{
    [Fact]
    public void WorkRunsInOrderWithinTheSliceAndAtLeastOneKeyAFrame()
    {
        var work = new PendingWork<string>();
        foreach (var k in new[] { "a", "b", "c", "b" }) { work.Add(k); }
        Assert.Equal(3, work.Count);
        var done = new List<string>();
        var spent = 0.0;
        // Each key costs 3 ms against a 5 ms slice: two this frame.
        work.Run(k => { done.Add(k); spent += 3; }, () => spent, 5);
        Assert.Equal(new[] { "a", "b" }, done);
        // A key costing more than the whole slice still runs, alone.
        spent = 0;
        work.Add("d");
        work.Run(k => { done.Add(k); spent += 50; }, () => spent, 5);
        Assert.Equal(new[] { "a", "b", "c" }, done);
        spent = 0;
        work.Run(k => done.Add(k), () => spent, 5);
        Assert.Equal(new[] { "a", "b", "c", "d" }, done);
        Assert.Equal(0, work.Count);
    }

    [Fact]
    public void ADroppedKeyIsNotDoneAndWorkThatThrowsLeavesTheRestQueued()
    {
        var work = new PendingWork<long>();
        work.Add(1);
        work.Add(2);
        work.Add(3);
        work.Drop(2);
        Assert.False(work.Contains(2));
        Assert.Throws<InvalidOperationException>(() => work.Run(k => throw new InvalidOperationException(), () => 0, 5));
        Assert.Equal(1, work.Count);
        Assert.True(work.Contains(3));
        var done = new List<long>();
        work.Run(k => { done.Add(k); work.Add(k); }, () => 0, 5);
        // Queued again from its own work: done once this frame, waiting for the next.
        Assert.Equal(new long[] { 3 }, done);
        Assert.True(work.Contains(3));
    }
}
