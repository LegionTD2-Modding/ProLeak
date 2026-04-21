using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using Assets.Features.Gameplay;
using UnityEngine;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// Things drawn on the map's ground (<see cref="GroundArt"/>): each a box laid on a rectangle of
/// the ground, in the scene itself, so every camera that shows that ground (the game camera, its
/// split camera, the overview's panes) shows it in place as it moves. Each owner's items are drawn
/// again when they change, and can fade in or out together. Main thread.
/// </summary>
internal static class GroundOverlay
{
    private const string Id = "core/ground";

    private static readonly Dictionary<string, string> Sent = new(StringComparer.Ordinal);
    private static string _cameras = "";

    /// <summary>A message for the game's page (JSON).</summary>
    public static event Action<string>? ToUi;

    /// <summary>Each frame something is drawn: the cameras' views, when they changed.</summary>
    public static void Tick()
    {
        if (Sent.Count == 0) { return; }
        var cameras = Camera.allCameras.Where(Draws).OrderBy(c => c == GameCamera.DebugMainCameraComponent ? "" : c.name, StringComparer.Ordinal)
            .Select<Camera, object?>(View).ToList();
        var json = Json(new Dictionary<string, object?> { ["op"] = "ground.cameras", ["id"] = Id, ["cameras"] = cameras });
        if (json == _cameras) { return; }
        _cameras = json;
        ToUi?.Invoke(json);
    }

    /// <summary>The items of <paramref name="owner"/>, in place of its earlier ones (none: it draws nothing).</summary>
    public static void Set(string owner, IReadOnlyList<object?> items)
    {
        var json = Json(new Dictionary<string, object?> { ["op"] = "ground.items", ["id"] = Id, ["owner"] = owner, ["items"] = items });
        if (Sent.TryGetValue(owner, out var was) && was == json) { return; }
        if (items.Count == 0 && !Sent.ContainsKey(owner)) { return; }
        if (items.Count == 0) { Sent.Remove(owner); } else { Sent[owner] = json; }
        _cameras = "";
        ToUi?.Invoke(json);
    }

    /// <summary>Every owner's items go.</summary>
    public static void Clear()
    {
        foreach (var owner in Sent.Keys.ToList()) { Set(owner, Array.Empty<object?>()); }
        _cameras = "";
    }

    /// <summary>
    /// An item of <paramref name="kind"/> laid on the ground from (<paramref name="left"/>,
    /// <paramref name="near"/>) to (<paramref name="right"/>, <paramref name="far"/>) in map units,
    /// its box's top edge on the far side.
    /// </summary>
    public static Dictionary<string, object?> Item(string kind, float left, float near, float right, float far, Dictionary<string, object?> data,
        float opacity = 1f) => new()
    {
        ["kind"] = kind, ["width"] = right - left, ["height"] = far - near, ["opacity"] = opacity, ["data"] = data,
        ["corners"] = new List<object?> { Corner(left, far), Corner(right, far), Corner(right, near), Corner(left, near) },
    };

    /// <summary>An item centred on a map point, <paramref name="width"/> by <paramref name="depth"/> map units.</summary>
    public static Dictionary<string, object?> At(string kind, float x, float z, float width, float depth, Dictionary<string, object?> data,
        float opacity = 1f) => Item(kind, x - width / 2f, z - depth / 2f, x + width / 2f, z + depth / 2f, data, opacity);

    private static List<object?> Corner(float x, float z)
    {
        var p = EnvironmentApi.GetRenderPosition(new Point(x, z));
        return new List<object?> { p.x, p.y, p.z };
    }

    // A camera that draws the map: the game camera, its split camera, or a pane.
    private static bool Draws(Camera c) => c.enabled && !c.orthographic && c.targetTexture == null
        && (c == GameCamera.DebugMainCameraComponent || c.name == "SplitCamera" || c.name.StartsWith("ProLeakPane", StringComparison.Ordinal))
        && c.cullingMask != ScreenPanes.LifebarLayer;

    // Its part of the screen from the top-left corner, and map to clip space (row-major).
    private static Dictionary<string, object?> View(Camera c)
    {
        var m = c.projectionMatrix * c.worldToCameraMatrix;
        var r = c.rect;
        var values = new List<object?>();
        for (var row = 0; row < 4; row++)
        {
            for (var col = 0; col < 4; col++) { values.Add(Math.Round(m[row, col], 5)); }
        }
        return new Dictionary<string, object?> { ["rect"] = new List<object?> { r.x, 1f - r.y - r.height, r.width, r.height }, ["m"] = values };
    }

    private static string Json(Dictionary<string, object?> message) => ProLeak.Core.Text.Json.Write(message);
}
