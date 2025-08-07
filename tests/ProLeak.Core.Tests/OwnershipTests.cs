using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Ownership;
using Xunit;

namespace ProLeak.Core.Tests;

public class OwnershipTests
{
    [Fact]
    public void ReleasesInReverseCreationOrderPerOwner()
    {
        var reg = new OwnershipRegistry();
        var released = new List<string>();
        reg.Add("a", new OwnedAction("handler", () => released.Add("a1")));
        reg.Add("b", new OwnedAction("timer", () => released.Add("b1")));
        reg.Add("a", new OwnedAction("timer", () => released.Add("a2")));
        Assert.Empty(reg.ReleaseAll("a"));
        Assert.Equal(new[] { "a2", "a1" }, released);
        Assert.Equal(0, reg.Count("a"));
        Assert.Equal(1, reg.Count("b"));
    }

    [Fact]
    public void ThrowingReleaseIsReportedAndOthersStillRelease()
    {
        var reg = new OwnershipRegistry();
        var released = new List<string>();
        reg.Add("a", new OwnedAction("handler", () => released.Add("a1")));
        reg.Add("a", new OwnedAction("socket", () => throw new InvalidOperationException("stuck")));
        var errors = reg.ReleaseAll("a");
        Assert.Equal("socket", errors.Single().Kind);
        Assert.Equal(new[] { "a1" }, released);
        Assert.Equal(0, reg.Count("a"));
    }

    [Fact]
    public void RemoveReleasesOnceAndUnknownTokenIsFalse()
    {
        var reg = new OwnershipRegistry();
        var n = 0;
        var t = reg.Add("a", new OwnedAction("timer", () => n++));
        Assert.True(reg.Remove(t));
        Assert.False(reg.Remove(t));
        reg.ReleaseAll("a");
        Assert.Equal(1, n);
    }

    [Fact]
    public void AddDuringReleaseAllIsReleasedToo()
    {
        var reg = new OwnershipRegistry();
        var released = new List<string>();
        reg.Add("a", new OwnedAction("handler", () =>
        {
            released.Add("first");
            reg.Add("a", new OwnedAction("late", () => released.Add("late")));
        }));
        reg.ReleaseAll("a");
        Assert.Equal(new[] { "first", "late" }, released);
        Assert.Equal(0, reg.Count("a"));
    }

    [Fact]
    public void CountsByKind()
    {
        var reg = new OwnershipRegistry();
        reg.Add("a", new OwnedAction("timer", () => { }));
        reg.Add("a", new OwnedAction("timer", () => { }));
        reg.Add("a", new OwnedAction("handler", () => { }));
        Assert.Equal(2, reg.CountByKind("a")["timer"]);
    }
}
