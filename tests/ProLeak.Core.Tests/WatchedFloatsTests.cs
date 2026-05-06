using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class WatchedFloatsTests
{
    [Fact]
    public void ASpectatorSeesNoGoldHealingOrDamageNumbers()
    {
        var floats = new WatchedFloats();
        Assert.False(floats.Shows("CreateBountyText", spectator: true));
        Assert.False(floats.Shows("CreateHealText", spectator: true));
        Assert.False(floats.Shows("CreateDamageText", spectator: true));
    }

    [Fact]
    public void APlayerSeesThemAndASpectatorSeesTheOtherTexts()
    {
        var floats = new WatchedFloats();
        Assert.True(floats.Shows("CreateBountyText", spectator: false));
        Assert.True(floats.Shows("CreateManaText", spectator: true));
        Assert.True(floats.Shows("CreateBuffText", spectator: true));
    }

    [Fact]
    public void TheNumbersCommandShowsThemAndHidesThemAgain()
    {
        var floats = new WatchedFloats();
        Assert.True(floats.Toggle());
        Assert.True(floats.Shows("CreateDamageText", spectator: true));
        Assert.False(floats.Toggle());
        Assert.False(floats.Shows("CreateDamageText", spectator: true));
    }
}
