using System.Collections.Generic;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class SelectionPlanTests
{
    private static bool Selectable(short u) => u != 99;

    [Fact]
    public void ANewSelectionReplacesTheOldOne()
    {
        var (clear, select) = SelectionPlan.For(new short[] { 1, 2 }, new short[] { 3, 3, 4 }, add: false, Selectable);
        Assert.True(clear);
        Assert.Equal(new short[] { 3, 4 }, select);
    }

    [Fact]
    public void AddingKeepsTheSelectionAndSelectsOnlyWhatIsNotInIt()
    {
        var (clear, select) = SelectionPlan.For(new short[] { 1, 2 }, new short[] { 2, 3 }, add: true, Selectable);
        Assert.False(clear);
        Assert.Equal(new short[] { 3 }, select);
    }

    [Fact]
    public void TheSameSelectionIsLeftAsItIs()
    {
        var (clear, select) = SelectionPlan.For(new short[] { 1, 2 }, new short[] { 2, 1 }, add: false, Selectable);
        Assert.False(clear);
        Assert.Empty(select);
    }

    [Fact]
    public void NothingTheGameWouldSelectLeavesTheSelectionAsItIs()
    {
        var (clear, select) = SelectionPlan.For(new short[] { 1 }, new short[] { 99 }, add: false, Selectable);
        Assert.False(clear);
        Assert.Empty(select);
        Assert.Equal(new short[] { 5 }, SelectionPlan.For(new List<short>(), new short[] { 99, 5 }, add: false, Selectable).Select);
    }
}
