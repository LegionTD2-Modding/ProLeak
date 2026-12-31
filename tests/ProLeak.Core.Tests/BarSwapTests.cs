using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Text;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class BarSwapTests
{
    private static readonly string[] Bar = { "peewee_unit_id", "veteran_unit_id" };
    private static readonly string[] Pool = { "peewee_unit_id", "veteran_unit_id", "aps_unit_id", "aps_unit_id", "proton_unit_id" };

    private const string Saved = "{\"Towers\":[{\"T\":\"b\",\"X\":1.50,\"S\":[1,2]},{\"T\":\"a, \\\"]\",\"X\":2}],"
        + "\"Rolls\":[\"peewee_unit_id\",\"veteran_unit_id\"],\"LegionSpell\":null,\"HasChampion\":false,\"Gold\":250.0,\"Wave\":3}";

    [Fact]
    public void TheFightersOnTheBarAreNotOffered() =>
        Assert.Equal(new[] { "aps_unit_id", "proton_unit_id" }, BarSwap.Offered(Bar, Pool));

    [Fact]
    public void AnOfferedFighterTakesItsPlaceInTheSavedBuildAndTheRestIsKept()
    {
        var swap = new BarSwap();
        Assert.True(swap.Ask(2, "aps_unit_id", Bar, Pool));
        Assert.True(swap.Waiting);
        // The towers are listed newest first in a save, and in the order to build in a load.
        Assert.Equal("{\"Towers\":[{\"T\":\"a, \\\"]\",\"X\":2},{\"T\":\"b\",\"X\":1.50,\"S\":[1,2]}],"
            + "\"Rolls\":[\"peewee_unit_id\",\"aps_unit_id\"],\"LegionSpell\":null,\"HasChampion\":false,\"Gold\":250.0,\"Wave\":3}",
            swap.Answered(Saved));
        Assert.False(swap.Waiting);
    }

    [Theory]
    [InlineData(0, "aps_unit_id")]
    [InlineData(3, "aps_unit_id")]
    [InlineData(1, "veteran_unit_id")]
    [InlineData(1, "boss_unit_id")]
    public void APlaceOrFighterNotOfferedAsksNothing(int place, string unit)
    {
        var swap = new BarSwap();
        Assert.False(swap.Ask(place, unit, Bar, Pool));
        Assert.False(swap.Waiting);
    }

    [Fact]
    public void ASecondPickWaitsForTheFirstAnswer()
    {
        var swap = new BarSwap();
        Assert.True(swap.Ask(1, "aps_unit_id", Bar, Pool));
        Assert.False(swap.Ask(1, "proton_unit_id", Bar, Pool));
        Assert.Contains("\"Rolls\":[\"aps_unit_id\",\"veteran_unit_id\"]", swap.Answered(Saved));
        Assert.True(swap.Ask(1, "proton_unit_id", Bar, Pool));
    }

    [Fact]
    public void ASaveThePlayerAskedForIsNotAnswered() => Assert.Null(new BarSwap().Answered(Saved));

    [Fact]
    public void TheWaitEndsOnceItsTimeIsUpAndNotWhilePaused()
    {
        var swap = new BarSwap();
        Assert.False(swap.Wait(100, paused: false));
        swap.Ask(1, "aps_unit_id", Bar, Pool);
        Assert.False(swap.Wait(100, paused: true));
        Assert.False(swap.Wait(BarSwap.Patience - 1, paused: false));
        Assert.True(swap.Waiting);
        Assert.True(swap.Wait(1, paused: false));
        Assert.False(swap.Waiting);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{\"Towers\":[]}")]
    [InlineData("{\"Rolls\":[")]
    public void WhatIsNoBuildIsRefused(string saved) => Assert.Null(BarSwap.WithRolls(saved, Bar));

    [Fact]
    public void AnEmptyFieldStaysEmpty()
    {
        var build = BarSwap.WithRolls("{ \"Towers\" : [ ], \"Rolls\" : null }", Bar)!;
        var read = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(build));
        Assert.Empty(Assert.IsAssignableFrom<IEnumerable<object?>>(read["Towers"]));
        Assert.Equal(Bar, Assert.IsAssignableFrom<IEnumerable<object?>>(read["Rolls"]).Cast<string>());
    }

    [Theory]
    [InlineData("bar.units")]
    [InlineData("bar.tip")]
    [InlineData("bar.close")]
    [InlineData("tooltip.detailed")]
    public void OnlyProLeakSendsThePageItsMessages(string op)
    {
        Assert.Null(UiProtocol.CheckOutgoing("core", "{\"op\":\"" + op + "\",\"id\":\"core/bar\"}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"" + op + "\",\"id\":\"core/bar\"}"));
    }
}
