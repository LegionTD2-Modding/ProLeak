using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class BlurHoldTests
{
    [Fact]
    public void ThePausedGameKeepsTheBlurOff()
    {
        var blur = new BlurHold { Still = true };
        for (var i = 0; i < 10; i++) { Assert.True(blur.Next()); }
    }

    [Fact]
    public void TheBlurComesBackOnceTheGamePlaysAndTheCutPassed()
    {
        var blur = new BlurHold();
        Assert.False(blur.Next());
        blur.Hold(2);
        Assert.True(blur.Next());
        Assert.False(blur.Next());
        blur.Still = true;
        Assert.True(blur.Next());
        blur.Still = false;
        Assert.False(blur.Next());
    }

    [Fact]
    public void AJumpKeepsTheBlurOffWhileItLoadsAndAMomentAfter()
    {
        var blur = new BlurHold();
        blur.Jumping = true;
        // The units placed, then playing on at the fastest rate to the point.
        for (var i = 0; i < 30; i++) { Assert.True(blur.Next()); }
        blur.Jumping = false;
        for (var i = 0; i < BlurHold.AfterJump - 1; i++) { Assert.True(blur.Next()); }
        Assert.False(blur.Next());
        // Told again it is not jumping: nothing more held.
        blur.Jumping = false;
        Assert.False(blur.Next());
    }
}
