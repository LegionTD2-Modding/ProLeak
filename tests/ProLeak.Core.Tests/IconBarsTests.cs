using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class IconBarsTests
{
    [Fact]
    public void ABarIsAsFullAsTheValueIsOfItsMost()
    {
        Assert.Equal(0.25, IconBars.Share(50, 200));
        Assert.Equal(1.0, IconBars.Share(250, 200));
        Assert.Equal(0.0, IconBars.Share(-5, 200));
    }

    [Fact]
    public void AUnitWithoutManaHasNoManaBar()
    {
        Assert.Null(IconBars.Share(0, 0));
        Assert.Null(IconBars.Share(double.NaN, 100));
    }

    [Fact]
    public void TheBarsFollowTheFighterWhileItIsOutElseItsTower()
    {
        Assert.Equal(42, IconBars.Follows(7, 42, fighterOut: true));
        Assert.Equal(7, IconBars.Follows(7, 42, fighterOut: false));
        Assert.Equal(7, IconBars.Follows(7, -1, fighterOut: true));
    }

    [Theory]
    [InlineData(75, "DisableManaRegen,FishermanTraining,ManaTransferOnUpgrade")]
    [InlineData(4, "ArmWithShuriken,Generator,ManaTransferOnBecomesFighter,ResetManaOnBecomesTower")]
    [InlineData(0, "SpiritOffering")]
    public void ManaCarriedFromWaveToWaveShowsItsBar(double mana, string orders)
    {
        Assert.True(IconBars.Progresses(mana, orders.Split(',')));
    }

    [Theory]
    [InlineData(25, "Acrobatics")]
    [InlineData(50, "Aegis,DisableManaRegen")]
    [InlineData(15, "Generator")]
    [InlineData(40, "")]
    public void ManaThatStartsEachWaveTheSameShowsNoBar(double mana, string orders)
    {
        Assert.False(IconBars.Progresses(mana, orders.Split(',')));
    }
}
