using System.Collections.Generic;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class LegionSpellsTests
{
    private static readonly IReadOnlyList<FighterSpell> Table = new[]
    {
        new FighterSpell("hero_powerup_id", "hero_ability_id", new[] { "heroism_aura_ability_id" }, "hero_buff_id"),
        new FighterSpell("guardian_angel_powerup_id", "guardian_angel_ability_id", new string[0], "guardian_angel_buff_id"),
        new FighterSpell("titan_powerup_id", "titan_ability_id", new[] { "titan_aura_ability_id" }, ""),
    };

    private static (IReadOnlyCollection<string> Abilities, IReadOnlyCollection<string> Buffs) Unit(string[] abilities, params string[] buffs) => (abilities, buffs);

    [Fact]
    public void AFighterCarriesTheSpellsWhoseMarksOrBuffItHasInTheMapsOrder()
    {
        Assert.Equal(new[] { "hero_powerup_id", "guardian_angel_powerup_id" },
            LegionSpells.On(new[] { "sell_ability_id", "heroism_aura_ability_id" }, new[] { "guardian_angel_buff_id" }, Table));
        Assert.Empty(LegionSpells.On(new[] { "sell_ability_id" }, new[] { "slow_buff_id" }, Table));
    }

    // Superhero and Mini & Wumbo give every tower the ability that places a spell, until one is
    // placed: the tower itself carries no spell yet.
    [Fact]
    public void TheAbilityThatPlacesASpellIsNoSpellOnTheTower() =>
        Assert.Empty(LegionSpells.On(new[] { "hero_ability_id", "titan_ability_id" }, new string[0], Table));

    [Fact]
    public void APlayerHasTheSpellsTheyPickedThenThoseTheirUnitsCarryPlacedOrNot()
    {
        var units = new[]
        {
            Unit(new[] { "titan_ability_id" }),
            Unit(new string[0], "guardian_angel_buff_id"),
            Unit(new[] { "titan_ability_id" }),
        };
        Assert.Equal(new[] { "magician_powerup_id", "guardian_angel_powerup_id", "titan_powerup_id" },
            LegionSpells.Of(new[] { "magician_powerup_id", "", "magician_powerup_id" }, units, Table));
    }

    [Fact]
    public void APickedSpellPlacedOnAFighterCountsOnce() =>
        Assert.Equal(new[] { "hero_powerup_id" },
            LegionSpells.Of(new[] { "hero_powerup_id" }, new[] { Unit(new[] { "heroism_aura_ability_id" }) }, Table));
}

public class SpellPlaceTests
{
    [Fact]
    public void TheStripStandsInTheIconsTopRightCorner()
    {
        var place = SpellPlace.Of(1f, 1f, 0.4f, 1, 1f);
        Assert.Equal(0.4f, place.Side, 5);
        Assert.Equal(1f, place.Right, 5);
        Assert.Equal(0.6f, place.Bottom, 5);
    }

    [Fact]
    public void GrownItKeepsItsBottomLeftCornerAndReachesUpAndRight()
    {
        foreach (var count in new[] { 1, 2 })
        {
            var small = SpellPlace.Of(1f, 1f, 0.4f, count, 1f);
            var grown = SpellPlace.Of(1f, 1f, 0.4f, count, 2f);
            Assert.Equal(2f * small.Side, grown.Side, 5);
            // The same bottom left corner.
            Assert.Equal(small.Bottom, grown.Bottom, 5);
            Assert.Equal(small.Right - count * small.Side, grown.Right - count * grown.Side, 5);
            // Past the icon's top and right.
            Assert.True(grown.Bottom + grown.Side > 1f);
            Assert.True(grown.Right > 1f);
        }
    }
}
