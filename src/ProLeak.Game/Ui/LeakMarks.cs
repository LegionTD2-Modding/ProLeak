using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using Assets.Features.Hud;
using ProLeak.Game.World;

namespace ProLeak.Game.Ui;

/// <summary>
/// A lane's leak or clear marked on the ground in the middle of the lane while a game is watched
/// (<see cref="GroundOverlay"/>), as <c>replay_lane_marks:</c> says (<see cref="LaneMarkText"/>):
/// LEAK in red over the percent, the proleak emote over the percent in white for a pro leak, or
/// CLEARED in green, with how long into the fight it came and, on a clear, the share of the lane's
/// fighters still standing; over the units' life bars, until the fight ends (gone before the
/// fighters go back to their lanes). The marks make no sound; the game's own leak pings sound as
/// they always do. What a jump passes over is not marked. A pair building together gets one mark,
/// in the middle they share, once both have their result. Main thread.
/// </summary>
internal static class LeakMarks
{
    private const string Owner = "leaks";
    // The mark's share of the lane's width, and its depth against its width.
    private const float Share = 0.8f;
    private const float Aspect = 0.6f;

    private static readonly LaneLeaks Leaks = new();
    // Each lane's result as it came: how long into the fight (seconds), and on a clear its fighters still standing (percent).
    private static readonly Dictionary<ushort, (LaneLeak Leak, float Seconds, int? Survivors)> Shown = new();

    /// <summary>What a mark shows (<c>replay_lane_marks:</c>), read each frame.</summary>
    public static System.Func<ProLeak.Core.Recording.LaneMarks> Marks { get; set; } = () => new ProLeak.Core.Config.CoreConfig().ReplayLaneMarks;

    /// <summary>A game is watched: what leaked before is not marked.</summary>
    public static void Begin()
    {
        Leaks.Clear();
        Leaks.Skip(Leaked());
    }

    public static void End()
    {
        Shown.Clear();
        Leaks.Clear();
        GroundOverlay.Set(Owner, new List<object?>());
    }

    /// <summary>Each frame while watching: new leaks and clears are marked; they all go when the fight ends.</summary>
    public static void Tick()
    {
        var leaked = Leaked();
        if (Recording.PlaybackAudio.Muted) { Leaks.Skip(leaked); }
        else
        {
            foreach (var leak in Leaks.Fresh(HudApi.GetWaveNumber(), leaked, BuildRegions.Lead))
            {
                var seconds = (Snapshot.CurrentTime - WatchHud.FightFrom) / 1000f;
                Shown[leak.Player] = (leak, seconds, leak.Cleared ? Survivors(leak.Player) : null);
            }
        }
        if (!WatchHud.Fighting) { Shown.Clear(); }
        var items = new List<object?>();
        var marks = Marks();
        foreach (var kv in Shown.OrderBy(kv => kv.Key))
        {
            var lane = BuildRegions.AreaOf(kv.Key);
            if (lane.Width <= 0f) { continue; }
            var (leak, seconds, survivors) = kv.Value;
            if (LaneMarkText.Mark(leak, marks, seconds, survivors) is not { } read) { continue; }
            var width = lane.Width * Share;
            items.Add(GroundOverlay.At("leak", lane.Center.x, lane.Center.z, width, width * Aspect, new Dictionary<string, object?>
            {
                ["big"] = read.Big, ["small"] = read.Small, ["pro"] = leak.Pro, ["cleared"] = leak.Cleared, ["overview"] = SpectatorOverview.Shown,
            }));
        }
        GroundOverlay.Set(Owner, items);
    }

    // The share of the fighters still standing on a player's lane (both partners' for a pair
    // building together): each tower's fighter alive, of every tower there.
    private static int? Survivors(ushort player)
    {
        var towers = BuildRegions.With(player).DefaultIfEmpty(player).SelectMany(p => Scoreboard.GetGridData(p).Values)
            .Select(g => g.UnitId).Where(GameWorld.UnitSlot).ToList();
        return LaneMarkText.Survivors(towers.Count(t => GameWorld.FighterOf(t) is var f and >= 0 && GameWorld.IsAlive(f)), towers.Count);
    }

    // Each playing player's leaked percent per wave, as the game holds them.
    private static IReadOnlyDictionary<ushort, IReadOnlyDictionary<int, float>> Leaked() =>
        PlayerApi.GetPlayingPlayers().ToDictionary<ushort, ushort, IReadOnlyDictionary<int, float>>(p => p,
            p => new Dictionary<int, float>(Snapshot.PlayerProperties[p].LeakedPercentPerWave));
}
