using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class TypeEdgesTests
{
    [Fact]
    public void AnAttackStrongAgainstTheWavesArmorIsAGreenBonusWithoutASign()
    {
        var edge = TypeEdges.Attack(1.15f);
        Assert.Equal("15%", edge.Text);
        Assert.Equal(TypeEdges.Good, edge.Color);
        var weak = TypeEdges.Attack(0.8f);
        Assert.Equal("20%", weak.Text);
        Assert.Equal(TypeEdges.Bad, weak.Color);
    }

    [Fact]
    public void AnArmorTheWaveHitsHardIsARedWeaknessAndOneItHitsSoftAGreenBonus()
    {
        var hit = TypeEdges.Defense(1.25f);
        Assert.Equal("25%", hit.Text);
        Assert.Equal(TypeEdges.Bad, hit.Color);
        var resists = TypeEdges.Defense(0.85f);
        Assert.Equal("15%", resists.Text);
        Assert.Equal(TypeEdges.Good, resists.Color);
    }

    [Fact]
    public void AnEvenMatchWritesNothing()
    {
        Assert.Equal("", TypeEdges.Attack(1f).Text);
        Assert.Null(TypeEdges.Defense(1f).Color);
    }
}
