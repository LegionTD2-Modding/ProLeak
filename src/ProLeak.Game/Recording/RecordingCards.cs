using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Recording;
using aag.Natives.Api;
using aag.Natives.Lib.Misc;
using aag.Natives.Lib.Networking.Messages;
using aag.Natives.Lib.ViewObjects;

namespace ProLeak.Game.Recording;

/// <summary>A recorded game's card for the list, from the end screen the game sent its player.</summary>
internal static class RecordingCards
{
    // As the game's match history: the build of the last wave and the opening of wave 1.
    public static RecordingCard? Of(PostGameStatsMessage stats)
    {
        var row = stats.leftTeamRows.Concat(stats.rightTeamRows).FirstOrDefault(r => r.number == stats.localPlayer);
        if (row == null) { return null; }
        return new RecordingCard
        {
            Value = row.value, Workers = Convert.ToInt32(Math.Round(row.workers)), Income = row.income,
            LeakFirst = row.leakRatioFirstNumber, LeakSecond = row.leakRatioSecondNumber, WaveUnit = WaveUnit(stats.wave),
            LegionIcon = row.playstyleIcon ?? "", SpellIcon = row.spellIcon ?? "",
            Build = BuildAt(stats, stats.wave), Opening = BuildAt(stats, 1),
        };
    }

    private static IReadOnlyList<(string, int)> BuildAt(PostGameStatsMessage stats, int wave) => RecordingCard.Counted(
        (stats.buildData?.builds?.FirstOrDefault(b => b.number == wave)?.playerBuilds?.FirstOrDefault(p => p.player == stats.localPlayer)?.fighters
            ?? new List<FighterPosition>()).Select(f => f.fighterType), TotalValue);

    private static int TotalValue(string unitType)
    {
        try { int value = MapApi.Get("units", unitType, "totalvalue"); return value; }
        catch (Exception e) when (e is ArgumentException || e is KeyNotFoundException || e is NullReferenceException || e is FormatException)
        {
            return 0;
        }
    }

    // The creature of the wave the game ended on; none when the game's wave table lacks it.
    private static string WaveUnit(int wave)
    {
        try { return WaveInfo.GetWaveInfo(wave)?.UnitType ?? ""; }
        catch (Exception e) when (e is ArgumentException || e is IndexOutOfRangeException || e is KeyNotFoundException || e is NullReferenceException)
        {
            return "";
        }
    }
}
