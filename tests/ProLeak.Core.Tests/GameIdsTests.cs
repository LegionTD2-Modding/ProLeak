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

    // The user's own game (26.11b, a mastermind): the window's eleven offers, the six picked, then one reroll.
    private const string Offered = "seedling_unit_id,peewee_unit_id,angler_unit_id,ranger_unit_id,pirate_skeleton_unit_id,infiltrator_unit_id,dwarf_banker_unit_id,crab_warlock_unit_id,grarl_unit_id,lord_of_death_unit_id,mr_brewpot_unit_id";
    private const string Picked = "seedling_unit_id,peewee_unit_id,angler_unit_id,ranger_unit_id,grarl_unit_id,lord_of_death_unit_id";
    private const string Rerolled = "seedling_unit_id,peewee_unit_id,angler_unit_id,ranger_unit_id,grarl_unit_id,priestess_of_the_abyss_unit_id";

    [Fact]
    public void PickingFromTheOfferedFightersIsNoReroll() =>
        Assert.Equal(0, GameIds.Rerolls(new[] { "", Offered, Picked }));

    [Fact]
    public void ARollThatBringsInAFighterIsAReroll() =>
        Assert.Equal(1, GameIds.Rerolls(new[] { "", Offered, Picked, Rerolled }));

    [Fact]
    public void EveryRerollCounts() =>
        Assert.Equal(2, GameIds.Rerolls(new[] { Picked, Rerolled, Picked }));

    [Fact]
    public void TheSameFightersInAnotherOrderAreNoReroll() =>
        Assert.Equal(0, GameIds.Rerolls(new[] { "a_unit_id,b_unit_id", "b_unit_id,a_unit_id" }));

    [Fact]
    public void AnEmptyRollBetweenTwoIsSkipped() =>
        Assert.Equal(1, GameIds.Rerolls(new[] { Picked, "", Rerolled }));

    [Fact]
    public void AFixedRollIsNeverRerolled() =>
        Assert.Equal(0, GameIds.Rerolls(new[] { "", Picked, Picked }));
}
