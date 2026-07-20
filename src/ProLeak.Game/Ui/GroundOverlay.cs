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
    // Each owner's fade: from, to, when it started (unscaled seconds), how long it lasts; its parts' own colours.
    private static readonly Dictionary<string, (float From, float To, float Start, float Seconds)> Fades = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, List<(Renderer Part, Color Base)>> Parts = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, List<(TMPro.TMP_Text Text, Color Base)>> Texts = new(StringComparer.Ordinal);
    private static MaterialPropertyBlock? _block;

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
        if (Fades.ContainsKey(owner)) { Apply(owner); }
    }

    /// <summary>The owner's items fade from <paramref name="from"/> to <paramref name="to"/> opacity over <paramref name="seconds"/> (0: at once).</summary>
    public static void Fade(string owner, float from, float to, float seconds) => Fades[owner] = (from, to, Time.unscaledTime, seconds);

    /// <summary>The owner's items' opacity now, as its fade has it (1 without one).</summary>
    public static float Opacity(string owner) =>
        Fades.TryGetValue(owner, out var f) ? ProLeak.Core.Ui.FadeCurve.At(f.From, f.To, Time.unscaledTime - f.Start, f.Seconds) : 1f;

    /// <summary>Each frame: the fades under way go on.</summary>
    public static void Tick()
    {
        foreach (var owner in Fades.Keys.ToList())
        {
            Apply(owner);
            var f = Fades[owner];
            if (Time.unscaledTime - f.Start >= f.Seconds && f.To >= 1f) { Fades.Remove(owner); }
        }
    }

    // The owner's quads at the opacity of its fade, each over its own colour.
    private static void Apply(string owner)
    {
        if (!Drawn.TryGetValue(owner, out var drawn)) { return; }
        if (!Parts.TryGetValue(owner, out var parts) || !Texts.TryGetValue(owner, out var texts) || parts.Any(p => p.Part == null)
            || texts.Any(t => t.Text == null) || parts.Count + texts.Count == 0)
        {
            parts = Capture(drawn);
            Parts[owner] = parts;
            texts = drawn.Where(g => g != null).SelectMany(g => g.GetComponentsInChildren<TMPro.TMP_Text>()).Select(t => (t, t.color)).ToList();
            Texts[owner] = texts;
        }
        var alpha = Opacity(owner);
        var block = _block ??= new MaterialPropertyBlock();
        foreach (var (part, color) in parts)
        {
            part.GetPropertyBlock(block);
            block.SetColor("_Color", new Color(color.r, color.g, color.b, color.a * alpha));
            part.SetPropertyBlock(block);
        }
        foreach (var (text, color) in texts) { text.color = new Color(color.r, color.g, color.b, color.a * alpha); }
    }

    private static List<(Renderer, Color)> Capture(List<GameObject> drawn)
    {
        var block = _block ??= new MaterialPropertyBlock();
        var parts = new List<(Renderer, Color)>();
        // A text's renderer draws its own colours: the text fades through its colour.
        foreach (var renderer in drawn.Where(g => g != null).SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()).Where(r => r.GetComponent<TMPro.TMP_Text>() == null))
        {
            renderer.GetPropertyBlock(block);
            parts.Add((renderer, block.GetColor("_Color")));
        }
        return parts;
    }

    /// <summary>The renderers of <paramref name="owner"/>'s items drawn now.</summary>
    public static List<Renderer> Renderers(string owner) =>
        Drawn.TryGetValue(owner, out var drawn) ? drawn.Where(g => g != null).SelectMany(g => g.GetComponentsInChildren<Renderer>()).ToList() : new List<Renderer>();

    /// <summary>Every owner's items go.</summary>
    public static void Clear()
    {
        foreach (var owner in Sent.Keys.ToList()) { Remove(owner); }
    }

    private static void Remove(string owner)
    {
        Sent.Remove(owner);
        Parts.Remove(owner);
        Texts.Remove(owner);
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

    /// <summary>
    /// An item as <see cref="Item"/> lays one, flat at <paramref name="level"/> (map height) rather
    /// than on the ground under it: for a box reaching past the map, whose ground has no height.
    /// </summary>
    public static Dictionary<string, object?> Flat(string kind, float left, float near, float right, float far, float level, Dictionary<string, object?> data) => new()
    {
        ["kind"] = kind, ["width"] = right - left, ["height"] = far - near, ["opacity"] = 1f, ["data"] = data,
        ["corners"] = new List<object?>
        {
            new List<object?> { left, level, far }, new List<object?> { right, level, far },
            new List<object?> { right, level, near }, new List<object?> { left, level, near },
        },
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
