using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using Xunit;

namespace ProLeak.Core.Tests;

[Collection("curated state")]
public class PlayerActionTests : IDisposable
{
    public PlayerActionTests()
    {
        GameLookups.LocalPlayer = () => 3;
        GameLookups.NextLevel = r => r == "king_regen_research_id" ? 4 : 0;
        GameLookups.SpellOfAbility = a => a is "titan_ability_id" or "pulverizer_ability_id" ? a.Replace("_ability_id", "_powerup_id") : null;
        GameLookups.ChosenSpell = () => "pulverizer_powerup_id";
        GameLookups.ByDescription = d => d switch
        {
            "snail_description" => ("units", "snail_unit_id"),
            "king_attack_description" => ("researches", "king_attack_research_id"),
            _ => null,
        };
    }

    public void Dispose()
    {
        GameLookups.LocalPlayer = () => -1;
        GameLookups.NextLevel = _ => 0;
        GameLookups.SpellOfAbility = _ => null;
        GameLookups.ChosenSpell = () => "";
        GameLookups.ByDescription = _ => null;
    }

    // The events a message raises, with their fields, as the network taps would build them.
    private static Dictionary<string, MappedPayload> Raised(string message, Dictionary<string, object?> fields)
    {
        var payload = new DictionaryPayload(fields);
        return CuratedEvents.Mappings.Where(m => m.MessageName == message && m.Applies(payload))
            .ToDictionary(m => m.Event, m => m.Wrap(payload));
    }

    private static Dictionary<string, object?> Queue(string kind, string id, bool cancel) => new()
    {
        ["sourceUnit"] = Convert.ToInt16(4), ["queueActionType"] = kind, ["id"] = id, ["isCancel"] = cancel, ["forceSendMercenariesImmediately"] = false,
    };

    [Fact]
    public void HiringAMercenary()
    {
        var e = Raised("HireMessage", new() { ["tick"] = 1L, ["builder"] = Convert.ToInt16(4), ["unitType"] = "snail_unit_id", ["sentFromQueue"] = false });
        var p = Assert.Single(e).Value;
        Assert.Equal(("snail_unit_id", Convert.ToInt16(4), false, false, 3), (Assert.IsType<string>(p.Get("type")), Assert.IsType<short>(p.Get("builder")), Assert.IsType<bool>(p.Get("queued")), Assert.IsType<bool>(p.Get("from_queue")), Assert.IsType<int>(p.Get("player"))));
    }

    [Theory]
    [InlineData("QueueMercenary", "snail_unit_id", "mercenary.buying")]
    [InlineData("QueueWorker", "worker_unit_id", "worker.buying")]
    [InlineData("QueueKingUpgrade", "king_regen_research_id", "king.upgrading")]
    public void QueueingRaisesTheBuyOfItsKind(string kind, string id, string ev)
    {
        var e = Raised("QueueActionMessage", Queue(kind, id, cancel: false));
        Assert.Equal(new[] { ev }, e.Keys);
        Assert.True(Assert.IsType<bool>(e[ev].Get("queued")));
    }

    [Fact]
    public void AQueuedKingUpgradeNamesTheLevelItReaches()
    {
        var p = Raised("QueueActionMessage", Queue("QueueKingUpgrade", "king_regen_research_id", false))["king.upgrading"];
        Assert.Equal(("regen", 4), (Assert.IsType<string>(p.Get("upgrade")), Assert.IsType<int>(p.Get("level"))));
    }

    [Theory]
    [InlineData("QueueMercenary", "snail_unit_id", "mercenary", "snail_unit_id", "")]
    [InlineData("QueueKingUpgrade", "king_spell_research_id", "king_upgrade", "", "king_spell_research_id")]
    public void TakingAPurchaseOutOfTheQueueIsACancel(string kind, string id, string evKind, string type, string research)
    {
        var e = Raised("QueueActionMessage", Queue(kind, id, cancel: true));
        var p = Assert.Single(e, kv => kv.Key == "purchase.cancelled").Value;
        Assert.Single(e);
        Assert.Equal((evKind, type, research), (Assert.IsType<string>(p.Get("kind")), Assert.IsType<string>(p.Get("type")), Assert.IsType<string>(p.Get("research"))));
    }

    [Fact]
    public void KingResearchesAreKingUpgradesAndTheRestAreUpgrades()
    {
        var king = Raised("ResearchMessage", new() { ["tick"] = 1L, ["researchType"] = "king_attack_research_id", ["level"] = 2 });
        Assert.Equal(new[] { "king.upgrading" }, king.Keys);
        Assert.Equal("attack", king["king.upgrading"].Get("upgrade"));
        var supply = Raised("ResearchMessage", new() { ["tick"] = 1L, ["researchType"] = "upgrade_supply_research_id", ["level"] = 1 });
        Assert.Equal(new[] { "upgrade.buying" }, supply.Keys);
    }

    [Theory]
    [InlineData("Save", "save")]
    [InlineData("Income", "income")]
    [InlineData("Power", "power")]
    public void SwitchingTheSendMode(string decision, string mode) =>
        Assert.Equal(mode, Raised("RefreshAutosendEnabledMessage", new() { ["enabled"] = false, ["decision"] = decision })["send_mode.changing"].Get("mode"));

    [Fact]
    public void TheServerConfirmsASendMode()
    {
        var p = Raised("RefreshAutoSendMercsMessage", new() { ["player"] = Convert.ToUInt16(5), ["sendDecision"] = 3, ["sendPreview"] = new List<object?> { "snail_unit_id" } })["send_mode.changed"];
        Assert.Equal("power", p.Get("mode"));
    }

    [Fact]
    public void APingNamesItsKindAndPlace()
    {
        var point = new Dictionary<string, object?> { ["x"] = 12.5f, ["z"] = 80f };
        var p = Raised("MapPingMessage", new() { ["player"] = Convert.ToUInt16(2), ["pingType"] = "OnMyWay", ["point"] = point })["ping.received"];
        Assert.Equal(("on_my_way", 12.5f, 80f), (Assert.IsType<string>(p.Get("kind")), Assert.IsType<float>(p.Get("x")), Assert.IsType<float>(p.Get("z"))));
        Assert.Equal(2, Convert.ToInt32(p.Get("sender")));
    }

    private const string Wants = "{\"apexId\":\"wants_to_hire_need_mythium\",\"customStringDynamicOverrides\":[\"icons/snail.png\",\"|proper(snail_description)\",\"20\"]}";

    [Fact]
    public void ASignalIsNotChatAndChatIsNotASignal()
    {
        var signal = Raised("SendGameChatMessage", new() { ["message"] = Wants, ["allChat"] = false });
        Assert.Equal(new[] { "signal.sending" }, signal.Keys);
        var chat = Raised("SendGameChatMessage", new() { ["message"] = "{ hello }", ["allChat"] = false });
        Assert.Equal(new[] { "chat.send" }, chat.Keys);
    }

    [Fact]
    public void AChatMessageNamesItsSenderInAGameAndItsSendersNameInARoom()
    {
        var game = Raised("UpdateChatTimelineMessage", new() { ["message"] = "gl hf", ["player"] = 3, ["allChat"] = true, ["timestamp"] = 1L })["chat.received"];
        Assert.Equal((3, ""), (Assert.IsType<int>(game.Get("sender")), Assert.IsType<string>(game.Get("sender_name"))));
        var room = Raised("ChatRoomChatMessage", new() { ["message"] = "hi", ["displayName"] = "Kidev", ["timestamp"] = 1L })["chat.received"];
        Assert.Equal((-1, "Kidev"), (Assert.IsType<int>(room.Get("sender")), Assert.IsType<string>(room.Get("sender_name"))));
    }

    [Fact]
    public void ASignalNamesWhatItIsAboutAndWhatIsMissing()
    {
        var p = Raised("UpdateChatTimelineMessage", new() { ["message"] = Wants, ["player"] = 2, ["allChat"] = false, ["timestamp"] = 1L })["signal.received"];
        Assert.Equal(("wants_to_hire_need_mythium", "snail_unit_id", "", 20, 2),
            (Assert.IsType<string>(p.Get("key")), Assert.IsType<string>(p.Get("type")), Assert.IsType<string>(p.Get("research")), Assert.IsType<int>(p.Get("amount")), Assert.IsType<int>(p.Get("player"))));
    }

    [Fact]
    public void AResearchSignalNamesTheResearch()
    {
        var s = Signal.Parse("{\"apexId\":\"wants_to_research\",\"customStringDynamicOverrides\":[\"i.png\",\"|proper(king_attack_description)\",\"\"]}")!;
        Assert.Equal(("", "king_attack_research_id", 0), (s.UnitType, s.Research, s.Amount));
    }

    private static Dictionary<string, object?> Order(string order, string ability, params short[] units) => new()
    {
        ["tick"] = 1L, ["orderString"] = order, ["units"] = units.Cast<object?>().ToList(), ["abilityType"] = ability,
    };

    [Theory]
    [InlineData("Sell", "sell_ability_id", "unit.selling")]
    [InlineData("Cancel", "downgrade_ability_id", "unit.downgrading")]
    [InlineData("Hero", "titan_ability_id", "spell.placing")]
    [InlineData("Titan", "x_ability_id", "ability.using")]
    [InlineData("Pulverizer", "pulverizer_ability_id", "spell.placing")]
    [InlineData("UndoSpell", "undo_spell_ability_id", "spell.undoing")]
    public void EachAbilityOrderRaisesOneEvent(string order, string ability, string ev)
    {
        var e = Raised("AbilityCommandMessage", Order(order, ability, 6, 7));
        Assert.Equal(new[] { ev }, e.Keys);
        Assert.Equal(3, e[ev].Get("player"));
    }

    [Fact]
    public void SellingAndDowngradingNameTheirTowers()
    {
        var p = Raised("AbilityCommandMessage", Order("Cancel", "downgrade_ability_id", 6, 7))["unit.downgrading"];
        Assert.Equal(new short[] { 6, 7 }, (Assert.IsAssignableFrom<IEnumerable<object?>>(p.Get("units"))).Cast<short>());
    }

    [Fact]
    public void PlacingASpellNamesTheSpellAndTheFighter()
    {
        var p = Raised("AbilityCommandMessage", Order("Hero", "titan_ability_id", 6))["spell.placing"];
        Assert.Equal(("titan_powerup_id", Convert.ToInt16(6)), (Assert.IsType<string>(p.Get("spell")), Assert.IsType<short>(p.Get("unit"))));
    }

    [Fact]
    public void ASpellWithItsOwnOrderIsStillAPlacement()
    {
        var p = Raised("AbilityCommandMessage", Order("Pulverizer", "pulverizer_ability_id", 8))["spell.placing"];
        Assert.Equal(("pulverizer_powerup_id", Convert.ToInt16(8)), (Assert.IsType<string>(p.Get("spell")), Assert.IsType<short>(p.Get("unit"))));
    }

    [Fact]
    public void UndoingASpellNamesTheChosenSpell()
    {
        var p = Raised("AbilityCommandMessage", Order("UndoSpell", "undo_spell_ability_id", 8))["spell.undoing"];
        Assert.Equal(("pulverizer_powerup_id", Convert.ToInt16(8)), (Assert.IsType<string>(p.Get("spell")), Assert.IsType<short>(p.Get("unit"))));
    }

    [Fact]
    public void WaveZeroIsNoWave()
    {
        ProLeak.Core.Curated.WaveChanges.Reset();
        Assert.Empty(Raised("SetWaveNumberMessage", new() { ["waveNumber"] = 0 }));
        Assert.Single(Raised("SetWaveNumberMessage", new() { ["waveNumber"] = 1 }));
    }

    [Fact]
    public void AnyOtherAbilityNamesItsOrder()
    {
        var p = Raised("AbilityCommandMessage", Order("SearchForTreasure", "treasure_ability_id", 6))["ability.using"];
        Assert.Equal(("search_for_treasure", "treasure_ability_id"), (Assert.IsType<string>(p.Get("order")), Assert.IsType<string>(p.Get("ability"))));
    }

    [Fact]
    public void ARerollIsItsOwnEvent()
    {
        var e = Raised("ResearchMessage", new() { ["tick"] = 1L, ["researchType"] = "reroll_research_id", ["level"] = 1 });
        Assert.Equal(new[] { "roll.rerolling" }, e.Keys);
    }

    [Fact]
    public void ChoosingASpellOrAPlaystyle()
    {
        var spell = Raised("ChoosePowerupMessage", new() { ["powerupType"] = "titan_powerup_id", ["isSubpowerup"] = false })["spell.choosing"];
        Assert.Equal("titan_powerup_id", spell.Get("spell"));
        var mm = Raised("ChooseMastermindVariantMessage", new() { ["variant"] = "LockIn" })["mastermind.choosing"];
        Assert.Equal("lock_in_mastermind_id", mm.Get("mastermind"));
    }

    [Fact]
    public void APlaystyleNamesItsFightersAndExclusions()
    {
        GameLookups.Playstyle = ChoiceCheckTests.PlaystyleName;
        try
        {
            var lockIn = Raised("ChooseMastermindVariantMessage",
                new() { ["variant"] = "LockIn", ["unitTypes"] = new[] { "proton_unit_id" }, ["excludedVariants"] = Array.Empty<int>() })["mastermind.choosing"];
            Assert.Equal(new[] { "proton_unit_id" }, lockIn.Get("fighters") as IEnumerable<string>);
            Assert.Empty((lockIn.Get("excluded") as IEnumerable<string>)!);
            var megamind = Raised("ChooseMastermindVariantMessage",
                new() { ["variant"] = "Megamind", ["unitTypes"] = Array.Empty<string>(), ["excludedVariants"] = new[] { 2, 8 } })["mastermind.choosing"];
            Assert.Equal(new[] { "greed_mastermind_id", "cash_out_mastermind_id" }, megamind.Get("excluded") as IEnumerable<string>);
        }
        finally
        {
            GameLookups.Playstyle = _ => "";
        }
    }

    [Fact]
    public void YourOwnPingComingBackIsNotReceived()
    {
        var point = new Dictionary<string, object?> { ["x"] = 1f, ["z"] = 2f };
        Assert.Empty(Raised("MapPingMessage", new() { ["player"] = Convert.ToUInt16(3), ["pingType"] = "Regular", ["point"] = point }));
        Assert.Single(Raised("MapPingMessage", new() { ["player"] = Convert.ToUInt16(2), ["pingType"] = "Regular", ["point"] = point }));
    }

    [Theory]
    [InlineData("NeedGold", "gold")]
    [InlineData("NeedMythium", "mythium")]
    [InlineData("QueueIsFull", "queue_full")]
    [InlineData("SomethingNew", "invalid")]
    public void AFailureNamesItsReason(string requirement, string reason) =>
        Assert.Equal(reason, PlayerActionSpecs.FailureReason(requirement));

    [Fact]
    public void AFailureNamesWhatWasBought()
    {
        Assert.Equal(("mercenary", "worker", "fighter"),
            (PlayerActionSpecs.UnitKind("ai_attacker"), PlayerActionSpecs.UnitKind("ai_worker"), PlayerActionSpecs.UnitKind("ai_fighter")));
        Assert.Equal(("king_upgrade", "upgrade"),
            (PlayerActionSpecs.UpgradeKind("king_spell_research_id"), PlayerActionSpecs.UpgradeKind("upgrade_supply_research_id")));
    }

    [Theory]
    [InlineData("gg")]
    [InlineData("{\"apexId\": ")]
    [InlineData("{\"text\":\"x\"}")]
    [InlineData(null)]
    public void OrdinaryTextIsNoSignal(string? text) => Assert.Null(Signal.Parse(text));
}
