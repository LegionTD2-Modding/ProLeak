using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class GameIdsTests
{
    [Theory]
    [InlineData("Greed", "greed_mastermind_id")]
    [InlineData("LockIn", "lock_in_mastermind_id")]
    [InlineData("CashOut", "cash_out_mastermind_id")]
    public void AChosenPlaystyleNamesItsDataEntity(string variant, string id) =>
        Assert.Equal(id, GameIds.Mastermind(variant));

    [Theory]
    [InlineData("None")]
    [InlineData("")]
    public void NoPlaystyleYetIsEmpty(string variant) => Assert.Equal("", GameIds.Mastermind(variant));

    [Fact]
    public void ARealRemovalOfAFriendlyTowerIsASale() => Assert.True(GameIds.IsSale(tick: 1200, friendly: true));

    [Fact]
    public void ASnapshotResetIsNotASale() => Assert.False(GameIds.IsSale(tick: -1, friendly: true));

    [Fact]
    public void AnEnemyTowerLeavingViewIsNotASale() => Assert.False(GameIds.IsSale(tick: 1200, friendly: false));
}
