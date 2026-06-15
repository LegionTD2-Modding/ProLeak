using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class PaneOwnerTests
{
    [Fact]
    public void TheNearestPaneThatSeesItDrawsIt()
    {
        // A mark at the edge of the top-left quarter, also seen from the bottom-left one.
        Assert.Equal(1, PaneOwner.Of(new[] { (true, 900f), (true, 400f), (false, 100f), (false, 50f) }));
        Assert.Equal(0, PaneOwner.Of(new[] { (true, 400f), (true, 400f) }));
        Assert.Equal(-1, PaneOwner.Of(new[] { (false, 1f), (false, 2f) }));
    }

    [Fact]
    public void APluginsSplitFloatsTheHudsTextsOverEachPane()
    {
        Assert.True(PaneOwner.FloatsOverPanes(overview: false, panes: 2));
        Assert.True(PaneOwner.FloatsOverPanes(overview: true, panes: 4));
    }

    [Fact]
    public void OneCameraLeavesTheHudsTextsToTheHud()
    {
        Assert.False(PaneOwner.FloatsOverPanes(overview: false, panes: 0));
        Assert.False(PaneOwner.FloatsOverPanes(overview: false, panes: 1));
    }

    [Fact]
    public void ACameraChangeMadeWhileTheGameLoadsLastsIntoTheGame()
    {
        Assert.False(PaneOwner.UndoCamera(shown: false, view: "loading"));
        Assert.False(PaneOwner.UndoCamera(shown: true, view: "game"));
        Assert.True(PaneOwner.UndoCamera(shown: true, view: "postgame"));
    }

    [Fact]
    public void AMenuOverTheGameKeepsTheSplit()
    {
        Assert.True(PaneOwner.SplitHolds("game"));
        Assert.True(PaneOwner.SplitHolds("options"));
        Assert.True(PaneOwner.SplitHolds("codex"));
    }

    [Fact]
    public void LeavingTheGameEndsTheSplit()
    {
        Assert.False(PaneOwner.SplitHolds("postgame"));
        Assert.False(PaneOwner.SplitHolds("launcher"));
        Assert.False(PaneOwner.SplitHolds(null));
    }

    [Fact]
    public void AHeldButtonKeepsTheCameraInThePaneTheDragStartedIn()
    {
        Assert.False(PaneOwner.Follows(overAnotherPane: true, buttonHeld: true));
        Assert.True(PaneOwner.Follows(overAnotherPane: true, buttonHeld: false));
        Assert.False(PaneOwner.Follows(overAnotherPane: false, buttonHeld: false));
    }

    [Fact]
    public void RangeCirclesFloatOverEachPaneInAnySplit()
    {
        Assert.True(PaneOwner.CirclesOverPanes(overview: true, panes: 0));
        Assert.True(PaneOwner.CirclesOverPanes(overview: false, panes: 2));
        Assert.False(PaneOwner.CirclesOverPanes(overview: false, panes: 1));
    }
}
