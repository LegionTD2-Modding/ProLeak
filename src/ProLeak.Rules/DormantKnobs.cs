using System.Collections.Generic;

namespace ProLeak.Rules;

/// <summary>
/// Tuning values of the game whose code the local server does not play, at the values that keep
/// that code asleep in the build ProLeak was made for. One leaving its value wakes code ProLeak
/// lacks.
/// </summary>
public static class DormantKnobs
{
    /// <summary>The game's type holding its tuning values.</summary>
    public const string Type = "server_triggers.Variables.Globals";

    public static readonly IReadOnlyDictionary<string, object> Values = new Dictionary<string, object>
    {
        ["FullLeakPercentEnemyBonusGold2v2"] = 0f,
        ["FullLeakPercentEnemyBonusGold3v3"] = 0f,
        ["FullLeakPercentEnemyBonusGold4v4"] = 0f,
        ["EcoPlayerLeakerCompensationMultiplier2v2"] = 1f,
        ["EcoPlayerLeakerCompensationMultiplier4v4"] = 1f,
        ["PillageBossesEnabled"] = false,
    };
}
