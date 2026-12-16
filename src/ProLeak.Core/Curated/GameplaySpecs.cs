using System.Collections.Generic;
using ProLeak.Core.Events;

namespace ProLeak.Core.Curated;

/// <summary>
/// Gameplay events with stable names, mapped onto the server messages that carry them. Every field
/// is editable in every game: an edit changes what this client sees and never reaches the server.
/// </summary>
public static class GameplaySpecs
{
    private static FieldSpec F(string name, FieldType type, System.Type clr, string doc) =>
        new(name, type, clr, editable: true, doc: doc, refers: CuratedFields.RefersOf(name));

    private static EventSpec E(string name, string doc, params FieldSpec[] fields) =>
        new(name, EventOrigin.Curated, fields, cancellable: false, doc: doc);

    public static readonly EventSpec GameStarted = E("game.started", "The game begins (after loading).",
        F("tick", FieldType.Integer, typeof(long), "Server tick at the start."),
        F("mission_id", FieldType.String, typeof(string), "Mission id for campaign and challenge games, else empty."));

    public static readonly EventSpec GameEnded = E("game.ended", "The game is over and the result is known.",
        F("result", FieldType.String, typeof(string), "Game result as the game names it."),
        F("wave", FieldType.Integer, typeof(int), "Last wave reached."),
        F("seconds", FieldType.Integer, typeof(int), "Game length in seconds."),
        F("game_id", FieldType.String, typeof(string), "Game id."));

    public static readonly EventSpec WaveStarted = E("wave.started", "A new wave number is shown.",
        F("wave", FieldType.Integer, typeof(int), "Wave number."));

    public static readonly EventSpec UnitTrained = E("unit.trained", "A player trained a unit at their king, such as a worker (or canceled the training).",
        F("player", FieldType.Integer, typeof(int), "Player slot."),
        F("unit", FieldType.Integer, typeof(int), "Unit id that did the training."),
        F("type", FieldType.String, typeof(string), "Trained unit type id, for example worker_unit_id."),
        F("canceled", FieldType.Bool, typeof(bool), "True when the training was canceled."));

    public static readonly EventSpec MercenaryHired = E("mercenary.hired", "A player hired a mercenary.",
        F("player", FieldType.Integer, typeof(int), "Player slot."),
        F("unit", FieldType.Integer, typeof(int), "Unit id."),
        F("type", FieldType.String, typeof(string), "Mercenary type id."),
        F("from_queue", FieldType.Bool, typeof(bool), "True when sent from the queue."));

    public static readonly EventSpec PlayerLeaked = E("player.leaked", "A player's leak share for a wave is known.",
        F("player", FieldType.Integer, typeof(int), "Player slot."),
        F("wave", FieldType.Integer, typeof(int), "Wave number."),
        F("percent", FieldType.Float, typeof(float), "Leaked share, 0 to 100."));

    public static readonly IReadOnlyList<EventSpec> Specs = new[]
    {
        GameStarted, GameEnded, WaveStarted, UnitTrained, MercenaryHired, PlayerLeaked,
    };

    private static readonly IReadOnlyDictionary<string, object?> None = new Dictionary<string, object?>();

    public static readonly IReadOnlyList<CuratedMapping> Mappings = new[]
    {
        new CuratedMapping("game.started", "GameStartedMessage",
            new Dictionary<string, string> { ["tick"] = "tick", ["mission_id"] = "missionId" }, None,
            when: m =>
            {
                WaveChanges.Reset();
                return true;
            }),
        new CuratedMapping("game.ended", "PostGameStatsMessage",
            new Dictionary<string, string> { ["result"] = "gameResult", ["wave"] = "wave", ["seconds"] = "gameTimeSeconds", ["game_id"] = "gameId" }, None),
        new CuratedMapping("wave.started", "SetWaveNumberMessage",
            new Dictionary<string, string> { ["wave"] = "waveNumber" }, None,
            when: m => WaveChanges.IsNew(System.Convert.ToInt64(m.Get("waveNumber") ?? 0, System.Globalization.CultureInfo.InvariantCulture))),
        new CuratedMapping("unit.trained", "ConfirmUnitTrainedMessage",
            new Dictionary<string, string> { ["player"] = "player", ["unit"] = "unit", ["type"] = "unitType", ["canceled"] = "canceled" }, None),
        new CuratedMapping("mercenary.hired", "ConfirmUnitHiredMessage",
            new Dictionary<string, string> { ["player"] = "player", ["unit"] = "unit", ["type"] = "unitType", ["from_queue"] = "fromQueue" }, None),
        new CuratedMapping("player.leaked", "UpdatePlayerLeakedPercentOnWaveMessage",
            new Dictionary<string, string> { ["player"] = "player", ["wave"] = "waveNumber", ["percent"] = "percent" }, None),
    };
}
