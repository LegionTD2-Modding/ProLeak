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
    private static string _shaded = "";

    /// <summary>Each frame while watching: the night for the player under the mouse.</summary>
    public static void Tick()
    {
        var playing = PlayerApi.GetPlayingPlayers().Select(p => System.Convert.ToInt32(p)).ToList();
        var night = HoverLanes.Night(WatchHud.MouseOn, playing, p => WatchHud.Defender(System.Convert.ToUInt16(p)), SpectatorOverview.Shown);
        var key = string.Join(",", night);
        if (key == _shaded) { return; }
        _shaded = key;
        GroundOverlay.Set(Owner, night.Select(Shade).Where(i => i != null).ToList());
    }

    public static void End()
    {
        _shaded = "";
        GroundOverlay.Set(Owner, new List<object?>());
    }

    // Every lane of the map with its cave and end, as one box each.
    private static object? Shade(int player)
    {
        var lane = SquareApi.GetRegion("Lane" + player).Area;
        var spawn = SquareApi.GetRegion("Spawn" + player).Area;
        if (!(lane.Width > 0f)) { return null; }
        var left = System.Math.Min(lane.BottomLeft.x, spawn.Width > 0f ? spawn.BottomLeft.x : lane.BottomLeft.x);
        var right = System.Math.Max(lane.TopRight.x, spawn.Width > 0f ? spawn.TopRight.x : lane.TopRight.x);
        var near = System.Math.Min(lane.BottomLeft.z, spawn.Width > 0f ? spawn.BottomLeft.z : lane.BottomLeft.z);
        var far = System.Math.Max(lane.TopRight.z, spawn.Width > 0f ? spawn.TopRight.z : lane.TopRight.z);
        return GroundOverlay.Item("night", left, near, right, far, new Dictionary<string, object?>());
    }
}
