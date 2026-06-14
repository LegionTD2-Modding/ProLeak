using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProLeak.Game.LocalServer;

public static partial class NativeChecks
{
    /// <summary>
    /// The three checks against the game on a map: each fighter's tankiness, its effectiveness on
    /// waves 1 to 21, and the Mastermind auto-pick score of every six of thirteen offers of eight.
    /// </summary>
    public static IReadOnlyList<string> Run(ProLeak.Server.Data.MapData map)
    {
        const float Tolerance = 0.0001f;
        var ratings = ProLeak.Server.FighterRatings.Of(map);
        var types = ratings.Keys.OrderBy(t => t, StringComparer.Ordinal).ToList();
        var lines = new List<string>();
        lines.AddRange(Compare("tankiness", types, t => ratings[t].Tankiness, t => aag.Natives.Api.MapApi.GetFighterTankiness(t), Tolerance));
        var waves = types.SelectMany(t => Enumerable.Range(1, 21).Select(w => t + "@" + w.ToString(CultureInfo.InvariantCulture))).ToList();
        lines.AddRange(Compare("effectiveness", waves, k => ratings[Type(k)].Against(Wave(k)),
            k => aag.Natives.Api.MapApi.GetFighterEffectiveness(Type(k), Wave(k)), Tolerance));
        var units = ProLeak.Server.AutoPickUnit.Of(map, ratings);
        // What a Mastermind offer holds: the fighters the game builds its autopicker's groups from
        // (MastermindGroupsEvaluator), buildable by a legion and enabled.
        var pool = aag.Natives.Api.MapApi.GetBuildableTypesCombined(returnClone: true)
            .Where(t => units.ContainsKey(t) && aag.Natives.Api.MapApi.Get(1, "units", t, "isenabled")).OrderBy(t => t, StringComparer.Ordinal).ToList();
        var (offers, keys) = AutoPickCases(pool, 13, 28);
        if (keys.Count > 0)
        {
            lines.AddRange(Compare("autopick", keys, k => ProLeak.Server.MastermindAutoPicker.Score(Six(k), units),
                k => new aag.Natives.Lib.Misc.MastermindAutoPicker(offers[Offer(k)].ToList()) { IsBotRoll = true }.GetScore(Six(k).ToList()).score, Tolerance));
        }
        return lines;
    }

    private static string Type(string key) => key.Substring(0, key.IndexOf('@'));

    private static int Wave(string key) => int.Parse(key.Substring(key.IndexOf('@') + 1), CultureInfo.InvariantCulture);

    private static int Offer(string key) => int.Parse(key.Substring(0, key.IndexOf(':')), CultureInfo.InvariantCulture);

    private static IReadOnlyList<string> Six(string key) => key.Substring(key.IndexOf(':') + 1).Split(',');
}
