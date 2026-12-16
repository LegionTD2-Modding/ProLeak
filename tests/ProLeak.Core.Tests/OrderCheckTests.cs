using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Curated;
using ProLeak.Core.Requests;
using Xunit;

namespace ProLeak.Core.Tests;

[Collection("curated state")]
public class OrderCheckTests : IDisposable
{
    private readonly FakeRequestFacts _facts = new();

    public OrderCheckTests()
    {
        RequestFacts.Current = _facts;
        GameLookups.LocalPlayer = () => 3;
        GameLookups.SpellOfAbility = a => a == "titan_ability_id" ? "titan_powerup_id" : null;
        foreach (var u in new[] { 7, 8, 9 })
        {
            _facts.Units[u] = (3, "fighter_unit_id");
            _facts.Abilities[u] = new List<string> { "sell_ability_id", "downgrade_ability_id", "titan_ability_id", "taunt_ability_id" };
            _facts.Sellable.Add(u);
            _facts.Downgradable.Add(u);
            _facts.SpellTargets.Add(u);
        }
        _facts.Units[20] = (2, "fighter_unit_id");
        _facts.Abilities[20] = new List<string> { "sell_ability_id" };
        _facts.Sellable.Add(20);
    }

    public void Dispose()
    {
        RequestFacts.Current = RequestFacts.Off;
        GameLookups.LocalPlayer = () => -1;
        GameLookups.SpellOfAbility = _ => null;
    }

    private static Dictionary<string, object?> Order(string order, string ability, params int[] units) => new()
    {
        ["tick"] = 1L, ["orderString"] = order, ["units"] = units.Select(u => Convert.ToInt16(u)).ToList(),
        ["target"] = Convert.ToInt16(-1), ["abilityType"] = ability,
    };

    private static int[] Units(Dictionary<string, object?> m) =>
        (m["units"] as System.Collections.IEnumerable)!.Cast<object>().Select(u => Convert.ToInt32(u)).ToArray();

    [Fact]
    public void SellEditPassesForOwnSellableUnits()
    {
        var m = Order("Sell", "sell_ability_id", 7);
        Assert.Null(RequestEdits.Edit("AbilityCommandMessage", m, "unit.selling", ev => ev.SetLongs("units", new long[] { 7, 8 })));
        Assert.Equal(new[] { 7, 8 }, Units(m));
    }

    [Fact]
    public void SellRefusesEmptyRepeatedForeignAndUnsellableUnits()
    {
        Assert.Equal("unit.selling: units: no units",
            RequestEdits.Edit("AbilityCommandMessage", Order("Sell", "sell_ability_id", 7), "unit.selling", ev => ev.SetLongs("units", Array.Empty<long>()))!.Message);
        Assert.Equal("unit.selling: units: unit 7 is named twice",
            RequestEdits.Edit("AbilityCommandMessage", Order("Sell", "sell_ability_id", 7), "unit.selling", ev => ev.SetLongs("units", new long[] { 7, 7 }))!.Message);
        Assert.Equal("unit.selling: units: unit 20 is not yours",
            RequestEdits.Edit("AbilityCommandMessage", Order("Sell", "sell_ability_id", 7), "unit.selling", ev => ev.SetLongs("units", new long[] { 20 }))!.Message);
        _facts.Sellable.Remove(8);
        var m = Order("Sell", "sell_ability_id", 7);
        Assert.Equal("unit.selling: units: unit 8 cannot be sold now",
            RequestEdits.Edit("AbilityCommandMessage", m, "unit.selling", ev => ev.SetLongs("units", new long[] { 8 }))!.Message);
        Assert.Equal(new[] { 7 }, Units(m));
    }

    [Fact]
    public void SellRefusesAUnitWithoutTheOrdersAbility()
    {
        _facts.Abilities[8] = new List<string> { "other_sell_ability_id" };
        Assert.Equal("unit.selling: units: unit 8 has no sell_ability_id",
            RequestEdits.Edit("AbilityCommandMessage", Order("Sell", "sell_ability_id", 7), "unit.selling", ev => ev.SetLongs("units", new long[] { 8 }))!.Message);
    }

    [Fact]
    public void DowngradeEditPassesAndRefusesWhatCannotDowngrade()
    {
        var m = Order("Cancel", "downgrade_ability_id", 7);
        Assert.Null(RequestEdits.Edit("AbilityCommandMessage", m, "unit.downgrading", ev => ev.SetLongs("units", new long[] { 9 })));
        Assert.Equal(new[] { 9 }, Units(m));
        _facts.Downgradable.Remove(8);
        Assert.Equal("unit.downgrading: units: unit 8 cannot be downgraded now",
            RequestEdits.Edit("AbilityCommandMessage", Order("Cancel", "downgrade_ability_id", 7), "unit.downgrading", ev => ev.SetLongs("units", new long[] { 8 }))!.Message);
    }

    [Fact]
    public void SpellPlacingEditMovesTheSpellToAnotherFighter()
    {
        var m = Order("Hero", "titan_ability_id", 7);
        Assert.Null(RequestEdits.Edit("AbilityCommandMessage", m, "spell.placing", ev => ev.SetLong("unit", 9)));
        Assert.Equal(new[] { 9 }, Units(m));
        _facts.SpellTargets.Remove(8);
        Assert.Equal("spell.placing: unit: unit 8 cannot take the spell",
            RequestEdits.Edit("AbilityCommandMessage", Order("Hero", "titan_ability_id", 7), "spell.placing", ev => ev.SetLong("unit", 8))!.Message);
        Assert.Equal("spell.placing: unit: unit 20 is not yours",
            RequestEdits.Edit("AbilityCommandMessage", Order("Hero", "titan_ability_id", 7), "spell.placing", ev => ev.SetLong("unit", 20))!.Message);
    }

    [Fact]
    public void AbilityUnitsCannotGrowBeyondTheClick()
    {
        var m = Order("Taunt", "taunt_ability_id", 7, 8);
        Assert.Null(RequestEdits.Edit("AbilityCommandMessage", m, "ability.using", ev => ev.SetLongs("units", new long[] { 8 })));
        Assert.Equal(new[] { 8 }, Units(m));
        Assert.Equal("ability.using: units: unit 9 was not ordered by the click",
            RequestEdits.Edit("AbilityCommandMessage", Order("Taunt", "taunt_ability_id", 7, 8), "ability.using", ev => ev.SetLongs("units", new long[] { 7, 9 }))!.Message);
    }

    [Fact]
    public void AMoveOrderNarrowsWithoutAnAbility()
    {
        var m = Order("Move", "", 7, 8);
        Assert.Null(RequestEdits.Edit("AbilityCommandMessage", m, "ability.using", ev => ev.SetLongs("units", new long[] { 7 })));
        Assert.Equal(new[] { 7 }, Units(m));
    }

    [Fact]
    public void OrderFieldsAreEditableAsTheDesignLists()
    {
        Assert.Equal(new[] { "units" }, PlayerActionSpecs.TowerSelling.Fields.Where(f => f.Editable).Select(f => f.Name));
        Assert.Equal(new[] { "units" }, PlayerActionSpecs.TowerDowngrading.Fields.Where(f => f.Editable).Select(f => f.Name));
        Assert.Equal(new[] { "unit" }, PlayerActionSpecs.SpellPlacing.Fields.Where(f => f.Editable).Select(f => f.Name));
        Assert.Equal(new[] { "units" }, PlayerActionSpecs.AbilityUsing.Fields.Where(f => f.Editable).Select(f => f.Name));
        Assert.DoesNotContain(PlayerActionSpecs.SpellUndoing.Fields, f => f.Editable);
    }
}
