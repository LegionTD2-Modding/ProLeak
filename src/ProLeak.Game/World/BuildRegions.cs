using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.World;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;
using aag.Natives.Lib.Properties;

namespace ProLeak.Game.World;

/// <summary>
/// Where each player builds (<see cref="LaneCards"/>): their own lane, or the middle a pair building
/// together shares. The game files a pair's fighters on the scoreboard from that middle, and the
/// watched game's camera, cards, rows and marks show the pair there as one player. Main thread.
/// </summary>
internal static class BuildRegions
{
    /// <summary>The player <paramref name="player"/> builds with, while the game says they build together.</summary>
    public static ushort? Partner(ushort player) =>
        player >= 1 && player < PlayerProperties.CrossPartner.Length && Snapshot.PlayerProperties[player].IsDualBuilding.Get()
            ? PlayerProperties.CrossPartner[player]
            : null;

    /// <summary>The region <paramref name="player"/> builds in.</summary>
    public static string RegionOf(ushort player) => LaneCards.RegionOf(player, Partner);

    /// <summary>The area <paramref name="player"/> builds in; empty on a map without that region.</summary>
    public static Rectangle AreaOf(ushort player) => SquareApi.GetRegion(RegionOf(player)).Area;

    /// <summary>The playing players building in <paramref name="player"/>'s region, in slot order.</summary>
    public static IReadOnlyList<ushort> With(ushort player)
    {
        var region = RegionOf(player);
        return PlayerApi.GetPlayingPlayers().Where(p => RegionOf(p) == region).OrderBy(p => p).ToList();
    }

    /// <summary>The lowest slot building in <paramref name="player"/>'s region: the one the region's marks go under.</summary>
    public static ushort Lead(ushort player) => With(player).DefaultIfEmpty(player).Min();
}
