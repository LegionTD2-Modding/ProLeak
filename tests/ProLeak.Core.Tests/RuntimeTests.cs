using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProLeak.Core.Runtime;
using Xunit;

namespace ProLeak.Core.Tests;

internal sealed class FakeClock : IClock
{
    public TimeSpan Now { get; set; }
}

public class RuntimeTests
{
    [Fact]
    public void FiveFaultsInsideTenSecondsTrip()
    {
        var clock = new FakeClock();
        var f = new FaultTracker(clock);
        for (var i = 0; i < 4; i++) { Assert.False(f.Record("a")); clock.Now += TimeSpan.FromSeconds(2); }
        Assert.True(f.Record("a"));    // fifth at t=8 s
    }

    [Fact]
    public void FaultsSpreadOverMoreThanTenSecondsDoNotTrip()
    {
        var clock = new FakeClock();
        var f = new FaultTracker(clock);
        for (var i = 0; i < 20; i++) { Assert.False(f.Record("a")); clock.Now += TimeSpan.FromSeconds(2.6); }
    }

    [Fact]
    public void OwnersAreCountedSeparatelyAndResetClears()
    {
        var clock = new FakeClock();
        var f = new FaultTracker(clock);
        for (var i = 0; i < 4; i++) { f.Record("a"); f.Record("b"); }
        f.Reset("a");
        Assert.False(f.Record("a"));
        Assert.True(f.Record("b"));
    }

    [Fact]
    public void QueueDrainsOnlyWhatWasQueuedBefore()
    {
        var q = new MainThreadQueue();
        var ran = new List<int>();
        q.Enqueue(() => { ran.Add(1); q.Enqueue(() => ran.Add(2)); });
        Assert.Equal(1, q.Drain(_ => { }));
        Assert.Equal(new[] { 1 }, ran);
        Assert.Equal(1, q.Drain(_ => { }));
        Assert.Equal(new[] { 1, 2 }, ran);
        Assert.True(q.IsEmpty);
    }

    [Fact]
    public void QueueReportsExceptionsAndContinues()
    {
        var q = new MainThreadQueue();
        var errors = new List<Exception>();
        var ran = false;
        q.Enqueue(() => throw new InvalidOperationException());
        q.Enqueue(() => ran = true);
        q.Drain(errors.Add);
        Assert.True(ran);
        Assert.Single(errors);
    }

    [Fact]
    public void QueueAcceptsFromManyThreads()
    {
        var q = new MainThreadQueue();
        var n = 0;
        Parallel.For(0, 1000, _ => q.Enqueue(() => n++));
        Assert.Equal(1000, q.Drain(_ => { }));
        Assert.Equal(1000, n);
    }
}
