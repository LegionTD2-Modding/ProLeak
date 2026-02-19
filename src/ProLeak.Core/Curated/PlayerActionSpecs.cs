using System;
using System.Collections.Generic;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.World;

namespace ProLeak.Core.Curated;

/// <summary>
/// What this player asks the server for (purchases, the mercenary send mode, signals, pings,
/// emotes) and what teammates' signals, pings and emotes look like when they arrive. Requests
/// are raised as the client sends them, after the game's own checks, so cancelling one keeps it
/// from being sent; that needs the actions capability, as for any outgoing message.
/// </summary>
public static class PlayerActionSpecs
{
    private static FieldSpec F(string name, FieldType type, Type clr, string doc) => CuratedFields.Field(name, type, clr, doc);

    // A request this client sends: cancelling it keeps it from the server.
    private static EventSpec Out(string name, string doc, params FieldSpec[] fields) =>
        new(name, EventOrigin.Curated, fields, cancellable: true, editCapability: Capability.Actions,
            cancelCapability: Capability.Actions, doc: doc);

    // Something that arrives for this client: cancelling it hides it here only.
    private static EventSpec In(string name, string doc, params FieldSpec[] fields) =>
        new(name, EventOrigin.Curated, fields, cancellable: true, doc: doc);

    private static FieldSpec Me() => F("player", FieldType.Integer, typeof(int), "This player.");
    private static FieldSpec Queued() => F("queued", FieldType.Bool, typeof(bool), "True when put in the queue (bought once affordable).");

    public static readonly EventSpec MercenaryBuying = Out("mercenary.buying", "This player hires a mercenary, or queues one.",
        Me(),
        F("type", FieldType.String, typeof(string), "Mercenary unit type."),
        F("builder", FieldType.Integer, typeof(int), "The unit it is hired from."),
        Queued(),
        F("from_queue", FieldType.Bool, typeof(bool), "True when the queue sends a mercenary queued earlier."));

    public static readonly EventSpec WorkerBuying = Out("worker.buying", "This player trains a worker, or queues one.",
        Me(),
        F("type", FieldType.String, typeof(string), "Worker unit type."),
        F("builder", FieldType.Integer, typeof(int), "The unit that trains it."),
        Queued());

    public static readonly EventSpec KingUpgrading = Out("king.upgrading", "This player buys a king upgrade, or queues one.",
        Me(),
        F("upgrade", FieldType.String, typeof(string), "\"attack\", \"regen\" or \"spell\"."),
        F("research", FieldType.String, typeof(string), "The game's id for the upgrade (a research id), for example king_attack_research_id."),
        F("level", FieldType.Integer, typeof(int), "Level after the purchase."),
        Queued());

    public static readonly EventSpec UpgradeBuying = Out("upgrade.buying", "This player buys an upgrade other than a king upgrade, such as Upgrade Supply.",
        Me(),
        F("research", FieldType.String, typeof(string), "The game's id for the upgrade (a research id), for example upgrade_supply_research_id."),
        F("level", FieldType.Integer, typeof(int), "Level after the purchase."));

    private static FieldSpec Units(string doc) => F("units", FieldType.List, typeof(IReadOnlyList<int>), doc);

    public static readonly EventSpec TowerSelling = Out("unit.selling", "This player sells placed fighters.",
        Me(), Units("The fighters sold."));

    public static readonly EventSpec TowerDowngrading = Out("unit.downgrading",
        "This player takes placed fighters back down their upgrade chain (the Downgrade button), for a refund of the last step.",
        Me(), Units("The fighters downgraded."));

    public static readonly EventSpec SpellPlacing = Out("spell.placing", "This player puts the chosen legion spell on a fighter.",
        Me(),
        F("spell", FieldType.String, typeof(string), "Legion spell id."),
        F("unit", FieldType.Integer, typeof(int), "The fighter."));

    public static readonly EventSpec SpellUndoing = Out("spell.undoing",
        "This player takes the legion spell back off its fighter (possible during the build phase it was placed in).",
        Me(),
        F("spell", FieldType.String, typeof(string), "Legion spell id."),
        F("unit", FieldType.Integer, typeof(int), "The fighter."));

    public static readonly EventSpec AbilityUsing = Out("ability.using",
        "This player orders units to use an ability other than selling, downgrading, or placing or undoing the legion spell.",
        Me(),
        F("order", FieldType.String, typeof(string), "The game's order name in snake case, for example search_for_treasure."),
        F("ability", FieldType.String, typeof(string), "Ability id."),
        Units("The units ordered."));

    public static readonly EventSpec RollRerolling = Out("roll.rerolling", "This player rerolls their fighter choices (Mastermind).",
        Me(),
        F("research", FieldType.String, typeof(string), "The game's id for the reroll (a research id)."),
        F("level", FieldType.Integer, typeof(int), "How many rerolls after this one."));

    public static readonly EventSpec SpellChoosing = Out("spell.choosing", "This player chooses a legion spell.",
        Me(),
        F("spell", FieldType.String, typeof(string), "Legion spell id."),
        F("sub_spell", FieldType.Bool, typeof(bool), "True for the second choice of a spell that offers one."));

    public static readonly EventSpec MastermindChoosing = Out("mastermind.choosing", "This player chooses a Mastermind playstyle.",
        Me(), F("mastermind", FieldType.String, typeof(string), "Playstyle id."));

    public static readonly EventSpec PurchaseCancelled = Out("purchase.cancelled",
        "This player takes a queued purchase back out of the queue, or cancels a worker in training.",
        Me(),
        F("kind", FieldType.String, typeof(string), "\"mercenary\", \"worker\" or \"king_upgrade\"."),
        F("type", FieldType.String, typeof(string), "Unit type, or \"\" for a king upgrade or a training cancel."),
        F("research", FieldType.String, typeof(string), "The game's id for a king upgrade (a research id), else \"\"."),
        F("builder", FieldType.Integer, typeof(int), "The unit the purchase was queued at."));

    public static readonly EventSpec PurchaseFailed = new("purchase.failed", EventOrigin.Curated, new[]
    {
        Me(),
        F("kind", FieldType.String, typeof(string), "\"fighter\", \"mercenary\", \"worker\", \"king_upgrade\" or \"upgrade\"."),
        F("type", FieldType.String, typeof(string), "Unit type, or \"\" for an upgrade."),
        F("research", FieldType.String, typeof(string), "The game's id for the upgrade (a research id), or \"\" for a unit."),
        F("reason", FieldType.String, typeof(string),
            "\"gold\", \"mythium\", \"food\", \"cooldown\", \"out_of_stock\", \"queue_full\", \"max_level\", \"already_researched\", \"already_built\", \"unit_type\", \"hp\", \"mana\" or \"invalid\"."),
    }, cancellable: false, postOnly: true, doc: "The game refused a purchase this player clicked, before sending anything.");

    public static readonly EventSpec SendModeChanging = Out("send_mode.changing", "This player switches the mercenary send mode.",
        Me(),
        F("mode", FieldType.String, typeof(string), "\"save\", \"income\" (auto mercs) or \"power\" (auto power)."));

    public static readonly EventSpec SendModeChanged = new("send_mode.changed", EventOrigin.Curated, new[]
    {
        F("player", FieldType.Integer, typeof(int), "The player."),
        F("mode", FieldType.String, typeof(string), "\"none\", \"save\", \"income\" or \"power\"."),
        F("preview", FieldType.List, typeof(IReadOnlyList<string>), "Mercenary types the mode will send."),
    }, cancellable: false, doc: "The server confirms a player's mercenary send mode.");

    private static FieldSpec[] SignalFields(string player) => new[]
    {
        F("player", FieldType.Integer, typeof(int), player),
        F("key", FieldType.String, typeof(string), "What it says, for example wants_to_hire, wants_to_hire_need_mythium or ping_player_gold."),
        F("type", FieldType.String, typeof(string), "Unit type it is about, or \"\"."),
        F("research", FieldType.String, typeof(string), "The game's id for the upgrade it is about (a research id), or \"\"."),
        F("amount", FieldType.Integer, typeof(int), "Gold or mythium still missing in a \"need\" signal, else 0."),
        F("args", FieldType.List, typeof(IReadOnlyList<string>), "The signal's raw arguments."),
    };

    public static readonly EventSpec SignalSending = Out("signal.sending",
        "This player signals teammates (right-click or Alt-click on a HUD element, such as a mercenary to hire).",
        SignalFields("This player."));

    public static readonly EventSpec SignalReceived = In("signal.received",
        "A signal arrives: a teammate's, or this player's own as the server echoes it back.", SignalFields("The player who signalled."));

    private static FieldSpec[] PingFields(string player) => new[]
    {
        F("player", FieldType.Integer, typeof(int), player),
        F("kind", FieldType.String, typeof(string),
            "\"regular\", \"on_my_way\", \"target\", \"warning\", \"question\", \"help\", \"regular_ground\", \"checkmark\", \"reached_king\" or \"leaked_them\"."),
        F("x", FieldType.Float, typeof(float), "Map x."),
        F("z", FieldType.Float, typeof(float), "Map z."),
    };

    public static readonly EventSpec PingSending = Out("ping.sending", "This player pings the map.", PingFields("This player."));
    public static readonly EventSpec PingReceived = In("ping.received", "A player's map ping arrives.", PingFields("The player who pinged."));

    public static readonly EventSpec EmoteSending = Out("emote.sending", "This player plays an emote.",
        Me(), F("emote", FieldType.Integer, typeof(int), "Emote slot."));

    public static readonly EventSpec EmoteReceived = In("emote.received", "A player's emote arrives.",
        F("player", FieldType.Integer, typeof(int), "The player."), F("emote", FieldType.Integer, typeof(int), "Emote slot."));

    public static readonly IReadOnlyList<EventSpec> All = new[]
    {
        MercenaryBuying, WorkerBuying, KingUpgrading, UpgradeBuying, PurchaseCancelled, PurchaseFailed,
        TowerSelling, TowerDowngrading, SpellPlacing, SpellUndoing, AbilityUsing, RollRerolling, SpellChoosing, MastermindChoosing,
        SendModeChanging, SendModeChanged, SignalSending, SignalReceived, PingSending, PingReceived, EmoteSending, EmoteReceived,
    };

    /// <summary>The purchase.failed reason for the game's ActionRequirement name.</summary>
    public static string FailureReason(string requirement) => requirement switch
    {
        "NeedGold" => "gold",
        "NeedMythium" => "mythium",
        "NeedFood" => "food",
        "NeedUnitType" => "unit_type",
        "NeedHp" => "hp",
        "NeedMana" => "mana",
        "IsOnCooldown" => "cooldown",
        "IsOutOfStock" => "out_of_stock",
        "QueueIsFull" => "queue_full",
        "AlreadyMaxLevel" => "max_level",
        "AlreadyResearched" => "already_researched",
        "AlreadyBuilt" => "already_built",
        _ => "invalid",
    };

    /// <summary>The purchase.failed kind of a unit class (fighters fail when placed or upgraded).</summary>
    public static string UnitKind(string unitClass) => unitClass switch
    {
        "ai_attacker" => "mercenary",
        "ai_worker" => "worker",
        _ => "fighter",
    };

    /// <summary>The purchase.failed kind of an upgrade (a research in the game's data).</summary>
    public static string UpgradeKind(string research) => IsKing(research) ? "king_upgrade" : "upgrade";

    // ---- mappings ---------------------------------------------------------------------------

    private static readonly IReadOnlyDictionary<string, object?> NoConstants = new Dictionary<string, object?>();
    private static readonly Func<IEventPayload, object?> LocalPlayer = _ => GameLookups.LocalPlayer();

    private static IReadOnlyDictionary<string, string> M(params (string Field, string Source)[] pairs)
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (f, s) in pairs) { d[f] = s; }
        return d;
    }

    private static IReadOnlyDictionary<string, object?> C(params (string Field, object? Value)[] pairs)
    {
        var d = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (f, v) in pairs) { d[f] = v; }
        return d;
    }

    private static IReadOnlyDictionary<string, Func<IEventPayload, object?>> D(params (string Field, Func<IEventPayload, object?> Get)[] pairs)
    {
        var d = new Dictionary<string, Func<IEventPayload, object?>>(StringComparer.Ordinal);
        foreach (var (f, g) in pairs) { d[f] = g; }
        return d;
    }

    private static string Text(IEventPayload m, string field) => m.Get(field)?.ToString() ?? "";

    private static bool IsKing(string research) => research.StartsWith("king_", StringComparison.Ordinal);

    private static bool IsReroll(string research) => research.IndexOf("reroll", StringComparison.Ordinal) >= 0;

    private static string Order(IEventPayload m) => Text(m, "orderString");

    // A spell goes on a fighter through its own ability: order Hero for some spells, the spell's
    // own order (Pulverizer, Titan, ...) for others.
    private static bool PlacesSpell(IEventPayload m) =>
        Order(m) == "Hero" || GameLookups.SpellOfAbility(Text(m, "abilityType")) != null;

    private static bool OwnOrder(IEventPayload m) =>
        Order(m) is "Sell" or "Cancel" or "UndoSpell" || PlacesSpell(m);

    private static object? FirstUnit(IEventPayload m) =>
        m.Get("units") is IEnumerable<object?> units ? System.Linq.Enumerable.FirstOrDefault(units) ?? -1 : -1;

    private static bool FromOther(IEventPayload m) =>
        m.Get("player") is { } p && Convert.ToInt32(p, System.Globalization.CultureInfo.InvariantCulture) != GameLookups.LocalPlayer();

    /// <summary>"attack" for king_attack_research_id; "" for anything else.</summary>
    public static string KingUpgradeOf(string research)
    {
        const string suffix = "_research_id";
        if (!IsKing(research) || !research.EndsWith(suffix, StringComparison.Ordinal)) { return ""; }
        return research.Substring(5, research.Length - 5 - suffix.Length);
    }

    private static bool Queue(IEventPayload m, string kind, bool cancel) =>
        Text(m, "queueActionType") == kind && Equals(m.Get("isCancel"), cancel);

    private static float Coord(IEventPayload m, string axis) =>
        m.Get("point") is IDictionary<string, object?> p && p.TryGetValue(axis, out var v) && v != null
            ? Convert.ToSingle(v, System.Globalization.CultureInfo.InvariantCulture) : 0f;

    private static readonly IReadOnlyDictionary<string, Func<IEventPayload, object?>> PingDerived = D(
        ("kind", m => GameIds.Snake(Text(m, "pingType"))), ("x", m => Coord(m, "x")), ("z", m => Coord(m, "z")));

    private static readonly string[] SendModes = { "none", "save", "income", "power" };

    private static IReadOnlyDictionary<string, Func<IEventPayload, object?>> SignalDerived(Func<IEventPayload, object?> player) => D(
        ("player", player),
        ("key", m => Signal.Parse(m.Get("message"))?.Key ?? ""),
        ("type", m => Signal.Parse(m.Get("message"))?.UnitType ?? ""),
        ("research", m => Signal.Parse(m.Get("message"))?.Research ?? ""),
        ("amount", m => Signal.Parse(m.Get("message"))?.Amount ?? 0),
        ("args", m =>
        {
            object? args = Signal.Parse(m.Get("message"))?.Args;
            return args ?? Array.Empty<string>();
        }));

    public static readonly IReadOnlyList<CuratedMapping> Mappings = new[]
    {
        new CuratedMapping("mercenary.buying", "HireMessage", M(("type", "unitType"), ("builder", "builder"), ("from_queue", "sentFromQueue")),
            C(("queued", false)), D(("player", LocalPlayer))),
        new CuratedMapping("mercenary.buying", "QueueActionMessage", M(("type", "id"), ("builder", "sourceUnit")),
            C(("queued", true), ("from_queue", false)), D(("player", LocalPlayer)), m => Queue(m, "QueueMercenary", false)),
        new CuratedMapping("worker.buying", "TrainMessage", M(("type", "unitType"), ("builder", "builder")),
            C(("queued", false)), D(("player", LocalPlayer))),
        new CuratedMapping("worker.buying", "QueueActionMessage", M(("type", "id"), ("builder", "sourceUnit")),
            C(("queued", true)), D(("player", LocalPlayer)), m => Queue(m, "QueueWorker", false)),
        new CuratedMapping("king.upgrading", "ResearchMessage", M(("research", "researchType"), ("level", "level")),
            C(("queued", false)), D(("player", LocalPlayer), ("upgrade", m => KingUpgradeOf(Text(m, "researchType")))),
            m => IsKing(Text(m, "researchType"))),
        new CuratedMapping("king.upgrading", "QueueActionMessage", M(("research", "id")),
            C(("queued", true)), D(("player", LocalPlayer), ("upgrade", m => KingUpgradeOf(Text(m, "id"))),
                ("level", m => GameLookups.NextLevel(Text(m, "id")))),
            m => Queue(m, "QueueKingUpgrade", false)),
        new CuratedMapping("upgrade.buying", "ResearchMessage", M(("research", "researchType"), ("level", "level")),
            NoConstants, D(("player", LocalPlayer)), m => !IsKing(Text(m, "researchType")) && !IsReroll(Text(m, "researchType"))),
        new CuratedMapping("roll.rerolling", "ResearchMessage", M(("research", "researchType"), ("level", "level")),
            NoConstants, D(("player", LocalPlayer)), m => IsReroll(Text(m, "researchType"))),
        new CuratedMapping("unit.selling", "AbilityCommandMessage", M(("units", "units")), NoConstants,
            D(("player", LocalPlayer)), m => Order(m) == "Sell"),
        new CuratedMapping("unit.downgrading", "AbilityCommandMessage", M(("units", "units")), NoConstants,
            D(("player", LocalPlayer)), m => Order(m) == "Cancel"),
        new CuratedMapping("spell.placing", "AbilityCommandMessage", M(), NoConstants,
            D(("player", LocalPlayer), ("spell", m => GameLookups.SpellOfAbility(Text(m, "abilityType")) ?? GameLookups.ChosenSpell()),
                ("unit", FirstUnit)),
            PlacesSpell),
        new CuratedMapping("spell.undoing", "AbilityCommandMessage", M(), NoConstants,
            D(("player", LocalPlayer), ("spell", _ => GameLookups.ChosenSpell()), ("unit", FirstUnit)),
            m => Order(m) == "UndoSpell"),
        new CuratedMapping("ability.using", "AbilityCommandMessage", M(("ability", "abilityType"), ("units", "units")), NoConstants,
            D(("player", LocalPlayer), ("order", m => GameIds.Snake(Order(m)))), m => !OwnOrder(m)),
        new CuratedMapping("spell.choosing", "ChoosePowerupMessage", M(("spell", "powerupType"), ("sub_spell", "isSubpowerup")),
            NoConstants, D(("player", LocalPlayer))),
        new CuratedMapping("mastermind.choosing", "ChooseMastermindVariantMessage", M(), NoConstants,
            D(("player", LocalPlayer), ("mastermind", m => GameIds.Mastermind(Text(m, "variant"))))),
        new CuratedMapping("purchase.cancelled", "QueueActionMessage", M(("builder", "sourceUnit")), NoConstants,
            D(("player", LocalPlayer),
                ("kind", m => Text(m, "queueActionType") switch { "QueueMercenary" => "mercenary", "QueueWorker" => "worker", _ => "king_upgrade" }),
                ("type", m => Text(m, "queueActionType") == "QueueKingUpgrade" ? "" : Text(m, "id")),
                ("research", m => Text(m, "queueActionType") == "QueueKingUpgrade" ? Text(m, "id") : "")),
            m => Equals(m.Get("isCancel"), true)),
        new CuratedMapping("purchase.cancelled", "CancelTrainMessage", M(("builder", "unit")),
            C(("kind", "worker"), ("type", ""), ("research", "")), D(("player", LocalPlayer))),
        new CuratedMapping("send_mode.changing", "RefreshAutosendEnabledMessage", M(), NoConstants,
            D(("player", LocalPlayer), ("mode", m => GameIds.Snake(Text(m, "decision"))))),
        new CuratedMapping("send_mode.changed", "RefreshAutoSendMercsMessage", M(("player", "player"), ("preview", "sendPreview")), NoConstants,
            D(("mode", m => m.Get("sendDecision") is int i && i >= 0 && i < SendModes.Length ? SendModes[i] : "none"))),
        new CuratedMapping("signal.sending", "SendGameChatMessage", M(), NoConstants, SignalDerived(LocalPlayer), m => Signal.IsSignal(m.Get("message"))),
        new CuratedMapping("signal.received", "UpdateChatTimelineMessage", M(), NoConstants, SignalDerived(m => m.Get("player")),
            m => Signal.IsSignal(m.Get("message"))),
        new CuratedMapping("ping.sending", "SendMapPingMessage", M(), NoConstants,
            D(("player", LocalPlayer), ("kind", PingDerived["kind"]), ("x", PingDerived["x"]), ("z", PingDerived["z"]))),
        new CuratedMapping("ping.received", "MapPingMessage", M(("player", "player")), NoConstants, PingDerived, FromOther),
        new CuratedMapping("emote.sending", "SendEmoteMessage", M(("emote", "emoteIndex")), NoConstants, D(("player", LocalPlayer))),
        new CuratedMapping("emote.received", "ReceiveEmoteMessage", M(("player", "player"), ("emote", "emoteIndex")), NoConstants),
    };
}
