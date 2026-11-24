using System.Collections.Generic;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class StandInBookTests
{
    private sealed class Sync
    {
        public Sync(string type) => Type = type;

        public string Type { get; }
    }

    private static bool NoneHeld(short unit) => false;

    [Fact]
    public void AFighterOfTheLastFightStandsAsItsPlacedFighter()
    {
        var book = new StandInBook<Sync>();
        var slime = new Sync("slime_siren_unit_id");
        book.FightBegins();
        book.Fought(11, 8, slime);
        var stood = book.Stand(11, "p.a", NoneHeld);
        Assert.Equal("8", stood?.Placed.ToString());
        Assert.Same(slime, stood?.Sync);
        Assert.True(book.Stands(8));
        Assert.False(book.Stands(11));
    }

    [Fact]
    public void NoStandInForAnUnknownFighterOrAPlacedFighterTheClientHolds()
    {
        var book = new StandInBook<Sync>();
        book.Fought(11, 8, new Sync("slime_siren_unit_id"));
        Assert.Null(book.Stand(12, "p.a", NoneHeld));
        Assert.Null(book.Stand(11, "p.a", unit => unit == 8));
        Assert.False(book.Stands(8));
    }

    [Fact]
    public void TheFirstSyncOfAFightCountsAndANewFightForgetsTheLast()
    {
        var book = new StandInBook<Sync>();
        var first = new Sync("antler_unit_id");
        book.Fought(10, 9, first);
        book.Fought(10, 9, new Sync("later_unit_id"));
        Assert.Same(first, book.Stand(10, "p.a", NoneHeld)?.Sync);
        Assert.Equal(new short[] { 9 }, book.FightBegins());
        Assert.False(book.Stands(9));
        Assert.Null(book.Stand(10, "p.a", NoneHeld));
    }

    [Fact]
    public void AStandInGoesWhenItsLastOwnerLetsGo()
    {
        var book = new StandInBook<Sync>();
        book.Fought(10, 9, new Sync("antler_unit_id"));
        Assert.NotNull(book.Stand(10, "p.a", NoneHeld)?.Sync);
        // A second owner shares it: nothing more is sent.
        var shared = book.Stand(10, "p.b", NoneHeld);
        Assert.Equal("9", shared?.Placed.ToString());
        Assert.Null(shared?.Sync);
        Assert.False(book.Release(9, "p.a"));
        Assert.False(book.Release(9, "p.a"));
        Assert.True(book.Stands(9));
        Assert.True(book.Release(9, "p.b"));
        Assert.False(book.Stands(9));
        Assert.False(book.Release(9, "p.b"));
    }

    [Fact]
    public void OnlyStandInsAreNamed()
    {
        var book = new StandInBook<Sync>();
        book.Fought(10, 9, new Sync("antler_unit_id"));
        Assert.False(book.StandsAny(new short[] { 9, 10 }));
        book.Stand(10, "p.a", NoneHeld);
        Assert.True(book.StandsAny(new List<short> { 4, 9 }));
        Assert.False(book.StandsAny(new short[] { 10, -1 }));
        Assert.Equal(new short[] { 9 }, book.Reset());
        Assert.False(book.StandsAny(new short[] { 9 }));
    }

    [Fact]
    public void ASelfLinkOrANegativeIdIsNoFighter()
    {
        var book = new StandInBook<Sync>();
        book.Fought(7, 7, new Sync("x"));
        book.Fought(-1, 7, new Sync("x"));
        book.Fought(7, -1, new Sync("x"));
        Assert.Null(book.Stand(7, "p.a", NoneHeld));
        Assert.Null(book.Stand(-1, "p.a", NoneHeld));
    }
}
