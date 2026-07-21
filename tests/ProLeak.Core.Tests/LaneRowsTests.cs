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
}
