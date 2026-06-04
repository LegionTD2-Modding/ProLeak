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

    [Fact]
    public void TheShadersLayerDrawsOverTheLaneAndUnderTheGrid()
    {
        var layer = LaneUnits.LayerQueue(decalQueue: 2450);
        Assert.Equal(2451, layer);
        Assert.Equal(2452, LaneUnits.GridQueue(gridQueue: 2450, layerQueue: layer));
        Assert.Equal(2452, LaneUnits.GridQueue(gridQueue: 2451, layerQueue: layer));
    }

    [Fact]
    public void AGridAlreadyDrawnLaterKeepsItsOrder() => Assert.Equal(3000, LaneUnits.GridQueue(gridQueue: 3000, layerQueue: 2451));
}
