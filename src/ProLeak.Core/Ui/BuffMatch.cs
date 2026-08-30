using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// What a unit's cosmetic buffs need to match its buff list again. The game applies each change of
/// the list to them as a difference, so a replay jump can leave them off the list (a king's
/// upgrade buffs counted twice); matching them stack by stack lets the game's own add and remove
/// handlers run for each change.
/// </summary>
public static class BuffMatch
{
    /// <summary>
    /// For each buff type whose count differs, how many stacks to add (positive) or remove
    /// (negative) so that <paramref name="have"/> counts what <paramref name="want"/> lists.
    /// </summary>
    public static IReadOnlyList<(string Buff, int Change)> Of(IReadOnlyDictionary<string, int> have, IEnumerable<string> want)
    {
        var wanted = want.Where(b => !string.IsNullOrEmpty(b)).GroupBy(b => b, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        return have.Keys.Union(wanted.Keys, StringComparer.Ordinal).OrderBy(b => b, StringComparer.Ordinal)
            .Select(b => (Buff: b, Change: (wanted.TryGetValue(b, out var n) ? n : 0) - (have.TryGetValue(b, out var h) ? h : 0)))
            .Where(c => c.Change != 0).ToList();
    }
}
