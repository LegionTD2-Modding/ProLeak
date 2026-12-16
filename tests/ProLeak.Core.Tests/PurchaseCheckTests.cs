using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Requests;
using Xunit;

namespace ProLeak.Core.Tests;

/// <summary>Runs one request edit as a plugin's pre handler would, in a ranked game.</summary>
internal static class RequestEdits
{
    public static EditRefusedException? Edit(string message, Dictionary<string, object?> fields, string ev, Action<EventContext> edit) =>
        Raise(message, fields, ev, edit) switch
        {
            null => null,
            EditRefusedException refused => refused,
            var other => throw new Xunit.Sdk.XunitException($"expected a refusal, got {other.GetType().Name}: {other.Message}"),
        };

    /// <summary>Runs the edit and returns the event error it raised, if any.</summary>
    public static EventException? Raise(string message, Dictionary<string, object?> fields, string ev, Action<EventContext> edit)
    {
        var payload = new DictionaryPayload(fields);
        var map = CuratedEvents.Mappings.Single(m => m.MessageName == message && m.Event == ev && m.Applies(payload));
        var registry = new EventRegistry();
        foreach (var spec in CuratedEvents.Specs) { registry.Register(spec); }
        var conn = new FixedSource(ConnectionSnapshot.Menu);
        var machine = new ConnectionStateMachine();
        machine.OnWelcome("Normal", false, null);
        conn.Current = machine.Current;
        var faults = new FaultLog();
        var bus = new EventBus(registry, Gate.From(conn), faults, _ => 0);
        EventException? refused = null;
        bus.Subscribe(ev, Phase.Pre, new FnHandler("a", 0, e =>
        {
            try { edit(e); }
            catch (EventException x) { refused = x; }
        }));
        bus.Pre(ev, map.Wrap(payload), 1);
        Assert.Empty(faults.Items);
        return refused;
    }
}

[Collection("curated state")]
public class PurchaseCheckTests : IDisposable
{
    private readonly FakeRequestFacts _facts = new();

    public PurchaseCheckTests()
    {
        RequestFacts.Current = _facts;
        GameLookups.LocalPlayer = () => 3;
        _facts.Units[4] = (3, "king_unit_id");
        _facts.Units[5] = (3, "mercenary_shop_unit_id");
        _facts.Units[6] = (2, "king_unit_id");
        _facts.Sold[4] = new List<string> { "snail_unit_id", "imp_unit_id" };
        _facts.Sold[5] = new List<string> { "imp_unit_id" };
        _facts.Trained[4] = new List<string> { "worker_unit_id", "worker_x2_unit_id" };
        _facts.Offered.AddRange(new[] { "king_attack_research_id", "king_regen_research_id", "upgrade_supply_research_id" });
    }

    public void Dispose()
    {
        RequestFacts.Current = RequestFacts.Off;
        GameLookups.LocalPlayer = () => -1;
    }

    private static Dictionary<string, object?> Hire() => new()
    {
        ["tick"] = 1L, ["builder"] = Convert.ToInt16(4), ["unitType"] = "snail_unit_id", ["sentFromQueue"] = false,
    };

    private static Dictionary<string, object?> Train() => new()
    {
        ["tick"] = 1L, ["builder"] = Convert.ToInt16(4), ["unitType"] = "worker_unit_id",
    };

    private static Dictionary<string, object?> Queue(string kind, string id) => new()
    {
        ["sourceUnit"] = Convert.ToInt16(4), ["queueActionType"] = kind, ["id"] = id, ["isCancel"] = false,
        ["forceSendMercenariesImmediately"] = false,
    };

    private static Dictionary<string, object?> Research(string research) => new()
    {
        ["tick"] = 1L, ["researchType"] = research, ["level"] = 1,
    };

    [Fact]
    public void HireEditPassesInRanked()
    {
        var m = Hire();
        Assert.Null(RequestEdits.Edit("HireMessage", m, "mercenary.buying", ev => ev.SetString("type", "imp_unit_id")));
        Assert.Equal("imp_unit_id", m["unitType"]);
    }

    [Fact]
    public void HireRefusesATypeOutsideTheShop()
    {
        var m = Hire();
        var e = RequestEdits.Edit("HireMessage", m, "mercenary.buying", ev => ev.SetString("type", "kraken_unit_id"));
        Assert.Equal("mercenary.buying: type: kraken_unit_id is not in the shop of unit 4", e!.Message);
        Assert.Equal("snail_unit_id", m["unitType"]);
    }

    [Fact]
    public void HireRefusesABuilderThatIsNotYours()
    {
        var e = RequestEdits.Edit("HireMessage", Hire(), "mercenary.buying", ev => ev.SetLong("builder", 6));
        Assert.Equal("mercenary.buying: builder: unit 6 is not yours", e!.Message);
        e = RequestEdits.Edit("HireMessage", Hire(), "mercenary.buying", ev => ev.SetLong("builder", 77));
        Assert.Equal("mercenary.buying: builder: unit 77 is not yours", e!.Message);
    }

    [Fact]
    public void HireRefusesWhatTheGameCannotAfford()
    {
        _facts.UnitAffordance = (_, type) => type == "imp_unit_id" ? "NeedMythium" : "Ready";
        var e = RequestEdits.Edit("HireMessage", Hire(), "mercenary.buying", ev => ev.SetString("type", "imp_unit_id"));
        Assert.Equal("mercenary.buying: type: not affordable (NeedMythium)", e!.Message);
    }

    [Fact]
    public void LinkedFieldsRefuseTheFirstWriteThatBreaksThePair()
    {
        var m = Hire();
        var e = RequestEdits.Edit("HireMessage", m, "mercenary.buying", ev => ev.SetLong("builder", 5));
        Assert.Equal("mercenary.buying: builder: snail_unit_id is not in the shop of unit 5", e!.Message);
        Assert.Equal(Convert.ToInt16(4), m["builder"]);
        Assert.Null(RequestEdits.Edit("HireMessage", m, "mercenary.buying", ev =>
        {
            ev.SetString("type", "imp_unit_id");
            ev.SetLong("builder", 5);
        }));
        Assert.Equal<(object?, object?)>(("imp_unit_id", 5), (m["unitType"], m["builder"]));
    }

    [Fact]
    public void QueuedHireNeedsTheShopOnly()
    {
        _facts.UnitAffordance = (_, _) => "NeedGold";
        var m = Queue("QueueMercenary", "snail_unit_id");
        Assert.Null(RequestEdits.Edit("QueueActionMessage", m, "mercenary.buying", ev => ev.SetString("type", "imp_unit_id")));
        Assert.Equal("imp_unit_id", m["id"]);
        var e = RequestEdits.Edit("QueueActionMessage", Queue("QueueMercenary", "snail_unit_id"), "mercenary.buying",
            ev => ev.SetString("type", "kraken_unit_id"));
        Assert.Equal("mercenary.buying: type: kraken_unit_id is not in the shop of unit 4", e!.Message);
    }

    [Fact]
    public void TrainEditPassesAndRefusesAnUntrainedType()
    {
        var m = Train();
        Assert.Null(RequestEdits.Edit("TrainMessage", m, "worker.buying", ev => ev.SetString("type", "worker_x2_unit_id")));
        Assert.Equal("worker_x2_unit_id", m["unitType"]);
        var e = RequestEdits.Edit("TrainMessage", Train(), "worker.buying", ev => ev.SetString("type", "snail_unit_id"));
        Assert.Equal("worker.buying: type: unit 4 does not train snail_unit_id", e!.Message);
    }

    [Fact]
    public void QueuedWorkerNeedsTheGoldShortfall()
    {
        var e = RequestEdits.Edit("QueueActionMessage", Queue("QueueWorker", "worker_unit_id"), "worker.buying",
            ev => ev.SetString("type", "worker_x2_unit_id"));
        Assert.Equal("worker.buying: type: the client queues a worker only when gold is short (Ready)", e!.Message);
        _facts.UnitAffordance = (_, _) => "NeedGold";
        var m = Queue("QueueWorker", "worker_unit_id");
        Assert.Null(RequestEdits.Edit("QueueActionMessage", m, "worker.buying", ev => ev.SetString("type", "worker_x2_unit_id")));
        Assert.Equal("worker_x2_unit_id", m["id"]);
    }

    [Fact]
    public void KingUpgradeEditRewritesTheLevel()
    {
        _facts.Levels["king_regen_research_id"] = 3;
        (string, int)? asked = null;
        _facts.ResearchAffordance = (r, l) => { asked = (r, l); return "Ready"; };
        var m = Research("king_attack_research_id");
        Assert.Null(RequestEdits.Edit("ResearchMessage", m, "king.upgrading", ev => ev.SetString("research", "king_regen_research_id")));
        Assert.Equal<(object?, object?)>(("king_regen_research_id", 4), (m["researchType"], m["level"]));
        Assert.Equal(("king_regen_research_id", 4), asked);
    }

    [Fact]
    public void KingUpgradeRefusesAnotherKindOrWhatIsNotOffered()
    {
        var e = RequestEdits.Edit("ResearchMessage", Research("king_attack_research_id"), "king.upgrading",
            ev => ev.SetString("research", "upgrade_supply_research_id"));
        Assert.Equal("king.upgrading: research: upgrade_supply_research_id is not a king upgrade", e!.Message);
        e = RequestEdits.Edit("ResearchMessage", Research("king_attack_research_id"), "king.upgrading",
            ev => ev.SetString("research", "king_spell_research_id"));
        Assert.Equal("king.upgrading: research: king_spell_research_id is not offered", e!.Message);
        _facts.ResearchAffordance = (_, _) => "NeedGold";
        e = RequestEdits.Edit("ResearchMessage", Research("king_attack_research_id"), "king.upgrading",
            ev => ev.SetString("research", "king_regen_research_id"));
        Assert.Equal("king.upgrading: research: not affordable (NeedGold)", e!.Message);
    }

    [Fact]
    public void QueuedKingUpgradeOnlyWhileUnaffordable()
    {
        var e = RequestEdits.Edit("QueueActionMessage", Queue("QueueKingUpgrade", "king_attack_research_id"), "king.upgrading",
            ev => ev.SetString("research", "king_regen_research_id"));
        Assert.Equal("king.upgrading: research: the client queues an upgrade only while it cannot buy it (Ready)", e!.Message);
        _facts.ResearchAffordance = (_, _) => "NeedMythium";
        var m = Queue("QueueKingUpgrade", "king_attack_research_id");
        Assert.Null(RequestEdits.Edit("QueueActionMessage", m, "king.upgrading", ev => ev.SetString("research", "king_regen_research_id")));
        Assert.Equal("king_regen_research_id", m["id"]);
    }

    [Fact]
    public void UpgradeEditPassesAndRefusesKingAndRerollResearches()
    {
        _facts.Offered.Add("upgrade_stash_research_id");
        var m = Research("upgrade_supply_research_id");
        Assert.Null(RequestEdits.Edit("ResearchMessage", m, "upgrade.buying", ev => ev.SetString("research", "upgrade_stash_research_id")));
        Assert.Equal<(object?, object?)>(("upgrade_stash_research_id", 1), (m["researchType"], m["level"]));
        var e = RequestEdits.Edit("ResearchMessage", Research("upgrade_supply_research_id"), "upgrade.buying",
            ev => ev.SetString("research", "king_attack_research_id"));
        Assert.Equal("upgrade.buying: research: king_attack_research_id is not an upgrade other than a king upgrade or a reroll", e!.Message);
    }

    [Fact]
    public void ReadOnlyRequestFieldsStayReadOnly()
    {
        var spec = PlayerActionSpecs.MercenaryBuying;
        Assert.Equal(new[] { "type", "builder" }, spec.Fields.Where(f => f.Editable).Select(f => f.Name));
        Assert.Equal(Capability.Observe, spec.EditCapability);
        Assert.DoesNotContain(PlayerActionSpecs.RollRerolling.Fields, f => f.Editable);
    }
}
