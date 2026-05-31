using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Text;
using ProLeak.Server;
using aag.Natives.Lib.Misc;
using aag.Natives.Lib.Networking.Messages;
using aag.Natives.Lib.ViewObjects;

namespace ProLeak.Game.LocalServer;

/// <summary>The weekly challenge's messages, built from the local server's outputs.</summary>
internal static class ChallengeMessages
{
    public static RefreshDeployStacksMessage DeployStacks(DeployStacksOut o) => new() { StacksTable = new Dictionary<string, int>(o.Counts) };

    public static RefreshObjectivesMessage Objectives(ObjectivesOut o) => new()
    {
        objectives = o.Objectives.Select(x => new CampaignObjectiveProperties { key = x.Key, name = x.Name, current = x.Current, total = x.Total, actionString = x.Action }).ToList(),
    };

    public static ShowChallengeVictoryWindowMessage Victory(ChallengeVictoryOut o) => new()
    {
        challengeBuild = Weekly(o.Challenge), challengeScore = o.ChallengeScore, myBuild = Saved(JsonTree.Parse(o.MyBuild) as IReadOnlyDictionary<string, object?>),
        myGold = o.MyGold, myLeakPercent = o.MyLeakPercent, myScore = o.MyScore, firstTimeBeatingGoal = o.FirstTime, message = o.Message, playSound = o.Sound,
    };

    private static WeeklyChallengeBuild Weekly(ChallengeBuild c) => new()
    {
        playFabId = c.PlayFabId, displayName = c.DisplayName, avatar = c.Avatar, rating = c.Rating, value = c.Value, leakPercent = c.LeakPercent,
        mercenariesReceived = c.MercenariesReceived.ToList(), towerBuild = Saved(c.TowerBuild),
        timestamp = DateTime.TryParse(c.Timestamp, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var when) ? when : default,
    };

    // A saved build as the game holds it.
    private static SavedTowerBuild Saved(IReadOnlyDictionary<string, object?>? o)
    {
        var b = new SavedTowerBuild();
        if (o == null) { return b; }
        b.Towers = Objects(o, "Towers").Select(t => new SavedTowerPosition { T = Text(t, "T"), X = Number(t, "X"), Z = Number(t, "Z"), S = Number(t, "S") }).ToList();
        b.Rolls = o.TryGetValue("Rolls", out var r) && r is IEnumerable<object?> rolls ? rolls.OfType<string>().ToList() : new List<string>();
        b.LegionSpell = Text(o, "LegionSpell");
        b.LegionSpellPositionX = Number(o, "LegionSpellPositionX");
        b.LegionSpellPositionZ = Number(o, "LegionSpellPositionZ");
        b.HasChampion = Text(o, "HasChampion") == "true";
        b.ChampionX = Number(o, "ChampionX");
        b.ChampionZ = Number(o, "ChampionZ");
        b.Gold = Convert.ToInt32(Number(o, "Gold"));
        b.Mythium = Convert.ToInt32(Number(o, "Mythium"));
        b.Wave = Convert.ToInt32(Number(o, "Wave"));
        return b;
    }

    private static IEnumerable<IReadOnlyDictionary<string, object?>> Objects(IReadOnlyDictionary<string, object?> o, string key) =>
        o.TryGetValue(key, out var v) && v is IEnumerable<object?> list ? list.OfType<IReadOnlyDictionary<string, object?>>() : Array.Empty<IReadOnlyDictionary<string, object?>>();

    private static string Text(IReadOnlyDictionary<string, object?> o, string key) => o.TryGetValue(key, out var v) && v is string s ? s : "";

    // A JSON number, read as its text.
    private static float Number(IReadOnlyDictionary<string, object?> o, string key) =>
        float.TryParse(Text(o, key), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0f;
}
