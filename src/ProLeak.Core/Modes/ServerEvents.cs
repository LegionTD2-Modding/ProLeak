using System.Collections.Generic;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;

namespace ProLeak.Core.Modes;

/// <summary>
/// The events a game mode's server scope receives, raised by the local server it runs. Their
/// handlers get server units and players (ids and slots), never the client's world objects; an
/// edit or a cancel needs <see cref="Capability.ServerModify"/>.
/// </summary>
public static class ServerEvents
{
    private static FieldSpec Int(string name, string doc, string refers = "", bool editable = false) =>
        new(name, FieldType.Integer, typeof(long), editable: editable, doc: doc, refers: refers);

    private static FieldSpec Text(string name, string doc) => new(name, FieldType.String, typeof(string), doc: doc);

    // JSON text, which a handler gets decoded.
    private static FieldSpec Json(string name, string doc) => new(name, FieldType.String, typeof(string), doc: doc, refers: "json");

    private static FieldSpec Share(string name, string doc) => new(name, FieldType.Float, typeof(double), doc: doc);

    private static EventSpec Post(string name, string doc, params FieldSpec[] fields) =>
        new(name, EventOrigin.Server, fields, cancellable: false, doc: doc, postOnly: true);

    private static EventSpec Pre(string name, string doc, bool cancellable, params FieldSpec[] fields) =>
        new(name, EventOrigin.Server, fields, cancellable, Capability.ServerModify, Capability.ServerModify, doc: doc);

    /// <summary>A registry of the server events, one for each match.</summary>
    public static EventRegistry Registry()
    {
        var r = new EventRegistry();
        foreach (var spec in Specs()) { r.Register(spec); }
        return r;
    }

    private static IEnumerable<EventSpec> Specs()
    {
        yield return Post("game.started", "The game started: the first build phase begins.");
        yield return Post("game.ended", "The game ended.",
            Text("won_side", "\"west\", \"east\", or empty when nobody won."), Text("reason", "Why it ended early, or empty."));
        yield return Post("game.tick", "Each step of the server, with the server clock.", Int("tick", "Server clock in milliseconds."));
        yield return Post("wave.started", "A wave starts coming down the lanes.", Int("wave", "Wave number."));
        yield return Post("wave.ended", "Every unit of a wave is gone.", Int("wave", "Wave number."));
        yield return Post("unit.spawned", "A unit came into the game.",
            Int("unit", "Unit id.", "unit"), Text("type", "Unit type."), Int("owner", "Owner slot (11 and 12 are the waves)."),
            Int("lane", "Lane it belongs to, or 0."));
        yield return Post("unit.died", "A unit died.", Int("unit", "Unit id.", "unit"), Int("killer", "Unit id of its killer.", "unit"));
        yield return Pre("unit.damaged", "A unit is about to take damage.", true,
            Int("unit", "Unit id of the target.", "unit"), Int("source", "Unit id of the attacker.", "unit"),
            new FieldSpec("damage", FieldType.Float, typeof(double), editable: true, doc: "Damage dealt."));
        yield return Pre("unit.attacking", "A unit starts attacking another.", true,
            Int("unit", "Unit id of the attacker.", "unit"), Int("target", "Unit id of its target.", "unit"));
        yield return Pre("player.income", "A player's income is about to be paid.", false,
            Int("player", "Player slot.", "player"), Int("amount", "Gold paid.", editable: true));
        yield return Post("gate.opened", "A corridor gate opened.",
            Text("side", "\"west\" or \"east\"."), Text("reason", "\"wave\" (its wave was through), \"mode\" (the mode opened it), \"broken\" or \"cleared\" (a -clearwest or -cleareast)."));
        yield return Post("gate.damaged", "A corridor gate with a life took a hit.",
            Text("side", "\"west\" or \"east\"."), Share("life", "Its life after the hit; 0 opens it."));
        yield return Post("lane.leaked", "A lane's fighters all fell while its wave still came: once a wave.", Int("lane", "Lane slot."), Int("wave", "Wave number."),
            Share("percent", "The share of the wave's bounty still walking, 0 to 100, as the game counts a leak."));
        yield return Post("wave.leaked", "A lane's wave walked past the end of its lane into the king's corridor, its fighters standing or not: once a wave.",
            Int("lane", "Lane slot."), Int("wave", "Wave number."), Int("unit", "Unit id of the first one past.", "unit"),
            Share("percent", "The share of the wave's bounty still walking, 0 to 100, as the game counts a leak."));
        yield return Post("mode.message", "The mode's own client-scope code sent its server a message (modes.tell).",
            Text("message", "The message's name."), Json("data", "Its data, sent as JSON text."), Int("sender", "The player who sent it.", "player"));
        yield return Post("unit.order_done", "A unit finished the mode's last order: a move reached its point, or an attack's target is gone.",
            Int("unit", "Unit id.", "unit"), Text("order", "\"move\" or \"attack\"."));
        yield return Post("unit.targeted", "A unit goes for or attacks another target than before, by its own AI or by an order.",
            Int("unit", "Unit id.", "unit"), Int("target", "Its target, None when it has none now.", "unit"));
        yield return Post("lane.cleared", "A lane's fighters killed the last of its wave without a leak: once a wave.", Int("lane", "Lane slot."), Int("wave", "Wave number."));
        yield return Post("wave.spawned", "The last unit of a lane's wave has spawned: once a wave and lane.", Int("lane", "Lane slot."), Int("wave", "Wave number."),
            Json("units", "The wave's unit ids on the lane, in spawn order."));
        yield return Post("lane.reset", "A lane's fighters stand at their towers again after a wave ended.", Int("lane", "Lane slot."));
        yield return Post("fighter.placed", "A player placed a fighter.", Int("unit", "The fighter's unit id: its live fighter in continuous play, else its tower.", "unit"),
            Int("tower", "The tower's unit id.", "unit"), Int("player", "Player slot."), Text("type", "Unit type."),
            Int("area", "Index of the build area in the lane's areas, or -1 for the lane itself."));
        yield return Post("fighter.upgraded", "A player upgraded a fighter.", Int("unit", "The fighter's unit id: its live fighter in continuous play, else its tower.", "unit"),
            Int("tower", "The tower's unit id.", "unit"), Int("player", "Player slot."), Text("type", "Unit type after the upgrade."),
            Text("from_type", "Unit type before the upgrade."));
        yield return Post("king.upgraded", "A player bought a king upgrade.", Int("player", "Player slot."), Text("side", "\"west\" or \"east\": the king upgraded."),
            Text("upgrade", "\"attack\", \"regen\" or \"spell\"."), Int("stacks", "The king's count of that upgrade, this one included."));
        yield return Post("mercenary.hired", "A player hired a mercenary.", Int("player", "Player slot."), Text("type", "Unit type."));
    }
}
