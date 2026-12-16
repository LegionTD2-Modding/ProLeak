using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Curated;
using ProLeak.Core.Requests;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

[Collection("curated state")]
public class ChoiceCheckTests : IDisposable
{
    private readonly FakeRequestFacts _facts = new();

    public ChoiceCheckTests()
    {
        RequestFacts.Current = _facts;
        GameLookups.LocalPlayer = () => 3;
        _facts.Spells.AddRange(new[] { "titan_powerup_id", "hero_powerup_id", "transmute_powerup_id" });
        _facts.Subs["transmute_powerup_id"] = new List<string> { "transmute_into_gold_powerup_id", "transmute_into_mythium_powerup_id" };
        _facts.Masterminds.AddRange(new[] { "greed_mastermind_id", "cash_out_mastermind_id", "megamind_mastermind_id", "lock_in_mastermind_id" });
    }

    public void Dispose()
    {
        RequestFacts.Current = RequestFacts.Off;
        GameLookups.LocalPlayer = () => -1;
    }

    private static Dictionary<string, object?> Spell(string spell, bool sub) => new() { ["powerupType"] = spell, ["isSubpowerup"] = sub };

    private static Dictionary<string, object?> Mastermind(string variant) => new()
    {
        ["variant"] = variant, ["unitTypes"] = Array.Empty<string>(), ["excludedVariants"] = new[] { 4, 5 },
    };

    private static Dictionary<string, object?> SendMode(string decision) => new() { ["enabled"] = false, ["decision"] = decision };

    [Fact]
    public void SpellEditPassesForAnOfferedSpell()
    {
        var m = Spell("titan_powerup_id", false);
        Assert.Null(RequestEdits.Edit("ChoosePowerupMessage", m, "spell.choosing", ev => ev.SetString("spell", "hero_powerup_id")));
        Assert.Equal("hero_powerup_id", m["powerupType"]);
    }

    [Fact]
    public void SpellEditRefusesASpellNotOffered()
    {
        var e = RequestEdits.Edit("ChoosePowerupMessage", Spell("titan_powerup_id", false), "spell.choosing",
            ev => ev.SetString("spell", "divine_blessing_powerup_id"));
        Assert.Equal("spell.choosing: spell: divine_blessing_powerup_id is not offered", e!.Message);
    }

    [Fact]
    public void SubSpellEditStaysAmongItsSiblings()
    {
        var m = Spell("transmute_into_gold_powerup_id", true);
        Assert.Null(RequestEdits.Edit("ChoosePowerupMessage", m, "spell.choosing",
            ev => ev.SetString("spell", "transmute_into_mythium_powerup_id")));
        Assert.Equal("transmute_into_mythium_powerup_id", m["powerupType"]);
        var e = RequestEdits.Edit("ChoosePowerupMessage", Spell("transmute_into_gold_powerup_id", true), "spell.choosing",
            ev => ev.SetString("spell", "hero_powerup_id"));
        Assert.Equal("spell.choosing: spell: hero_powerup_id is not a second choice of the chosen spell", e!.Message);
    }

    [Fact]
    public void MastermindEditSetsTheVariantAndClearsTheExtras()
    {
        var m = Mastermind("Megamind");
        Assert.Null(RequestEdits.Edit("ChooseMastermindVariantMessage", m, "mastermind.choosing",
            ev => ev.SetString("mastermind", "cash_out_mastermind_id")));
        Assert.Equal("CashOut", m["variant"]);
        Assert.Empty((int[])m["excludedVariants"]!);
        Assert.Empty((string[])m["unitTypes"]!);
    }

    [Fact]
    public void MastermindEditRefusesWhatIsNotOfferedAndPlaystylesWithChoicesOfTheirOwn()
    {
        Assert.Equal("mastermind.choosing: mastermind: yolo_mastermind_id is not offered",
            RequestEdits.Edit("ChooseMastermindVariantMessage", Mastermind("Greed"), "mastermind.choosing",
                ev => ev.SetString("mastermind", "yolo_mastermind_id"))!.Message);
        Assert.Equal("mastermind.choosing: mastermind: megamind_mastermind_id carries choices made in its own window",
            RequestEdits.Edit("ChooseMastermindVariantMessage", Mastermind("Greed"), "mastermind.choosing",
                ev => ev.SetString("mastermind", "megamind_mastermind_id"))!.Message);
        Assert.Equal("mastermind.choosing: mastermind: a lock-in pick names its fighters and stays as clicked",
            RequestEdits.Edit("ChooseMastermindVariantMessage", Mastermind("LockIn"), "mastermind.choosing",
                ev => ev.SetString("mastermind", "greed_mastermind_id"))!.Message);
    }

    [Fact]
    public void MastermindWriterRoundTrips()
    {
        var names = new[]
        {
            "LockIn", "Greed", "Redraw", "Yolo", "Chaos", "Hybrid", "Fiesta", "CashOut", "Castle", "Cartel", "Champion", "Kingsguard",
            "Scrapper", "Megamind", "Saboteur", "Stash", "Miner", "Aristocrat", "Moneylender", "Shepherd", "Evolution", "Swarm", "Ace",
        };
        foreach (var name in names) { Assert.Equal(name, GameIds.Pascal(GameIds.Snake(name))); }
        Assert.Equal("OnMyWay", GameIds.Pascal("on_my_way"));
    }

    [Fact]
    public void SendModeEditSetsTheDecision()
    {
        var m = SendMode("Save");
        Assert.Null(RequestEdits.Edit("RefreshAutosendEnabledMessage", m, "send_mode.changing", ev => ev.SetString("mode", "power")));
        Assert.Equal("Power", m["decision"]);
    }

    [Fact]
    public void SendModeEditRefusesNone()
    {
        var m = SendMode("Save");
        Assert.Equal("send_mode.changing: mode: none is not a send mode the HUD offers",
            RequestEdits.Edit("RefreshAutosendEnabledMessage", m, "send_mode.changing", ev => ev.SetString("mode", "none"))!.Message);
        Assert.Equal("Save", m["decision"]);
    }

    [Fact]
    public void ChoiceFieldsAreEditableAsTheDesignLists()
    {
        Assert.Equal(new[] { "spell" }, PlayerActionSpecs.SpellChoosing.Fields.Where(f => f.Editable).Select(f => f.Name));
        Assert.Equal(new[] { "mastermind" }, PlayerActionSpecs.MastermindChoosing.Fields.Where(f => f.Editable).Select(f => f.Name));
        Assert.Equal(new[] { "mode" }, PlayerActionSpecs.SendModeChanging.Fields.Where(f => f.Editable).Select(f => f.Name));
    }
}
