using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProLeak.Core.World;

/// <summary>
/// Where each player builds, and so where their card, their sends and their camera stand: their
/// own lane (region <c>Lane1</c> to <c>Lane8</c>), or, for a pair building together, the middle
/// the pair shares (<c>Mid12</c>, <c>Mid34</c>, <c>Mid56</c>, <c>Mid78</c>). The game files a
/// tower in the middle as a dual build and the pair builds there alone from then on.
/// </summary>
public static class LaneCards
{
    /// <summary>The region <paramref name="player"/> builds in.</summary>
    /// <param name="partner">A player's dual-build partner while they build together, else null.</param>
    public static string RegionOf(ushort player, Func<ushort, ushort?> partner)
    {
        if (partner(player) is not { } other || other == player) { return "Lane" + player.ToString(CultureInfo.InvariantCulture); }
        var (a, b) = player < other ? (player, other) : (other, player);
        return "Mid" + a.ToString(CultureInfo.InvariantCulture) + b.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Each region the playing players build in, west to east by slot, with its players in slot order.</summary>
    /// <param name="playing">The playing players.</param>
    /// <param name="partner">A player's dual-build partner while they build together, else null.</param>
    public static IReadOnlyList<(string Region, IReadOnlyList<ushort> Players)> Of(IEnumerable<ushort> playing, Func<ushort, ushort?> partner) =>
        playing.OrderBy(p => p)
            .GroupBy(p => RegionOf(p, partner))
            .Select(g => (g.Key, InSlotOrder(g)))
            .ToList();

    private static IReadOnlyList<ushort> InSlotOrder(IEnumerable<ushort> players) => players.OrderBy(p => p).ToList();
}
