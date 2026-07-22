using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class TypeEdgesTests
{
    [Fact]
    public void AnAttackStrongAgainstTheWavesArmorIsAPlusAndAWeakOneAMinus()
    {
        Assert.Equal("+15%", TypeEdges.Attack(1.15f).Text);
        Assert.Equal("-20%", TypeEdges.Attack(0.8f).Text);
    }

    [Fact]
    public void AnArmorTheWaveHitsHardIsAMinusAndOneItHitsSoftAPlus()
    {
        Assert.Equal("-25%", TypeEdges.Defense(1.25f).Text);
        Assert.Equal("+15%", TypeEdges.Defense(0.85f).Text);
    }

    [Fact]
    public void AnEvenMatchIsAWhiteZeroWithoutASign()
    {
        Assert.Equal("0%", TypeEdges.Attack(1f).Text);
        Assert.Equal("#ffffff", TypeEdges.Defense(1f).Color);
    }

    [Fact]
    public void TheColourRunsFromRedThroughWhiteToGreenAtTwentyFivePercent()
    {
        Assert.Equal("#00ff00", TypeEdges.Shade(25));
        Assert.Equal("#00ff00", TypeEdges.Shade(40));
        Assert.Equal("#ff0000", TypeEdges.Shade(-25));
        Assert.Equal("#99ff99", TypeEdges.Shade(10));
        Assert.Equal("#ff9999", TypeEdges.Shade(-10));
        Assert.Equal("#ffffff", TypeEdges.Shade(0));
        Assert.Equal("#ff0000", TypeEdges.Attack(0.75f).Color);
    }
}
