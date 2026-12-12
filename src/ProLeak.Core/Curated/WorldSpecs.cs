using System.Collections.Generic;
using ProLeak.Core.Events;

namespace ProLeak.Core.Curated;

/// <summary>Events found by comparing one frame of the game world with the frame before.</summary>
public static class WorldSpecs
{
    private static FieldSpec F(string name, FieldType type, System.Type clr, string doc) => CuratedFields.Field(name, type, clr, doc);

    private static EventSpec E(string name, string doc, params FieldSpec[] fields) =>
        new(name, EventOrigin.Curated, fields, cancellable: false, doc: doc, postOnly: true);

    private static FieldSpec Player(string doc = "Player slot.") => F("player", FieldType.Integer, typeof(int), doc);

    public static readonly EventSpec WaveEnded = E("wave.ended", "The fight of a wave is over and the build phase begins.",
        F("wave", FieldType.Integer, typeof(int), "The wave that ended."));

    public static readonly EventSpec PhaseChanged = E("phase.changed", "The game switches between build and fight.",
        F("phase", FieldType.String, typeof(string), "\"build\" or \"fight\"."),
        F("wave", FieldType.Integer, typeof(int), "Current wave."));

    public static readonly EventSpec TowerUpgraded = E("unit.upgraded", "A placed fighter upgraded into another unit.",
        Player("Owner slot."),
        F("unit", FieldType.Integer, typeof(int), "Unit id (kept by the upgrade)."),
        F("old_type", FieldType.String, typeof(string), "Unit type before."),
        F("new_type", FieldType.String, typeof(string), "Unit type after."));

    public static readonly EventSpec TeamLeaked = E("team.leaked", "A team's leak for the wave grew.",
        F("team", FieldType.Integer, typeof(int), "Team id."),
        F("wave", FieldType.Integer, typeof(int), "Wave."),
        F("percent", FieldType.Float, typeof(float), "Sum of the team's players' leak percent for the wave."),
        F("players", FieldType.List, typeof(IReadOnlyList<int>), "Slots of the team's players."));

    public static readonly EventSpec KingDamaged = E("king.damaged", "A king lost health.",
        F("king", FieldType.Integer, typeof(int), "King unit id."),
        F("team", FieldType.Integer, typeof(int), "Team id."),
        F("amount", FieldType.Float, typeof(float), "Health lost since the last frame."),
        F("hp", FieldType.Float, typeof(float), "Health now."),
        F("max_hp", FieldType.Float, typeof(float), "Maximum health."));

    public static readonly EventSpec KingDied = E("king.died", "A king's health reached zero.",
        F("king", FieldType.Integer, typeof(int), "King unit id."),
        F("team", FieldType.Integer, typeof(int), "Team id."));

    public static readonly EventSpec MercenarySent = E("mercenary.sent", "A mercenary a player sent reaches its target at the start of a wave.",
        F("sender", FieldType.Integer, typeof(int), "The player who sent it."),
        F("target", FieldType.Integer, typeof(int), "The player it attacks."),
        F("type", FieldType.String, typeof(string), "Mercenary unit type."),
        F("wave", FieldType.Integer, typeof(int), "Wave it attacks in."));

    public static readonly EventSpec SpellChosen = E("spell.chosen", "A player chose a legion spell.",
        Player(),
        F("spell", FieldType.String, typeof(string), "Legion spell id. A spell.placed event follows when it goes on a fighter."));

    public static readonly EventSpec MastermindChosen = E("mastermind.chosen", "A player chose a Mastermind playstyle.",
        Player(),
        F("mastermind", FieldType.String, typeof(string), "Playstyle id."));

    public static readonly EventSpec RollRerolled = E("roll.rerolled", "A player's roll of fighters changed.",
        Player(),
        F("old", FieldType.List, typeof(IReadOnlyList<string>), "Unit types before."),
        F("new", FieldType.List, typeof(IReadOnlyList<string>), "Unit types after."));

    public static readonly EventSpec KingUpgraded = E("king.upgraded", "A player bought a king upgrade.",
        Player(),
        F("team", FieldType.Integer, typeof(int), "Team id of the king."),
        F("upgrade", FieldType.String, typeof(string), "\"attack\", \"regen\" or \"spell\"."),
        F("level", FieldType.Integer, typeof(int), "Level after the upgrade."));

    public static readonly EventSpec TowerDowngraded = E("unit.downgraded", "A placed fighter was taken back down its upgrade chain.",
        Player(),
        F("unit", FieldType.Integer, typeof(int), "Unit id (kept by the downgrade)."),
        F("old_type", FieldType.String, typeof(string), "Unit type before."),
        F("new_type", FieldType.String, typeof(string), "Unit type after."));

    public static readonly EventSpec SpellPlaced = E("spell.placed", "A player put their legion spell on a fighter.",
        Player(),
        F("spell", FieldType.String, typeof(string), "Legion spell id."),
        F("unit", FieldType.Integer, typeof(int), "The fighter that carries it."));

    public static readonly EventSpec SpellRemoved = E("spell.removed", "A player took their legion spell back off a fighter.",
        Player(),
        F("spell", FieldType.String, typeof(string), "Legion spell id."),
        F("unit", FieldType.Integer, typeof(int), "The fighter that carried it."));

    public static readonly EventSpec PlayerDisconnected = E("player.disconnected", "A player lost the connection.", Player());
    public static readonly EventSpec PlayerReconnected = E("player.reconnected", "A player came back.", Player());
    public static readonly EventSpec PlayerAfk = E("player.afk", "A player was marked away from keyboard.", Player());

    public static readonly IReadOnlyList<EventSpec> All = new[]
    {
        WaveEnded, PhaseChanged, TowerUpgraded, TeamLeaked, KingDamaged, KingDied, MercenarySent, SpellChosen,
        MastermindChosen, RollRerolled, KingUpgraded, TowerDowngraded, SpellPlaced, SpellRemoved, PlayerDisconnected, PlayerReconnected, PlayerAfk,
    };
}
