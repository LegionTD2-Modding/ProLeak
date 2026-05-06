using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class WatchedFloatsTests
{
    [Fact]
    public void ASpectatorSeesNoGoldHealingOrDamageNumbers()
    {
        Assert.False(WatchedFloats.Shows("CreateBountyText", spectator: true));
        Assert.False(WatchedFloats.Shows("CreateHealText", spectator: true));
        Assert.False(WatchedFloats.Shows("CreateDamageText", spectator: true));
    }

    [Fact]
    public void APlayerSeesThemAndASpectatorSeesTheOtherTexts()
    {
        Assert.True(WatchedFloats.Shows("CreateBountyText", spectator: false));
        Assert.True(WatchedFloats.Shows("CreateManaText", spectator: true));
        Assert.True(WatchedFloats.Shows("CreateBuffText", spectator: true));
    }
}
