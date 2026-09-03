using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class JumpBoardTests
{
    [Fact]
    public void OutsideAJumpTheGameDoesAllOfItOnItsOwn()
    {
        var jump = new JumpBoard();
        Assert.True(jump.SoundsPlay);
        Assert.True(jump.UnitsFadeIn);
        Assert.True(jump.GameMakesModels);
        Assert.True(jump.GameFilesTowers);
    }

    [Fact]
    public void AKeyframeJumpLeavesTheBoardToBeMadeOnceAndQuietly()
    {
        var jump = new JumpBoard();
        // The seek: quiet, no fades, the models still the game's until they are taken away.
        jump.Load(true);
        Assert.False(jump.SoundsPlay);
        Assert.False(jump.UnitsFadeIn);
        Assert.True(jump.GameMakesModels);
        // The models are taken away and the point's units sent: the game makes none and files none.
        jump.Clear();
        Assert.False(jump.GameMakesModels);
        Assert.False(jump.GameFilesTowers);
        // A share of the board made this frame: those models are made, their towers not filed.
        jump.Making = true;
        Assert.True(jump.GameMakesModels);
        Assert.False(jump.GameFilesTowers);
        jump.Making = false;
        Assert.False(jump.GameMakesModels);
        // Made: playing on to the point (still loading), units come as the game makes them, unfaded.
        jump.Made();
        Assert.True(jump.GameMakesModels);
        Assert.True(jump.GameFilesTowers);
        Assert.False(jump.SoundsPlay);
        Assert.False(jump.UnitsFadeIn);
        jump.Load(false);
        Assert.True(jump.SoundsPlay);
        Assert.True(jump.UnitsFadeIn);
    }

    [Fact]
    public void AJumpCutShortLeavesNothingBehindForTheNext()
    {
        var jump = new JumpBoard();
        jump.Load(true);
        jump.Clear();
        // Playback stopped before the board was made.
        jump.Load(false);
        Assert.True(jump.GameMakesModels);
        // A seek that plays ahead takes no model away: the game makes its own.
        jump.Load(true);
        Assert.True(jump.GameMakesModels);
        Assert.True(jump.GameFilesTowers);
    }
}
