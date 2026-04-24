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
    private static readonly Dictionary<string, string> Sent = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, List<GameObject>> Drawn = new(StringComparer.Ordinal);

    /// <summary>The items of <paramref name="owner"/>, in place of its earlier ones (none: it draws nothing).</summary>
    public static void Set(string owner, IReadOnlyList<object?> items)
    {
        var json = ProLeak.Core.Text.Json.Write(items);
        if (Sent.TryGetValue(owner, out var was) && was == json && Drawn.TryGetValue(owner, out var drawn) && drawn.All(g => g != null)) { return; }
        if (items.Count == 0 && !Sent.ContainsKey(owner)) { return; }
        Remove(owner);
        if (items.Count == 0) { return; }
        Sent[owner] = json;
        Drawn[owner] = items.OfType<IReadOnlyDictionary<string, object?>>().Select(GroundArt.Draw).Where(g => g != null).Select(g => g!).ToList();
    }

    /// <summary>Every owner's items go.</summary>
    public static void Clear()
    {
        foreach (var owner in Sent.Keys.ToList()) { Remove(owner); }
    }

    private static void Remove(string owner)
    {
        Sent.Remove(owner);
        if (!Drawn.TryGetValue(owner, out var drawn)) { return; }
        Drawn.Remove(owner);
        foreach (var go in drawn.Where(g => g != null)) { UnityEngine.Object.Destroy(go); }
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
}
