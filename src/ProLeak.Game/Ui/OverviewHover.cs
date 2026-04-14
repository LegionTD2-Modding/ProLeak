using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using Assets.Features.Gameplay;
using Assets.Features.Hud;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// What a watched game shows over a player's lane while the mouse rests on their name: their
/// fighters as the scoreboard's grid (Tab) shows them, each laid on its square of the lane
/// (<see cref="GroundOverlay"/>).
/// </summary>
internal static class OverviewHover
{
    // A fighter stands on two by two grid cells, centred on its place.
    private const float CellsPerUnit = 2f;
    private const float FighterUnits = 1f;
    // The line under the lane stands this far below the lane's foot.
    private const float UnderLane = 1.5f;

    /// <summary>Where the line under the player's lane goes, for the page, or null when no camera shows the lane.</summary>
    public static Dictionary<string, object?>? For(ushort player)
    {
        var lane = SquareApi.GetRegion("Lane" + player).Area;
        if (lane.Width <= 0f || ShowingCamera(lane) is not { } camera) { return null; }
        var cells = new List<object?>();
        foreach (var kv in Scoreboard.GetGridData(player))
        {
            if (string.IsNullOrEmpty(kv.Value.Image)) { continue; }
            var x = lane.BottomLeft.x + kv.Key.x / CellsPerUnit;
            var z = lane.BottomLeft.z + kv.Key.y / CellsPerUnit;
            if (Screen(camera, x, z) is not { } at) { continue; }
            var size = Screen(camera, x + FighterUnits, z) is { } right ? Mathf.Abs(right.x - at.x) : 0f;
            cells.Add(new Dictionary<string, object?> { ["x"] = at.x, ["y"] = at.y, ["size"] = size, ["image"] = kv.Value.Image });
        }
        var label = Screen(camera, lane.Center.x, lane.BottomLeft.z - UnderLane);
        var mercenaries = new List<object?>();
        foreach (var box in Scoreboard.GetBottomBoxData(player).Values)
        {
            mercenaries.Add(new Dictionary<string, object?> { ["image"] = box.Image, ["amount"] = box.Amount, ["queued"] = false });
        }
        if (player < UnitPurchasingQueues.AlliedMercenaryQueueCounts.Length && UnitPurchasingQueues.AlliedMercenaryQueueCounts[player] is { } queued)
        {
            foreach (var kv in queued)
            {
                string icon = MapApi.Get("units", kv.Key, "iconpath");
                mercenaries.Add(new Dictionary<string, object?> { ["image"] = icon, ["amount"] = kv.Value, ["queued"] = true });
            }
        }
        return new Dictionary<string, object?>
        {
            ["op"] = "overview.hover", ["id"] = "core/overview", ["player"] = Convert.ToInt32(player), ["cells"] = cells,
            ["label"] = label is { } l ? new Dictionary<string, object?> { ["x"] = l.x, ["y"] = l.y } : null,
            ["decision"] = Convert.ToInt32(HudAutosend.GetPlayerSendDecision(player)), ["mercenaries"] = mercenaries,
        };
    }

    // The camera whose part of the screen shows the lane's middle: the game camera, its split
    // camera, or a pane.
    private static Camera? ShowingCamera(Rectangle lane)
    {
        foreach (var camera in Camera.allCameras.Where(c => c.enabled && c.cullingMask != ScreenPanes.LifebarLayer).OrderByDescending(c => c.depth))
        {
            if (camera.orthographic || camera.targetTexture != null) { continue; }
            var p = camera.WorldToScreenPoint(EnvironmentApi.GetRenderPosition(lane.Center));
            if (p.z > 0f && camera.pixelRect.Contains(new Vector2(p.x, p.y)) && Seen(camera)) { return camera; }
        }
        return null;
    }

    // A camera that draws the map: the game camera, its split camera, or a pane.
    private static bool Seen(Camera camera) =>
        camera == GameCamera.DebugMainCameraComponent || camera.name == "SplitCamera" || camera.name.StartsWith("ProLeakPane", StringComparison.Ordinal);

    // A map point on the screen, as fractions from its top-left corner; null when behind the camera.
    private static Vector2? Screen(Camera camera, float x, float z)
    {
        var p = camera.WorldToScreenPoint(EnvironmentApi.GetRenderPosition(new Point(x, z)));
        if (p.z <= 0f) { return null; }
        return new Vector2(p.x / UnityEngine.Screen.width, 1f - p.y / UnityEngine.Screen.height);
    }
}
