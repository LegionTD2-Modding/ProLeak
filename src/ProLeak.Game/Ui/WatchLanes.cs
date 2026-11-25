using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.World;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;
using aag.Natives.Lib.Properties;

namespace ProLeak.Game.Ui;

/// <summary>
/// Where each player builds while a game is watched (<see cref="LaneCards"/>): their own lane, or
/// the middle a pair building together shares. The overview's camera, the name cards and the rows
/// of sends follow it, so a pair building together shows as one player. Main thread.
/// </summary>
internal static class WatchLanes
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
}
