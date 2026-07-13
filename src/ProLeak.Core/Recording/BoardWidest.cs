using System;
using System.Collections.Generic;

namespace ProLeak.Core.Recording;

/// <summary>
/// The largest entry each column of the watching boards takes in a whole recording, so every
/// column is that wide from the start. Fed the player stats the recording sends and the ones
/// playback adds for the team it never saw (both name the stat as the game does: <c>Gold</c>,
/// <c>TotalGoldLostToLeaks</c>), the end screen's net worths, the power scores, the rerolls and
/// the legion spells chosen. It also tells which columns stay empty all game, which a replay
/// leaves out.
/// </summary>
public sealed class BoardWidest
{
    // The game's name of a player stat, and the board column that shows it.
    private static readonly Dictionary<string, string> Columns = new(StringComparer.Ordinal)
    {
        ["Gold"] = "gold", ["Mythium"] = "mythium", ["Workers"] = "workers", ["Income"] = "income", ["Value"] = "value",
        ["TotalMythium"] = "totalMythium", ["TotalGoldFromEnemyLeaks"] = "gainedFromLeaks", ["TotalGoldLostToLeaks"] = "leakValue",
        ["TotalGoldFromCatchingLeaks"] = "catchValue",
    };

    private const string Prefix = "UpdatePlayer";
    private static readonly string[] Endings = { "TimelineMessage", "Message" };

    private readonly Dictionary<string, double> _max = new(StringComparer.Ordinal);

    /// <summary>The largest value of each column seen: a stat's column, <c>netWorth</c>, <c>score</c>, <c>ratioFirst</c>, <c>ratioSecond</c>, <c>bounty</c> (1 when any) and <c>rerolls</c>.</summary>
    public IReadOnlyDictionary<string, double> Max => _max;

    /// <summary>The stat a message of the game sets (<c>UpdatePlayerGoldTimelineMessage</c>: <c>Gold</c>), or null.</summary>
    public static string? StatOf(string messageName)
    {
        if (!messageName.StartsWith(Prefix, StringComparison.Ordinal)) { return null; }
        foreach (var ending in Endings)
        {
            if (messageName.EndsWith(ending, StringComparison.Ordinal) && messageName.Length > Prefix.Length + ending.Length)
            {
                var stat = messageName.Substring(Prefix.Length, messageName.Length - Prefix.Length - ending.Length);
                return Columns.ContainsKey(stat) ? stat : null;
            }
        }
        return null;
    }

    /// <summary>A player's stat took <paramref name="value"/>; a stat no column shows is left out.</summary>
    public void Stat(string stat, double value)
    {
        if (Columns.TryGetValue(stat, out var column)) { Take(column, value); }
    }

    public void NetWorth(double value) => Take("netWorth", value);

    /// <summary>A power score as the game's power scores show it: the score, the two leak counts, a shutdown bounty.</summary>
    public void Power(double score, int first, int second, int bounty)
    {
        Take("score", score);
        Take("ratioFirst", first);
        Take("ratioSecond", second);
        if (bounty > 0) { Take("bounty", 1); }
    }

    public void Rerolls(int most) => Take("rerolls", most);

    private void Take(string column, double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) { return; }
        if (!_max.TryGetValue(column, out var known) || value > known) { _max[column] = value; }
    }
}
