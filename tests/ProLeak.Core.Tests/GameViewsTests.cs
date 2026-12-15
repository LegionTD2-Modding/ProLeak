using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class GameViewsTests
{
    [Fact]
    public void AMenuOverTheGameLeavesTheGameGoingOn()
    {
        Assert.True(GameViews.GameGoesOn("game"));
        Assert.True(GameViews.GameGoesOn("options"));
        Assert.True(GameViews.GameGoesOn("codex"));
    }

    [Fact]
    public void AGameStartsThroughItsLoadingAndPregameViewsAndIsOverAtTheEndScreen()
    {
        Assert.True(GameViews.GameStarts("pregame"));
        Assert.True(GameViews.GameStarts("loading"));
        Assert.False(GameViews.GameStarts("game"));
        Assert.False(GameViews.GameOver("pregame"));
        Assert.False(GameViews.GameOver("game"));
        Assert.False(GameViews.GameOver(null));
        Assert.True(GameViews.GameOver("postgame"));
        Assert.True(GameViews.GameOver("launcher"));
    }

    [Fact]
    public void TheEndScreenAndTheMenusOutsideAGameMeanItIsLeft()
    {
        Assert.False(GameViews.GameGoesOn("postgame"));
        Assert.False(GameViews.GameGoesOn("launcher"));
        Assert.False(GameViews.GameGoesOn(null));
    }

    [Fact]
    public void TheLegionPickOpenedAgainDuringAGameLeavesItGoingOn()
    {
        var span = new GameViews.Span();
        Assert.False(span.Frame("loading"));
        Assert.False(span.Frame("pregame"));
        Assert.True(span.Frame("game"));
        // Shift+B in the Sandbox: the legion pick again, then back to the game.
        Assert.True(span.Frame("pregame"));
        Assert.True(span.Frame("mastermindvariants"));
        Assert.True(span.Frame("game"));
    }

    [Fact]
    public void TheEndScreenOrANewLoadingEndsTheGameTheLegionPickReopens()
    {
        var span = new GameViews.Span();
        span.Frame("game");
        Assert.False(span.Frame("postgame"));
        Assert.False(span.Frame("pregame"));
        span.Frame("game");
        Assert.False(span.Frame("loading"));
        Assert.False(span.Frame("pregame"));
        Assert.False(span.Frame("launcher"));
    }
}
