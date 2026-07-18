using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using ProLeak.Core.Ui;
using aag.Natives.Api;

namespace ProLeak.Game.Ui;

/// <summary>
/// In the overview, while the mouse rests on one player's name, the whole ground shows at night
/// (<see cref="HoverLanes.Night"/>) but the three lanes that matter: the player's own, the one they
/// send to and each one sending to them, the last two tinted in their players' colours, the player's
/// own framed and tinted in their colour, breathing (<see cref="HoverLanes.Breath"/>). The name
/// cards shown, and the marks beside them, draw over the night (<see cref="GroundLayers"/>): the
/// ground under them stays dark. The night shades the ground and what stands on it; nothing is
/// hidden, and the life bars stay as bright. A pane showing the player's king in place of their
/// lane draws no night (<see cref="HoverLanes.DayPane"/>). Main thread.
/// </summary>
internal static class LaneNight
{
    private const string Owner = "night";
    // The map's lanes, numbered as their players.
    private const int MostLanes = 8;
    private static string _shaded = "";

    /// <summary>Each frame while watching: the night for the player under the mouse.</summary>
    public static void Tick()
    {
        var playing = PlayerApi.GetPlayingPlayers().Select(p => System.Convert.ToInt32(p)).ToList();
        var night = HoverLanes.Night(WatchHud.MouseOn, playing, p => WatchHud.Defender(System.Convert.ToUInt16(p)), SpectatorOverview.Shown);
        var key = string.Join(",", night);
        if (key == _shaded) { return; }
        _shaded = key;
        var shades = night.Count == 0 ? new List<LaneGround>() : HoverLanes.NightGrounds(night, Lanes());
        GroundOverlay.Set(Owner, shades.Select<LaneGround, object?>(g => GroundOverlay.Item("night", g.Left, g.Near, g.Right, g.Far, new Dictionary<string, object?>())).ToList());
    }

    public static void End()
    {
        _shaded = "";
        GroundOverlay.Set(Owner, new List<object?>());
    }

    // Every lane of the map with its cave and end, as one box each.
    private static List<LaneGround> Lanes()
    {
        var lanes = new List<LaneGround>();
        for (var player = 1; player <= MostLanes; player++)
        {
            var lane = SquareApi.GetRegion("Lane" + player).Area;
            if (!(lane.Width > 0f)) { continue; }
            float left = lane.BottomLeft.x, near = lane.BottomLeft.z, right = lane.TopRight.x, far = lane.TopRight.z;
            foreach (var name in new[] { "Spawn" + player, "Lane" + player + "End" })
            {
                var part = SquareApi.GetRegion(name).Area;
                if (!(part.Width > 0f)) { continue; }
                left = System.Math.Min(left, part.BottomLeft.x);
                near = System.Math.Min(near, part.BottomLeft.z);
                right = System.Math.Max(right, part.TopRight.x);
                far = System.Math.Max(far, part.TopRight.z);
            }
            lanes.Add(new LaneGround(player, left, near, right, far));
        }
        return lanes;
    }
}
