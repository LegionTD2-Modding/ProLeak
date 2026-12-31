using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Assets.Api;
using ProLeak.Core.Ui;
using ProLeak.Game.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// Plugins' lines on the map's ground (GroundMarks of kind line): each a thin strip from a unit or a
/// map point to another, or to the first unit's attack target, laid again each frame where its ends
/// stand, so it follows units as they walk, at the ground's height all along. Its far end may also be what the mouse points at, and it
/// may go around the map's walls as an ordered unit walks (WalkPaths). It lies under the units, as
/// the name cards do, and hides while an end is missing (a unit dead or not shown, no target, the
/// mouse over the HUD) or out of the unit's reach. Main thread.
/// </summary>
internal static class GroundLines
{
    private const float Lift = 0.05f;
    // Above the king's platform, whose ornaments stand up to 0.25 over the ground units walk on.
    private const float ClearOfFloors = 0.3f;
    // The ground's height is read at least this often along a line, in map units.
    private const float HeightEvery = 1f;

    private sealed class Line
    {
        public IReadOnlyDictionary<string, object?> From = new Dictionary<string, object?>();
        public IReadOnlyDictionary<string, object?> To = new Dictionary<string, object?>();
        public float Width;
        public GameObject? Strip;
        // The way of a line around the walls.
        public WalkPaths.Way? Way;
        public Mesh? Mesh;
    }

    private static WalkPaths? _paths;
    private static bool _warned;

    /// <summary>Why ways around the walls cannot be found, reported once.</summary>
    public static event Action<string>? Problem;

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
        line.Mesh = new Mesh { name = "ProLeak.Ground.Path" };
        line.Mesh.MarkDynamic();
        line.Strip.GetComponent<MeshFilter>().sharedMesh = line.Mesh;
        if (data.TryGetValue("walls", out var w) && w is true) { line.Way = new WalkPaths.Way(); }
        Lines[handle] = line;
        Place(line);
    }

    public static void Remove(long handle)
    {
        if (!Lines.TryGetValue(handle, out var line)) { return; }
        Lines.Remove(handle);
        if (line.Strip != null) { UnityEngine.Object.Destroy(line.Strip); }
        if (line.Mesh != null) { UnityEngine.Object.Destroy(line.Mesh); }
    }

    public static void Clear()
    {
        foreach (var handle in new List<long>(Lines.Keys)) { Remove(handle); }
        // The next game may be on another map.
        _paths = null;
    }

    /// <summary>Each frame: every line goes where its ends stand now.</summary>
    public static void Tick()
    {
        foreach (var line in Lines.Values) { Place(line); }
    }

    private static void Place(Line line)
    {
        if (line.Strip == null || line.Mesh == null) { return; }
        if (End(line.From, null) is not { } a || End(line.To, Unit(line.From)) is not { } b)
        {
            line.Strip.SetActive(false);
            return;
        }
        // From where its first end stands, straight to the other or through the turns of its way.
        var points = new List<(float X, float Z)> { (a.x, a.z) };
        if (line.Way == null) { points.Add((b.x, b.z)); }
        else
        {
            var (radius, air) = Body(Unit(line.From));
            Paths.Look(line.Way, a.x, a.z, radius, air, b.x, b.z);
            if (line.Way.Points is { } turns) { points.AddRange(turns); }
        }
        var (corners, triangles) = Ribbon.Of(Ribbon.Split(points, HeightEvery), line.Width);
        if (corners.Count == 0)
        {
            line.Strip.SetActive(false);
            return;
        }
        // Raised toward the camera, which leaves it where it lies on the screen.
        var eye = Camera.main is { } camera && camera != null ? camera.transform.position : Vector3.zero;
        line.Mesh.Clear();
        line.Mesh.vertices = corners.Select(c =>
        {
            var (x, y, z) = GroundSight.Raise((c.X, EnvironmentApi.GetRenderPosition(new Point(c.X, c.Z)).y, c.Z), (eye.x, eye.y, eye.z), ClearOfFloors);
            return new Vector3(x, y, z);
        }).ToArray();
        line.Mesh.uv = new Vector2[corners.Count];
        line.Mesh.triangles = triangles.ToArray();
        line.Mesh.RecalculateBounds();
        line.Strip.SetActive(true);
    }

    private static WalkPaths Paths => _paths ??= new WalkPaths(ReadWalls, Failed);

    // How wide a unit is and whether it flies; a small walking one for a line from a map point.
    private static (float Radius, bool Air) Body(short? unit)
    {
        var properties = unit is { } id && GameWorld.UnitSlot(id) ? Snapshot.UnitProperties[id] : null;
        return ((properties?.Size ?? Size.Default).Radius, properties?.MoveType == MoveType.Air);
    }

    /// <summary>Whether a living unit can walk to a map point around the walls: where a line that goes around them shows.</summary>
    public static bool Reaches(short unit, float x, float z)
    {
        if (Feet(unit) is not { } at) { return false; }
        var (radius, air) = Body(unit);
        return Paths.Reaches(at.x, at.z, radius, air, x, z);
    }

    // The walls of the map loaded now, as the game keeps them.
    private static ProLeak.Server.WallGrid ReadWalls() => WalkPaths.Grid(
        (x, z) => (SquareApi.GetSquareFlags(new Point(x, z)) & SquareFlag.BlocksGround) != 0,
        (x, z) => (SquareApi.GetSquareFlags(new Point(x, z)) & SquareFlag.BlocksAir) != 0);

    // Heard away from the frame.
    private static void Failed(string problem)
    {
        if (_warned) { return; }
        _warned = true;
        Problem?.Invoke(problem);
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

    // Where an end stands in the scene now, or null: a unit shown, a map point, the target of the
    // line's first unit (`owner`), or the unit or ground under the mouse.
    private static Vector3? End(IReadOnlyDictionary<string, object?> end, short? owner)
    {
        if (end.ContainsKey("target"))
        {
            if (owner is not { } unit || !GameWorld.UnitSlot(unit)) { return null; }
            return Feet(Snapshot.UnitProperties[unit].AttackTarget.Get());
        }
        if (end.ContainsKey("mouse")) { return MouseAim.Now is var aim && aim.Unit >= 0 ? Feet(aim.Unit) : aim.Ground; }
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
