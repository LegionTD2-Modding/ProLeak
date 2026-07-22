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
}
