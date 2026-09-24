using System.Collections.Generic;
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
    public void AFlyingUnitIsMarkedForTheShader()
    {
        Assert.Equal((0.02f, -1f, 1f), LaneUnits.Info(-0.02f, lanesTeam: false, flying: true));
        Assert.Equal((0.02f, 1f, 0f), LaneUnits.Info(0.02f, lanesTeam: true, flying: false));
    }

    [Fact]
    public void TheGridCoversItsCornersOnTheTexture()
    {
        Assert.Equal((0.1f, 0.2f, 0.9f, 0.8f), LaneUnits.Grid(new[] { (0.9f, 0.2f), (0.1f, 0.8f), (0.5f, 0.5f) }));
        Assert.Equal((0f, 0f, 1f, 1f), LaneUnits.Grid(System.Array.Empty<(float, float)>()));
    }

    [Fact]
    public void AGridAlreadyDrawnLaterKeepsItsOrder() => Assert.Equal(3000, LaneUnits.GridQueue(gridQueue: 3000, layerQueue: 2451));

    [Fact]
    public void TheFloorIsTheSkinTheDecalHolds()
    {
        var game = new Dictionary<string, string?> { ["_TextureSample0"] = "skin" };
        Assert.Equal("skin", LaneUnits.Floor(game));
        var standard = new Dictionary<string, string?> { ["_MainTex"] = "main", ["_TextureSample0"] = "other" };
        Assert.Equal("main", LaneUnits.Floor(standard));
        var unset = new Dictionary<string, string?> { ["_MainTex"] = null, ["_TextureSample0"] = "skin" };
        Assert.Equal("skin", LaneUnits.Floor(unset));
    }

    [Fact]
    public void ADecalWithNoSkinHasNoFloor() =>
        Assert.Null(LaneUnits.Floor(new Dictionary<string, string?> { ["_MainTex"] = null }));
}
