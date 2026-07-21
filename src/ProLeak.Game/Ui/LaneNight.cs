using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using ProLeak.Core.Ui;
using UnityEngine;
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
    // The hovered player's own lane, which breathes apart from the night.
    private const string Lit = "night-lit";
    // The map's lanes, numbered as their players.
    private const int MostLanes = 8;
    private static string _shaded = "";
    // The night's renderers, and the pane (as a camera's viewport) that draws none of them.
    private static List<Renderer> _drawn = new();
    private static Rect? _day;
    private static bool _hooked;
    // Whose lane breathes, and since when (unscaled seconds).
    private static int _breathing;
    private static float _breathFrom;
    // Two viewports this close on every side are one pane.
    private const float SamePane = 0.001f;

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
        if (!_hooked)
        {
            _hooked = true;
            Camera.onPreCull += BeforeCull;
        }
        if (hovered != _breathing)
        {
            _breathing = hovered;
            _breathFrom = Time.unscaledTime;
        }
        var breath = HoverLanes.Breath(Time.unscaledTime - _breathFrom);
        GroundOverlay.Fade(Lit, breath, breath, 0f);
        var day = HoverLanes.DayPane(hovered, SpectatorOverview.PaneList()
            .Select(p => (p.Area, Numbers(p.Players), p.King)));
        _day = day is { } d ? new Rect(d.Viewport.X, d.Viewport.Y, d.Viewport.Width, d.Viewport.Height) : null;
        var (glow, senders) = HoverLanes.Of(hovered, playing, p => WatchHud.Defender(System.Convert.ToUInt16(p)), overview: true);
        var tinted = (glow is { } g ? new[] { g } : new int[0]).Concat(senders).Distinct().ToList();
        var cards = GroundCards.Shown().Concat(GroundSwords.Marks()).ToList();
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
        var own = lanes.TryGetValue(hovered, out var mine)
            ? new List<object?> { GroundOverlay.Item("lit", mine.Left, mine.Near, mine.Right, mine.Far, new Dictionary<string, object?>
                { ["color"] = "#" + Snapshot.PlayerProperties[System.Convert.ToUInt16(hovered)].Color.Hex }) }
            : new List<object?>();
        GroundOverlay.Set(Lit, own);
        _drawn = GroundOverlay.Renderers(Owner).Concat(GroundOverlay.Renderers(Lit)).ToList();
    }

    public static void End()
    {
        _shaded = "";
        _day = null;
        _breathing = 0;
        _drawn = new List<Renderer>();
        GroundOverlay.Set(Owner, new List<object?>());
        GroundOverlay.Set(Lit, new List<object?>());
    }

    // A camera is about to draw: the night shows in it unless it draws the pane left in the day.
    private static void BeforeCull(Camera camera)
    {
        if (_drawn.Count == 0) { return; }
        var shown = !(_day is { } day && Same(camera.rect, day));
        foreach (var r in _drawn)
        {
            if (r != null) { r.enabled = shown; }
        }
    }

    private static bool Same(Rect a, Rect b) =>
        Mathf.Abs(a.x - b.x) < SamePane && Mathf.Abs(a.y - b.y) < SamePane && Mathf.Abs(a.width - b.width) < SamePane && Mathf.Abs(a.height - b.height) < SamePane;

    private static IReadOnlyCollection<int> Numbers(IEnumerable<ushort> players) => players.Select(p => System.Convert.ToInt32(p)).ToList();

    // A lane's own ground, or null where the map has none.
    private static GroundBox? Lane(int player)
    {
        var lane = SquareApi.GetRegion("Lane" + player).Area;
        return lane.Width > 0f ? new GroundBox(lane.BottomLeft.x, lane.BottomLeft.z, lane.TopRight.x, lane.TopRight.z) : null;
    }
}
