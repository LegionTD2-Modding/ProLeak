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
    public void AnEvenMatchIsAGreyZeroWithoutASign()
    {
        Assert.Equal("0%", TypeEdges.Attack(1f).Text);
        Assert.Equal("#a0a0a0", TypeEdges.Defense(1f).Color);
    }

    [Fact]
    public void EachStopHasItsOwnColourAndPercentsBetweenMixThem()
    {
        Assert.Equal("#1a9850", TypeEdges.Shade(25));
        Assert.Equal("#1a9850", TypeEdges.Shade(40));
        Assert.Equal("#d73027", TypeEdges.Shade(-25));
        Assert.Equal("#d73027", TypeEdges.Shade(-60));
        Assert.Equal("#a1c9aa", TypeEdges.Shade(5));
        Assert.Equal("#d98b82", TypeEdges.Shade(-10));
        // Halfway from 15 (#69b582) to 5 (#a1c9aa).
        Assert.Equal("#85bf96", TypeEdges.Shade(10));
        Assert.Equal("#d73027", TypeEdges.Attack(0.75f).Color);
    }
}
