using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;

namespace ProLeak.Game.Ui;

/// <summary>
/// A lane's leak or clear marked on the ground in the middle of the lane while a game is watched
/// (<see cref="GroundOverlay"/>), as <c>replay_lane_marks:</c> says (<see cref="LaneMarkText"/>):
/// LEAK in red over the percent, the proleak emote over the percent in white for a pro leak, or
/// CLEARED in green, with how long into the fight it came and, on a clear, the share of the lane's
/// fighters still standing; over the units' life bars, until the fight ends (gone before the
/// fighters go back to their lanes). The marks make no sound; the game's own leak pings sound as
/// they always do. What a jump passes over is not marked. Main thread.
/// </summary>
internal static class LeakMarks
{
    private const string Owner = "leaks";
    // As long as an emote shows.
    private const float Seconds = 3f;
    // The mark's share of the lane's width, and its depth against its width.
    private const float Share = 0.8f;
    private const float Aspect = 0.6f;

    private static readonly LaneLeaks Leaks = new();
    private static readonly Dictionary<ushort, (LaneLeak Leak, float Until)> Shown = new();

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
            foreach (var leak in Leaks.Fresh(HudApi.GetWaveNumber(), leaked)) { Shown[leak.Player] = (leak, Time.unscaledTime + Seconds); }
        }
        foreach (var gone in Shown.Where(kv => Time.unscaledTime >= kv.Value.Until).Select(kv => kv.Key).ToList()) { Shown.Remove(gone); }
        var items = new List<object?>();
        foreach (var kv in Shown.OrderBy(kv => kv.Key))
        {
            var lane = SquareApi.GetRegion("Lane" + kv.Key).Area;
            if (lane.Width <= 0f) { continue; }
            var width = lane.Width * Share;
            items.Add(GroundOverlay.At("leak", lane.Center.x, lane.Center.z, width, width * Aspect, new Dictionary<string, object?>
            {
                ["pro"] = kv.Value.Leak.Pro, ["cleared"] = kv.Value.Leak.Cleared, ["percent"] = Mathf.RoundToInt(kv.Value.Leak.Percent), ["overview"] = SpectatorOverview.Shown,
            }));
        }
        GroundOverlay.Set(Owner, items);
    }

    // Each playing player's leaked percent per wave, as the game holds them.
    private static IReadOnlyDictionary<ushort, IReadOnlyDictionary<int, float>> Leaked() =>
        PlayerApi.GetPlayingPlayers().ToDictionary<ushort, ushort, IReadOnlyDictionary<int, float>>(p => p,
            p => new Dictionary<int, float>(Snapshot.PlayerProperties[p].LeakedPercentPerWave));
}
