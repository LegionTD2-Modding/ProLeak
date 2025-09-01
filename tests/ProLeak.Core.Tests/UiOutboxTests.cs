using System;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class UiOutboxTests
{
    private readonly FakeClock _clock = new();

    [Fact]
    public void MessagesWaitForReadyAndArriveInOrder()
    {
        var box = new UiOutbox(_clock);
        Assert.True(box.Enqueue("a"));
        Assert.True(box.Enqueue("b"));
        Assert.Empty(box.Drain());
        box.MarkBound();
        _clock.Now = TimeSpan.FromSeconds(59);
        box.MarkReady();
        Assert.Equal(new[] { "a", "b" }, box.Drain());
        Assert.False(box.Abandoned);
    }

    [Fact]
    public void ABoundPageThatNeverGetsReadyStopsTheQueue()
    {
        var box = new UiOutbox(_clock);
        box.MarkBound();
        Assert.True(box.Enqueue("a"));
        _clock.Now = UiOutbox.ReadyWait + TimeSpan.FromSeconds(1);
        Assert.Empty(box.Drain());
        Assert.True(box.Abandoned);
        Assert.False(box.Enqueue("b"));
        box.MarkReady();
        Assert.Empty(box.Drain());
    }

    [Fact]
    public void AViewThatIsNeverBoundStopsTheQueue()
    {
        var box = new UiOutbox(_clock);
        Assert.True(box.Enqueue("a"));
        _clock.Now = UiOutbox.BindWait - TimeSpan.FromSeconds(1);
        Assert.True(box.Enqueue("b"));
        Assert.False(box.Abandoned);
        _clock.Now = UiOutbox.BindWait + TimeSpan.FromSeconds(1);
        Assert.False(box.Enqueue("c"));
        Assert.True(box.Abandoned);
    }
}
