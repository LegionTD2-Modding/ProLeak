using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.World;

/// <summary>
/// Whose card stands at the foot of each lane: each player's at their own lane; a pair building
/// together side by side at the lane they build on (the lower-numbered player's while they have
/// built on both or neither), in slot order.
/// </summary>
public static class LaneCards
{
    /// <param name="playing">The playing players.</param>
    /// <param name="partner">A player's dual-build partner while they build together, else null.</param>
    /// <param name="builtOn">Whether a pair has a tower in a player's lane.</param>
    public static IReadOnlyDictionary<ushort, IReadOnlyList<ushort>> Of(IEnumerable<ushort> playing, Func<ushort, ushort?> partner,
        Func<ushort, ushort, ushort, bool> builtOn)
    {
        var players = playing.OrderBy(p => p).ToList();
        var lanes = new Dictionary<ushort, IReadOnlyList<ushort>>();
        var placed = new HashSet<ushort>();
        foreach (var p in players)
        {
            if (placed.Contains(p)) { continue; }
            if (partner(p) is { } q && q != p && players.Contains(q) && !placed.Contains(q))
            {
                var (a, b) = p < q ? (p, q) : (q, p);
                var onA = builtOn(a, a, b);
                var onB = builtOn(b, a, b);
                lanes[onB && !onA ? b : a] = new[] { a, b };
                placed.Add(a);
                placed.Add(b);
                continue;
            }
            lanes[p] = new[] { p };
            placed.Add(p);
        }
        return lanes;
    }
}
