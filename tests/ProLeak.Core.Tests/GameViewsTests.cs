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
}
