using System.Collections.Generic;
using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class LaneUnitsTests
{
    [Fact]
    public void AUnitTheGameDrawsIsFed()
    {
        Assert.True(LaneUnits.Fed(hidden: false, dead: false, shown: true, modelScale: 1f));
        Assert.True(LaneUnits.Fed(hidden: false, dead: false, shown: true, modelScale: 0.08f));
    }

    [Fact]
    public void AUnitTheGameHidesIsNotFed()
    {
        Assert.False(LaneUnits.Fed(hidden: true, dead: false, shown: true, modelScale: 1f));
        Assert.False(LaneUnits.Fed(hidden: false, dead: true, shown: true, modelScale: 1f));
        Assert.False(LaneUnits.Fed(hidden: false, dead: false, shown: false, modelScale: 1f));
    }

    // A player's builder stands in the middle of the lane, its model active and drawn at 0.01.
    [Fact]
    public void AUnitTheMapDrawsTooSmallToSeeIsNotFed() =>
        Assert.False(LaneUnits.Fed(hidden: false, dead: false, shown: true, modelScale: 0.01f));

    [Fact]
    public void TheShadersLayerDrawsOverTheLaneAndUnderTheGrid()
    {
        var layer = LaneUnits.LayerQueue(decalQueue: 2450);
        Assert.Equal(2451, layer);
        Assert.Equal(2452, LaneUnits.GridQueue(gridQueue: 2450, layerQueue: layer));
        Assert.Equal(2452, LaneUnits.GridQueue(gridQueue: 2451, layerQueue: layer));
    }

    [Fact]
    public void ARaisedLayerDrawsAfterTheSolidModelsAndALayerOnTheLaneKeepsItsPlace()
    {
        Assert.Equal(LaneUnits.SeeThroughQueue, LaneUnits.RaisedQueue(2451, lift: 0.12f));
        Assert.Equal(3100, LaneUnits.RaisedQueue(3100, lift: 0.12f));
        Assert.Equal(2451, LaneUnits.RaisedQueue(2451, lift: 0f));
    }

    [Fact]
    public void AFlyingUnitIsMarkedForTheShader()
    {
        Assert.Equal((0.02f, -1f, 1f, 0f), LaneUnits.Info(-0.02f, lanesTeam: false, flying: true, value: 0f));
        Assert.Equal((0.02f, 1f, 0f, 0f), LaneUnits.Info(0.02f, lanesTeam: true, flying: false, value: 0f));
    }

    [Fact]
    public void AUnitCarriesItsTypesValue()
    {
        var values = new Dictionary<string, float> { ["crab_unit_id"] = 2f };
        Assert.Equal(2f, LaneUnits.ValueOf(values, "crab_unit_id"));
        Assert.Equal(0f, LaneUnits.ValueOf(values, "hopper_unit_id"));
        Assert.Equal(2f, LaneUnits.Info(0.02f, lanesTeam: false, flying: false, value: 2f).Value);
    }

    [Fact]
    public void AUnitThatFallsIsHeardForTwoSecondsFromTheFrameItShowsDead()
    {
        var fallen = new LaneFallen();
        Assert.Null(fallen.Seen(7, dead: false, now: 10f));
        Assert.Equal(0f, fallen.Seen(7, dead: true, now: 10.5f));
        Assert.Equal(1.5f, fallen.Seen(7, dead: true, now: 12f));
        Assert.Null(fallen.Seen(7, dead: true, now: 12.6f));
    }

    // The game hands a gone unit's id to the next one.
    [Fact]
    public void AnIdTakenAgainFallsAgain()
    {
        var fallen = new LaneFallen();
        fallen.Seen(7, dead: true, now: 10f);
        Assert.Null(fallen.Seen(7, dead: false, now: 20f));
        Assert.Equal(0f, fallen.Seen(7, dead: true, now: 30f));
        fallen.Seen(8, dead: true, now: 30f);
        fallen.Keep(new HashSet<short> { 8 });
        Assert.Equal(0f, fallen.Seen(7, dead: true, now: 31f));
        Assert.Equal(1f, fallen.Seen(8, dead: true, now: 31f));
    }

    [Fact]
    public void AUnitMovesAsFarAsItWentSinceTheFrameBefore()
    {
        var moves = new LaneMoves();
        Assert.Equal((0f, 0f), moves.Seen(7, 0.5f, 0.5f, 0.1f));
        var (u, v) = moves.Seen(7, 0.52f, 0.49f, 0.1f);
        Assert.Equal(0.2f, u, 4);
        Assert.Equal(-0.1f, v, 4);
    }

    // The game hands a fallen unit's id to the next one, which appears somewhere else.
    [Fact]
    public void TheNextUnitWithAFallenUnitsIdStartsStill()
    {
        var moves = new LaneMoves();
        moves.Seen(7, 0.1f, 0.1f, 0.02f);
        moves.Fell(7);
        Assert.Equal((0f, 0f), moves.Seen(7, 0.9f, 0.8f, 0.02f));
        moves.Seen(8, 0.3f, 0.3f, 0.02f);
        moves.Keep(new HashSet<short> { 7 });
        Assert.Equal((0f, 0f), moves.Seen(8, 0.5f, 0.5f, 0.02f));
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
