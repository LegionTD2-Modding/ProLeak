using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class LaneUnitsTests
{
    [Fact]
    public void AUnitTheGameDrawsIsFed() => Assert.True(LaneUnits.Fed(hidden: false, dead: false, shown: true));

    [Fact]
    public void AUnitTheGameHidesIsNotFed()
    {
        Assert.False(LaneUnits.Fed(hidden: true, dead: false, shown: true));
        Assert.False(LaneUnits.Fed(hidden: false, dead: true, shown: true));
        Assert.False(LaneUnits.Fed(hidden: false, dead: false, shown: false));
    }
}
