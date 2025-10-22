using System;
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

    [Theory]
    [InlineData(1, 6, 6)]          // set by the server
    [InlineData(1, 65535, 5)]      // not set yet: the game's own fallback
    [InlineData(1, 0, 5)]
    [InlineData(5, 65535, 2)]
    [InlineData(6, 65535, 1)]
    public void ThePlayerAttackedIsTheServersOrTheGamesFallback(int player, int set, int attacked) =>
        Assert.Equal(attacked, GameIds.Attacked(Convert.ToUInt16(player), Convert.ToUInt16(set)));

    [Theory]
    [InlineData(5, 65535, 1)]      // 1 sends to 5
    [InlineData(1, 65535, 6)]      // 6 sends to 1
    [InlineData(2, 3, 3)]
    public void ThePlayerAttackingIsTheServersOrTheInverseOfTheFallback(int player, int set, int attacker) =>
        Assert.Equal(attacker, GameIds.Attacker(Convert.ToUInt16(player), Convert.ToUInt16(set)));

    [Theory]
    [InlineData(false, 50f, 100f, true)]
    [InlineData(true, 50f, 100f, false)]       // the game marked it dead
    [InlineData(false, 0f, 100f, false)]       // no health left
    [InlineData(false, 0f, 0f, true)]          // a unit without health (a builder)
    public void AUnitIsAliveUntilTheGameMarksItDeadOrItsHealthRunsOut(bool dead, float hp, float maxHp, bool alive) =>
        Assert.Equal(alive, GameIds.Alive(dead, hp, maxHp));

    [Fact]
    public void ARealRemovalOfAFriendlyTowerIsASale() => Assert.True(GameIds.IsSale(tick: 1200, friendly: true));

    [Fact]
    public void ASnapshotResetIsNotASale() => Assert.False(GameIds.IsSale(tick: -1, friendly: true));

    [Fact]
    public void AnEnemyTowerLeavingViewIsNotASale() => Assert.False(GameIds.IsSale(tick: 1200, friendly: false));
}
