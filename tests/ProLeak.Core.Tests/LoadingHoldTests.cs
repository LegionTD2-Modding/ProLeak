using System.Collections.Generic;
using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class LoadingHoldTests
{
    [Fact]
    public void TheLoadingScreenWaitsUntilTheAssetsHaveLoaded()
    {
        var left = new Queue<bool>(new[] { true, true, true, false });
        var finished = 0;
        var hold = LoadingHold.Until(() => left.Dequeue(), () => finished++);
        for (var frame = 0; frame < 3; frame++)
        {
            Assert.True(hold.MoveNext());
            Assert.Equal(0, finished);
        }
        Assert.False(hold.MoveNext());
        Assert.Equal(1, finished);
    }

    [Fact]
    public void NothingLeftToLoadFinishesOnTheFirstStep()
    {
        var finished = 0;
        var hold = LoadingHold.Until(() => false, () => finished++);
        Assert.False(hold.MoveNext());
        Assert.Equal(1, finished);
    }
}
