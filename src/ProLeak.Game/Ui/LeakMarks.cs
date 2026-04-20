using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using Coherent.UIGT;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;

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
    private const string Page = "proleak/leakmark.html";
    // As long as an emote shows.
    private const float Seconds = 3f;
    // Inside the lane, this far above its foot.
    private const float FromFoot = 1f;

    private sealed class Mark
    {
        public Mark(GroundView view) => View = view;

        public GroundView View { get; }
        public float Until { get; set; }
    }

    private static readonly LaneLeaks Leaks = new();
    private static readonly Dictionary<ushort, Mark> Marks = new();

    /// <summary>A game is watched: each playing lane gets its mark, ready before its first leak.</summary>
    public static void Begin()
    {
        Leaks.Clear();
        Leaks.Skip(Leaked());
        foreach (var player in PlayerApi.GetPlayingPlayers())
        {
            if (!Marks.ContainsKey(player) && GroundView.Create("ProLeak Leak Mark", Page) is { } view) { Marks[player] = new Mark(view); }
        }
    }

    /// <summary>The game is no longer watched: the marks go.</summary>
    public static void End()
    {
        foreach (var mark in Marks.Values) { mark.View.Destroy(); }
        Marks.Clear();
        Leaks.Clear();
    }

    /// <summary>Each frame while watching: new leaks and clears are marked; they all go when the fight ends.</summary>
    public static void Tick()
    {
        var leaked = Leaked();
        if (Recording.PlaybackAudio.Muted) { Leaks.Skip(leaked); }
        else
        {
            foreach (var leak in Leaks.Fresh(HudApi.GetWaveNumber(), leaked)) { Show(leak); }
        }
        foreach (var mark in Marks.Values)
        {
            if (mark.View.Gone) { continue; }
            if (mark.Until > 0f && Time.unscaledTime >= mark.Until)
            {
                mark.Until = 0f;
                Say(mark, "", "");
                mark.View.Hide();
            }
            mark.View.Tick();
        }
    }

    private static void Show(LaneLeak leak)
    {
        if (!Marks.TryGetValue(leak.Player, out var mark) || mark.View.Gone)
        {
            if (GroundView.Create("ProLeak Leak Mark", Page) is not { } view) { return; }
            Marks[leak.Player] = mark = new Mark(view);
        }
        var lane = SquareApi.GetRegion("Lane" + leak.Player).Area;
        if (lane.Width <= 0f) { return; }
        mark.View.Place(EnvironmentApi.GetRenderPosition(new Point(lane.Center.x, lane.BottomLeft.z + FromFoot)));
        mark.Until = Time.unscaledTime + Seconds;
        Say(mark, leak.Pro ? "pro" : "leak", Mathf.RoundToInt(leak.Percent).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%");
    }

    private static void Say(Mark mark, string kind, string percent) => mark.View.Say(v => v.TriggerEvent("proleakMark", kind, percent));

    // Each playing player's leaked percent per wave, as the game holds them.
    private static IReadOnlyDictionary<ushort, IReadOnlyDictionary<int, float>> Leaked() =>
        PlayerApi.GetPlayingPlayers().ToDictionary<ushort, ushort, IReadOnlyDictionary<int, float>>(p => p,
            p => new Dictionary<int, float>(Snapshot.PlayerProperties[p].LeakedPercentPerWave));
}
