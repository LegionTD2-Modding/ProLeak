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
    private const float HalfFighter = 0.5f;
    // The line under the lane stands this far below the lane's foot.
    private const float UnderLane = 1.5f;

    /// <summary>
    /// The player's fighters, each on its square of the lane, as ground items, with
    /// <paramref name="bars"/> each hiding the game's bars over its unit (FighterBars), with
    /// <paramref name="types"/> its attack and armor types against the wave in place of its icon
    /// (TypeMarks; Ctrl held), else the legion spells placed on it at its top right, larger with
    /// <paramref name="grown"/> (the mouse on the player's legion). In a
    /// replay's build phase, a player of the team the recording never saw shows the fighters they
    /// set out for the coming wave (PlannedBuilds), without bars. With <paramref name="ground"/>,
    /// the icons lie on the ground under the units (GroundLayers).
    /// </summary>
    public static IEnumerable<object?> Fighters(ushort player)
    {
        var lane = SquareApi.GetRegion("Lane" + player).Area;
        if (lane.Width <= 0f) { yield break; }
        if (HudApi.HudTheme != "day" && PlannedBuilds.For(player, HudApi.GetWaveNumber()) is { } plan)
        {
            foreach (var (px, py, type) in plan)
            {
                var icon = Icon(type);
                if (icon.Length == 0) { continue; }
                yield return GroundOverlay.At("fighter", lane.BottomLeft.x + px, lane.BottomLeft.z + py, 2f * HalfFighter, 2f * HalfFighter,
                    new Dictionary<string, object?> { ["image"] = icon });
            }
            yield break;
        }
        foreach (var kv in Scoreboard.GetGridData(player))
        {
            if (string.IsNullOrEmpty(kv.Value.Image)) { continue; }
            var x = lane.BottomLeft.x + kv.Key.x / CellsPerUnit;
            var z = lane.BottomLeft.z + kv.Key.y / CellsPerUnit;
            yield return GroundOverlay.At("fighter", x, z, 2f * HalfFighter, 2f * HalfFighter, new Dictionary<string, object?> { ["image"] = kv.Value.Image });
        }
    }

    // A unit type's icon as the HUD shows it, or nothing for a type the game does not know.
    private static string Icon(string type)
    {
        try { return aag.Natives.Lib.Misc.CosmeticInfo.GetCosmeticInfo(type).HudIcon ?? ""; }
        catch (Exception e) when (e is ArgumentException || e is KeyNotFoundException || e is NullReferenceException) { return ""; }
    }

    /// <summary>Where the line under the player's lane goes, for the page, or null when no camera shows the lane.</summary>
    public static Dictionary<string, object?>? For(ushort player)
    {
        var lane = SquareApi.GetRegion("Lane" + player).Area;
        if (lane.Width <= 0f || ShowingCamera(lane) is not { } camera) { return null; }
        var under = Screen(camera, lane.Center.x, lane.BottomLeft.z - UnderLane);
        var unit = Square(camera, lane.Center.x, lane.BottomLeft.z);
        return new Dictionary<string, object?>
        {
            ["player"] = Convert.ToInt32(player),
            ["label"] = under is { } l && unit is { } u ? new Dictionary<string, object?> { ["x"] = l.x, ["y"] = l.y, ["w"] = u.x, ["h"] = u.y } : null,
        };
    }

    // A fighter's square around a map point as the camera shows it: its width and height as
    // fractions of the screen's.
    private static Vector2? Square(Camera camera, float x, float z)
    {
        if (Screen(camera, x - HalfFighter, z) is not { } left || Screen(camera, x + HalfFighter, z) is not { } right
            || Screen(camera, x, z - HalfFighter) is not { } near || Screen(camera, x, z + HalfFighter) is not { } far) { return null; }
        return new Vector2(Mathf.Abs(right.x - left.x), Mathf.Abs(near.y - far.y));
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
