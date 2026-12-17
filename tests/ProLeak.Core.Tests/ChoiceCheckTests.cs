using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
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
        _facts.Fighters.AddRange(new[] { "proton_unit_id", "chloropixie_unit_id", "nekomata_unit_id" });
        _facts.SavedExclusions.AddRange(new[] { 3, 4 });
        // The HUD's statuses: Redraw locked (still rolls), Yolo banned by the mode, Chaos unavailable.
        foreach (var (id, status) in new[]
                 {
                     ("lock_in_mastermind_id", 0), ("greed_mastermind_id", 0), ("redraw_mastermind_id", 1), ("yolo_mastermind_id", 5),
                     ("chaos_mastermind_id", 2), ("cash_out_mastermind_id", 0), ("megamind_mastermind_id", 0),
                 })
        {
            _facts.Statuses[id] = status;
        }
        GameLookups.Playstyle = PlaystyleName;
        GameLookups.PlaystyleNumber = PlaystyleNumber;
    }

    public void Dispose()
    {
        RequestFacts.Current = RequestFacts.Off;
        GameLookups.LocalPlayer = () => -1;
        GameLookups.Playstyle = _ => "";
        GameLookups.PlaystyleNumber = _ => -1;
    }

    // The game's MastermindVariant names, numbered from 1 as the game numbers them.
    internal static readonly string[] Playstyles =
    {
        "LockIn", "Greed", "Redraw", "Yolo", "Chaos", "Hybrid", "Fiesta", "CashOut", "Castle", "Cartel", "Champion", "Kingsguard",
        "Scrapper", "Megamind", "Saboteur", "Stash", "Miner", "Aristocrat", "Moneylender", "Shepherd", "Evolution", "Swarm", "Ace",
    };

    internal static string PlaystyleName(int number) => number >= 1 && number <= Playstyles.Length ? Playstyles[number - 1] : "";

    internal static int PlaystyleNumber(string name) => Array.IndexOf(Playstyles, name) is var i && i >= 0 ? i + 1 : -1;

    private static Dictionary<string, object?> Spell(string spell, bool sub) => new() { ["powerupType"] = spell, ["isSubpowerup"] = sub };

    private static Dictionary<string, object?> Mastermind(string variant, string[]? fighters = null, int[]? excluded = null) => new()
    {
        ["variant"] = variant, ["unitTypes"] = fighters ?? Array.Empty<string>(), ["excludedVariants"] = excluded ?? Array.Empty<int>(),
    };

    private static EditRefusedException? EditMastermind(Dictionary<string, object?> m, Action<EventContext> edit) =>
        RequestEdits.Edit("ChooseMastermindVariantMessage", m, "mastermind.choosing", edit);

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
        var m = Mastermind("Megamind", excluded: new[] { 4, 5 });
        Assert.Null(EditMastermind(m, ev => ev.SetString("mastermind", "cash_out_mastermind_id")));
        Assert.Equal("CashOut", m["variant"]);
        Assert.Empty((int[])m["excludedVariants"]!);
        Assert.Empty((string[])m["unitTypes"]!);
    }

    [Fact]
    public void MastermindEditRefusesAPlaystyleNotOffered()
    {
        var m = Mastermind("Greed");
        Assert.Equal("mastermind.choosing: mastermind: yolo_mastermind_id is not offered",
            EditMastermind(m, ev => ev.SetString("mastermind", "yolo_mastermind_id"))!.Message);
        Assert.Equal("Greed", m["variant"]);
    }

    [Fact]
    public void MastermindEditToMegamindSendsTheSavedExclusions()
    {
        var m = Mastermind("Greed");
        Assert.Null(EditMastermind(m, ev => ev.SetString("mastermind", "megamind_mastermind_id")));
        Assert.Equal("Megamind", m["variant"]);
        Assert.Equal(new[] { 3, 4 }, (int[])m["excludedVariants"]!);
        Assert.Empty((string[])m["unitTypes"]!);
    }

    [Fact]
    public void MegamindDefaultIsWhatTheWindowKeepsOfTheSavedExclusions()
    {
        // Two that roll in saved order (Redraw, Greed; Cash Out is a third), then the banned Yolo.
        // Chaos is unavailable and goes.
        _facts.SavedExclusions.Clear();
        _facts.SavedExclusions.AddRange(new[] { 3, 4, 5, 2, 8 });
        var m = Mastermind("Greed");
        Assert.Null(EditMastermind(m, ev => ev.SetString("mastermind", "megamind_mastermind_id")));
        Assert.Equal(new[] { 3, 2, 4 }, (int[])m["excludedVariants"]!);
    }

    [Fact]
    public void MegamindExclusionEditPassesForTwoThatRollAndAnyTheModeBans()
    {
        var m = Mastermind("Megamind", excluded: new[] { 3 });
        Assert.Null(EditMastermind(m, ev => ev.SetStrings("excluded", new[] { "redraw_mastermind_id", "yolo_mastermind_id", "cash_out_mastermind_id" })));
        Assert.Equal(new[] { 3, 4, 8 }, (int[])m["excludedVariants"]!);
        Assert.Null(EditMastermind(m, ev => ev.SetStrings("excluded", Array.Empty<string>())));
        Assert.Empty((int[])m["excludedVariants"]!);
    }

    [Theory]
    [InlineData(new[] { "greed_mastermind_id", "cash_out_mastermind_id", "redraw_mastermind_id" }, "a Megamind pick leaves out at most 2 playstyles that can roll")]
    [InlineData(new[] { "chaos_mastermind_id" }, "chaos_mastermind_id is not in the Megamind window")]
    [InlineData(new[] { "ace_mastermind_id" }, "ace_mastermind_id is not in the Megamind window")]
    [InlineData(new[] { "megamind_mastermind_id" }, "megamind_mastermind_id is not a playstyle a Megamind pick can leave out")]
    [InlineData(new[] { "nope_mastermind_id" }, "nope_mastermind_id is not a playstyle a Megamind pick can leave out")]
    [InlineData(new[] { "greed_mastermind_id", "greed_mastermind_id" }, "greed_mastermind_id is left out twice")]
    public void MegamindExclusionEditRefusesWhatTheWindowCannotSave(string[] excluded, string reason)
    {
        var m = Mastermind("Megamind", excluded: new[] { 3 });
        Assert.Equal("mastermind.choosing: excluded: " + reason, EditMastermind(m, ev => ev.SetStrings("excluded", excluded))!.Message);
        Assert.Equal(new[] { 3 }, (int[])m["excludedVariants"]!);
    }

    [Fact]
    public void ExclusionsMakeAPickMegamind()
    {
        var m = Mastermind("LockIn", fighters: new[] { "proton_unit_id" });
        Assert.Null(EditMastermind(m, ev => ev.SetStrings("excluded", new[] { "greed_mastermind_id" })));
        Assert.Equal("Megamind", m["variant"]);
        Assert.Equal(new[] { 2 }, (int[])m["excludedVariants"]!);
        Assert.Empty((string[])m["unitTypes"]!);
    }

    [Fact]
    public void MastermindEditToLockInPicksARandomFighter()
    {
        var m = Mastermind("Greed");
        Assert.Null(EditMastermind(m, ev => ev.SetString("mastermind", "lock_in_mastermind_id")));
        Assert.Equal("LockIn", m["variant"]);
        Assert.Equal(new[] { "random" }, (string[])m["unitTypes"]!);
        Assert.Null(EditMastermind(m, ev => ev.SetStrings("fighters", new[] { "nekomata_unit_id" })));
        Assert.Equal(new[] { "nekomata_unit_id" }, (string[])m["unitTypes"]!);
    }

    [Fact]
    public void LockInEditLeavesForAnotherPlaystyleOnOffer()
    {
        var m = Mastermind("LockIn", fighters: new[] { "proton_unit_id" });
        Assert.Null(EditMastermind(m, ev => ev.SetString("mastermind", "greed_mastermind_id")));
        Assert.Equal("Greed", m["variant"]);
        Assert.Empty((string[])m["unitTypes"]!);
    }

    [Fact]
    public void LockInPromptIsAnsweredWithLockIn()
    {
        // While the server's Lock-in prompt is open, the HUD offers Lock-in alone.
        _facts.Masterminds.Clear();
        _facts.Masterminds.Add("lock_in_mastermind_id");
        var m = Mastermind("LockIn", fighters: new[] { "proton_unit_id" });
        Assert.Equal("mastermind.choosing: mastermind: greed_mastermind_id is not offered",
            EditMastermind(m, ev => ev.SetString("mastermind", "greed_mastermind_id"))!.Message);
        Assert.Null(EditMastermind(m, ev => ev.SetStrings("fighters", new[] { "chloropixie_unit_id" })));
        Assert.Equal(new[] { "chloropixie_unit_id" }, (string[])m["unitTypes"]!);
    }

    [Theory]
    [InlineData(1, new[] { "dragon_unit_id" }, "a Lock-in pick names one fighter from its window, or random")]
    [InlineData(1, new[] { "proton_unit_id", "nekomata_unit_id" }, "a Lock-in pick names one fighter from its window, or random")]
    [InlineData(1, new string[0], "a Lock-in pick names one fighter from its window, or random")]
    [InlineData(2, new[] { "random" }, "a Lock-in pick names 2 different fighters from its window")]
    [InlineData(2, new[] { "proton_unit_id" }, "a Lock-in pick names 2 different fighters from its window")]
    [InlineData(2, new[] { "proton_unit_id", "proton_unit_id" }, "a Lock-in pick names 2 different fighters from its window")]
    public void LockInFighterEditRefusesWhatItsWindowCannotSubmit(int picks, string[] fighters, string reason)
    {
        _facts.Picks = picks;
        var m = Mastermind("LockIn", fighters: new[] { "proton_unit_id", "nekomata_unit_id" }.Take(picks).ToArray());
        Assert.Equal("mastermind.choosing: fighters: " + reason, EditMastermind(m, ev => ev.SetStrings("fighters", fighters))!.Message);
    }

    [Fact]
    public void DoubleLockInTakesTwoDifferentFighters()
    {
        _facts.Picks = 2;
        var m = Mastermind("LockIn", fighters: new[] { "proton_unit_id", "nekomata_unit_id" });
        Assert.Null(EditMastermind(m, ev => ev.SetStrings("fighters", new[] { "chloropixie_unit_id", "proton_unit_id" })));
        Assert.Equal(new[] { "chloropixie_unit_id", "proton_unit_id" }, (string[])m["unitTypes"]!);
    }

    [Fact]
    public void FightersMakeAPickLockIn()
    {
        var m = Mastermind("Megamind", excluded: new[] { 3 });
        Assert.Null(EditMastermind(m, ev => ev.SetStrings("fighters", new[] { "proton_unit_id" })));
        Assert.Equal("LockIn", m["variant"]);
        Assert.Equal(new[] { "proton_unit_id" }, (string[])m["unitTypes"]!);
        Assert.Empty((int[])m["excludedVariants"]!);
    }

    [Fact]
    public void FightersMakeAPickADoubleLockIn()
    {
        // In the double Lock-in mode the window's Lock-in takes two fighters and has no random.
        _facts.Picks = 2;
        var m = Mastermind("Greed");
        Assert.Equal("mastermind.choosing: mastermind: a Lock-in pick names 2 different fighters from its window",
            EditMastermind(m, ev => ev.SetString("mastermind", "lock_in_mastermind_id"))!.Message);
        Assert.Null(EditMastermind(m, ev => ev.SetStrings("fighters", new[] { "proton_unit_id", "nekomata_unit_id" })));
        Assert.Equal("LockIn", m["variant"]);
        Assert.Equal(new[] { "proton_unit_id", "nekomata_unit_id" }, (string[])m["unitTypes"]!);
    }

    [Fact]
    public void NoFightersLeaveAPickAsItIs()
    {
        var m = Mastermind("Greed");
        Assert.Null(EditMastermind(m, ev => ev.SetStrings("fighters", Array.Empty<string>())));
        Assert.Equal("Greed", m["variant"]);
    }

    [Theory]
    [InlineData("greed_mastermind_id", 2)]
    [InlineData("cash_out_mastermind_id", 8)]
    [InlineData("megamind_mastermind_id", 14)]
    [InlineData("nope_mastermind_id", -1)]
    public void APlaystyleIdHasTheGamesNumber(string id, int number) => Assert.Equal(number, ChoiceChecks.Number(id));

    [Fact]
    public void MastermindWriterRoundTrips()
    {
        foreach (var name in Playstyles) { Assert.Equal(name, GameIds.Pascal(GameIds.Snake(name))); }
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
        Assert.Equal(new[] { "mastermind", "fighters", "excluded" },
            PlayerActionSpecs.MastermindChoosing.Fields.Where(f => f.Editable).Select(f => f.Name));
        Assert.Equal("mastermind", PlayerActionSpecs.MastermindChoosing.Fields.Single(f => f.Name == "excluded").Refers);
        Assert.Equal(new[] { "mode" }, PlayerActionSpecs.SendModeChanging.Fields.Where(f => f.Editable).Select(f => f.Name));
    }
}
