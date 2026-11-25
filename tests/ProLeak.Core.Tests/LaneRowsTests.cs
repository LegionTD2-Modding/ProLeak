using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class LaneRowsTests
{
    [Fact]
    public void TheCardsAndTheSendsLieAsFarFromEitherEndOfTheLane()
    {
        // A lane from z 20 (its foot) to z 50 (its top).
        var cards = LaneRows.Cards(50f);
        var sends = LaneRows.Sends(20f);
        Assert.Equal(cards.Near - 50f, 20f - sends.Far, 4);
        Assert.Equal(LaneRows.CardDepth, cards.Far - cards.Near, 4);
        Assert.Equal(LaneRows.SendsDepth, sends.Far - sends.Near, 4);
    }

    [Fact]
    public void TheRowsStandCloseToTheLaneWithTheGuildEmblemGone()
    {
        // The guild emblem under the foot is hidden while watching: the sends start within a map unit of it.
        Assert.True(20f - LaneRows.Sends(20f).Far < 1f);
        Assert.True(LaneRows.Cards(50f).Near - 50f < 1f);
        Assert.True(LaneRows.Cards(50f).Near > 50f);
    }

    [Fact]
    public void WhatALaneReceivesLiesPastItsCards()
    {
        var cards = LaneRows.Cards(50f);
        var received = LaneRows.Received(50f);
        Assert.Equal(LaneRows.Gap, received.Near - cards.Far, 4);
        Assert.Equal(LaneRows.SendsDepth, received.Far - received.Near, 4);
    }

    private static Dictionary<string, object?> Icon(string image, int amount, bool queued) =>
        new() { ["image"] = image, ["amount"] = amount, ["queued"] = queued };

    private static string Shown(List<object?> icons) =>
        string.Join(" ", icons.OfType<Dictionary<string, object?>>().Select(i => $"{i["image"]}x{i["amount"]}{(i["queued"] is true ? "q" : "")}"));

    [Fact]
    public void APairsIconsAddUpByImageAndStayInOrder()
    {
        var a = new object?[] { Icon("Snail.png", 2, false), Icon("Kingup.png", 1, false), Icon("Imp.png", 1, true) };
        var b = new object?[] { Icon("Imp.png", 3, true), Icon("Snail.png", 1, false), Icon("Imp.png", 1, false) };
        Assert.Equal("Snail.pngx3 Kingup.pngx1 Imp.pngx4q Imp.pngx1", Shown(LaneRows.Merge(a.Concat(b))));
    }

    [Fact]
    public void AnIconWithoutAnImageIsLeftOut()
    {
        var icons = new object?[] { null, new Dictionary<string, object?> { ["amount"] = 2 }, Icon("Snail.png", 1, false) };
        Assert.Equal("Snail.pngx1", Shown(LaneRows.Merge(icons)));
        Assert.Empty(LaneRows.Merge(new object?[0]));
    }
}
