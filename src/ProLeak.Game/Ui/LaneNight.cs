using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using ProLeak.Core.Ui;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;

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
        var hovered = WatchHud.MouseOn;
        if (!SpectatorOverview.Shown || !playing.Contains(hovered))
        {
            if (_shaded.Length > 0) { End(); }
            return;
        }
        var (glow, senders) = HoverLanes.Of(hovered, playing, p => WatchHud.Defender(System.Convert.ToUInt16(p)), overview: true);
        var tinted = (glow is { } g ? new[] { g } : new int[0]).Concat(senders).Distinct().ToList();
        var cards = GroundCards.Shown();
        var key = hovered + ":" + string.Join(",", tinted) + "|" + string.Join(";", cards.Select(c => c.Left + "," + c.Near));
        if (key == _shaded) { return; }
        _shaded = key;

        var lanes = Enumerable.Range(1, MostLanes).Select(p => (Player: p, Box: Lane(p))).Where(l => l.Box != null).ToDictionary(l => l.Player, l => l.Box!.Value);
        if (lanes.Count == 0) { return; }
        var lit = new[] { hovered }.Concat(tinted).Where(lanes.ContainsKey).Select(p => lanes[p]).Concat(cards).ToList();
        var ground = new GroundBox(lanes.Values.Min(b => b.Left) - HoverLanes.Everywhere, lanes.Values.Min(b => b.Near) - HoverLanes.Everywhere,
            lanes.Values.Max(b => b.Right) + HoverLanes.Everywhere, lanes.Values.Max(b => b.Far) + HoverLanes.Everywhere);
        // Flat at the lanes' height: the night reaches far past the map, where the ground has none.
        var level = lanes.Values.Max(b => EnvironmentApi.GetRenderPosition(new Point((b.Left + b.Right) / 2f, (b.Near + b.Far) / 2f)).y);
        var items = HoverLanes.Night(ground, lit)
            .Select<GroundBox, object?>(n => GroundOverlay.Flat("night", n.Left, n.Near, n.Right, n.Far, level, new Dictionary<string, object?>())).ToList();
        foreach (var p in tinted.Where(lanes.ContainsKey))
        {
            var b = lanes[p];
            var color = "#" + Snapshot.PlayerProperties[System.Convert.ToUInt16(p)].Color.Hex;
            items.Add(GroundOverlay.Item("tint", b.Left, b.Near, b.Right, b.Far, new Dictionary<string, object?> { ["color"] = color }));
        }
        GroundOverlay.Set(Owner, items);
    }

    public static void End()
    {
        _shaded = "";
        GroundOverlay.Set(Owner, new List<object?>());
    }

    // A lane's own ground, or null where the map has none.
    private static GroundBox? Lane(int player)
    {
        var lane = SquareApi.GetRegion("Lane" + player).Area;
        return lane.Width > 0f ? new GroundBox(lane.BottomLeft.x, lane.BottomLeft.z, lane.TopRight.x, lane.TopRight.z) : null;
    }
}
