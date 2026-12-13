using System;
using System.Collections.Generic;
using System.Globalization;
using Assets.Api;
using ProLeak.Core.Ui;
using ProLeak.Game.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// Plugins' lines on the map's ground (GroundMarks of kind line): each a thin strip from a unit or a
/// map point to another, or to the first unit's attack target, laid again each frame where its ends
/// stand, so it follows units as they walk. It lies under the units, as the name cards do, and
/// hides while an end is missing (a unit dead or not shown, no target). Main thread.
/// </summary>
internal static class GroundLines
{
    private const float Lift = 0.05f;

    private sealed class Line
    {
        public IReadOnlyDictionary<string, object?> From = new Dictionary<string, object?>();
        public IReadOnlyDictionary<string, object?> To = new Dictionary<string, object?>();
        public float Width;
        public GameObject? Strip;
    }

    private static readonly Dictionary<long, Line> Lines = new();
    private static Mesh? _strip;
    private static MaterialPropertyBlock? _block;

    public static void Add(long handle, Dictionary<string, object?> data, float width, float opacity)
    {
        var line = new Line
        {
            From = data.TryGetValue("from", out var f) && f is IReadOnlyDictionary<string, object?> from ? from : new Dictionary<string, object?>(),
            To = data.TryGetValue("to", out var t) && t is IReadOnlyDictionary<string, object?> to ? to : new Dictionary<string, object?>(),
            Width = width,
        };
        var color = data.TryGetValue("color", out var c) && c is string hex && ColorUtility.TryParseHtmlString(hex, out var parsed) ? parsed : Color.white;
        line.Strip = NewStrip(color with { a = color.a * Mathf.Clamp01(opacity) });
        Lines[handle] = line;
        Place(line);
    }

    public static void Remove(long handle)
    {
        if (!Lines.TryGetValue(handle, out var line)) { return; }
        Lines.Remove(handle);
        if (line.Strip != null) { UnityEngine.Object.Destroy(line.Strip); }
    }

    public static void Clear()
    {
        foreach (var handle in new List<long>(Lines.Keys)) { Remove(handle); }
    }

    /// <summary>Each frame: every line goes where its ends stand now.</summary>
    public static void Tick()
    {
        foreach (var line in Lines.Values) { Place(line); }
    }

    private static void Place(Line line)
    {
        if (line.Strip == null) { return; }
        var from = End(line.From, null);
        var to = from == null ? null : End(line.To, Unit(line.From));
        Lay(line.Strip, from, to, line.Width);
    }

    /// <summary>
    /// Lays <paramref name="strip"/> flat on the ground from <paramref name="from"/> to
    /// <paramref name="to"/>, <paramref name="width"/> wide, or hides it while an end is missing or
    /// both ends stand on one spot.
    /// </summary>
    internal static void Lay(GameObject strip, Vector3? from, Vector3? to, float width)
    {
        if (from is not { } a || to is not { } b || (new Vector2(b.x - a.x, b.z - a.z)).sqrMagnitude < 1e-6f)
        {
            strip.SetActive(false);
            return;
        }
        var dx = b.x - a.x;
        var dz = b.z - a.z;
        var length = Mathf.Sqrt(dx * dx + dz * dz);
        var t = strip.transform;
        t.position = new Vector3((a.x + b.x) / 2f, Mathf.Max(a.y, b.y) + Lift, (a.z + b.z) / 2f);
        // The strip lies flat (as GroundArt lays its boxes), its length along the line.
        t.rotation = Quaternion.Euler(0f, Mathf.Atan2(-dz, dx) * Mathf.Rad2Deg, 0f) * Quaternion.Euler(90f, 0f, 0f);
        t.localScale = new Vector3(length, width, 1f);
        strip.SetActive(true);
    }

    // Where an end stands in the scene now, or null: a unit shown, a map point, or the target of the
    // line's first unit (`owner`).
    private static Vector3? End(IReadOnlyDictionary<string, object?> end, short? owner)
    {
        if (end.ContainsKey("target"))
        {
            if (owner is not { } unit || !GameWorld.UnitSlot(unit)) { return null; }
            return Feet(Snapshot.UnitProperties[unit].AttackTarget.Get());
        }
        if (Unit(end) is { } id) { return Feet(id); }
        if (end.TryGetValue("x", out var x) && end.TryGetValue("z", out var z))
        {
            var p = EnvironmentApi.GetRenderPosition(new Point(Convert.ToSingle(x, CultureInfo.InvariantCulture), Convert.ToSingle(z, CultureInfo.InvariantCulture)));
            return new Vector3(p.x, p.y, p.z);
        }
        return null;
    }

    private static short? Unit(IReadOnlyDictionary<string, object?> end) =>
        end.TryGetValue("unit", out var u) && u != null ? Convert.ToInt16(u, CultureInfo.InvariantCulture) : null;

    private static Vector3? Feet(short id) =>
        id >= 0 && GameWorld.IsAlive(id) && GameWorld.UnitObject(id) is { } unit ? unit.Container.transform.position : null;

    /// <summary>A new strip of <paramref name="color"/> on the lines' ground layer, hidden until laid.</summary>
    internal static GameObject NewStrip(Color color)
    {
        var go = new GameObject("ProLeak.Ground.line");
        go.AddComponent<MeshFilter>().sharedMesh = Strip();
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = GroundArt.FlatMaterial(GroundLayers.Of("line"));
        var block = _block ??= new MaterialPropertyBlock();
        block.Clear();
        block.SetTexture("_MainTex", Texture2D.whiteTexture);
        block.SetColor("_Color", color);
        r.SetPropertyBlock(block);
        go.SetActive(false);
        return go;
    }

    // A unit square centred on its origin.
    private static Mesh Strip()
    {
        if (_strip != null) { return _strip; }
        _strip = new Mesh { name = "ProLeak.Ground.Strip" };
        _strip.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
        _strip.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
        _strip.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        _strip.RecalculateBounds();
        return _strip;
    }
}
