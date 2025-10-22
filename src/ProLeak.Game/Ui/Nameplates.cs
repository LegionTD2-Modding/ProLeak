using System.Collections.Generic;
using ProLeak.Core.Ui;
using TMPro;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>TextMeshPro labels that follow units or sit at a map point. Main thread.</summary>
internal sealed class Nameplates
{
    private const float BaseFontSize = 4f;

    private readonly NameplateRegistry _registry = new();
    private readonly Dictionary<long, GameObject> _objects = new();

    // Labels stay unparented so a unit's scale never resizes them; Face() finds each unit again
    // every frame and moves its label above it.
    private readonly Dictionary<long, Follow> _follow = new();

    // Units the game killed since they were last activated: a wave fighter's label hides at once
    // instead of waiting for the body to go.
    private readonly HashSet<short> _dead = new();
    private int _traced;

    /// <summary>Raised with each handle the game's own events removed (death, sale, a new unit on the id).</summary>
    public event System.Action<long>? Gone;

    /// <summary>Receives the first few anchor lookups, so a log shows what labels follow.</summary>
    public System.Action<string>? Trace { get; set; }

    private void Note(short unit, World.AnchorKind kind, string what)
    {
        if (Trace == null || _traced >= 8) { return; }
        _traced++;
        Trace($"nameplate on unit {unit}: {what} {kind}");
    }

    private struct Follow
    {
        public short Unit;
        public Transform? Anchor;
        public World.AnchorKind Kind;
        public float Lift;
        public float Spacing;   // health bar pixels between the top of the bar and the label
        public RectTransform[]? Bar;
        public TextMeshPro? Text;
    }

    private static readonly Vector3[] Corners = new Vector3[4];

    public long Add(string owner, short unit, string text, string color, float size, bool nameSuffix, float spacing)
    {
        // The game announces a tower (unit.built) before it builds the model, so a label for a
        // unit without a model yet waits hidden and appears with it.
        if (!World.GameWorld.UnitSlot(unit)) { return 0; }
        var anchor = World.GameWorld.LabelAnchor(unit, out var kind);
        var handle = _registry.Add(owner, unit, text, color, nameSuffix);
        var f = new Follow { Unit = unit, Anchor = anchor, Kind = kind, Lift = anchor != null ? Lift(anchor, kind) : 0f, Spacing = spacing };
        if (anchor != null) { f.Bar = BarOf(anchor, kind); }
        var go = Create(Vector3.zero, text, color, size);
        f.Text = go.GetComponent<TextMeshPro>();
        if (anchor != null) { go.transform.position = Place(anchor, f, Camera.main, f.Text); }
        if (anchor == null) { go.SetActive(false); }
        else { Note(unit, kind, f.Bar != null ? $"measures {f.Bar.Length} health bar parts, follows" : "follows"); }
        _objects[handle] = go;
        _follow[handle] = f;
        return handle;
    }

    public long AddWorld(string owner, float x, float z, string text, string color, float size)
    {
        var handle = _registry.Add(owner, -1, text, color);
        _objects[handle] = Create(new Vector3(x, 2f, z), text, color, size);
        return handle;
    }

    public void SetText(long handle, string text)
    {
        _registry.SetText(handle, text);
        if (_objects.TryGetValue(handle, out var go) && go != null) { go.GetComponent<TextMeshPro>().text = text; }
    }

    public void SetStyle(long handle, string? color, float? size, float? spacing)
    {
        if (!_objects.TryGetValue(handle, out var go) || go == null) { return; }
        var tmp = go.GetComponent<TextMeshPro>();
        if (color != null && ColorUtility.TryParseHtmlString(color, out var c)) { tmp.color = c; }
        if (size.HasValue) { tmp.fontSize = BaseFontSize * size.Value; }
        if (spacing.HasValue && _follow.TryGetValue(handle, out var f))
        {
            f.Spacing = spacing.Value;
            _follow[handle] = f;
        }
    }

    public void Remove(long handle)
    {
        _registry.Remove(handle);
        _follow.Remove(handle);
        if (_objects.TryGetValue(handle, out var go))
        {
            _objects.Remove(handle);
            if (go != null) { Object.Destroy(go); }
        }
    }

    private void Drop(long handle)
    {
        Remove(handle);
        Gone?.Invoke(handle);
    }

    /// <summary>The selected unit's name with any name-suffix plate on it or on its tower.</summary>
    public string DecorateName(string name, short unit) => _registry.DecorateName(name, unit, World.GameWorld.TowerOf(unit));

    // The game also activates a unit as "new" when it upgrades and on every visibility resync, so
    // activation never removes a label: only a death or a removal does.
    public void OnUnitActivated(short unit)
    {
        _dead.Remove(unit);
    }

    public void OnUnitDied(short unit)
    {
        _dead.Add(unit);
        foreach (var h in _registry.OnUnitDied(unit)) { Drop(h); }
    }

    /// <summary>Moves labels above their units and turns them to the camera; called from the frame pump.</summary>
    public void Face()
    {
        var cam = Camera.main;
        List<long>? destroyed = null;
        foreach (var kv in _objects)
        {
            var go = kv.Value;
            if (go == null)
            {
                // Destroyed with its scene (a world-text label after a game ends).
                (destroyed ??= new List<long>()).Add(kv.Key);
                continue;
            }
            if (_follow.TryGetValue(kv.Key, out var f))
            {
                var anchor = World.GameWorld.LabelAnchor(f.Unit, out var kind, out var shown);
                if (anchor == null || _dead.Contains(shown))
                {
                    if (go.activeSelf) { go.SetActive(false); }
                    continue;
                }
                if (!go.activeSelf) { go.SetActive(true); }
                if (anchor != f.Anchor)
                {
                    Note(f.Unit, kind, shown == f.Unit ? "unit visual rebuilt, now follows" : $"follows fighter {shown} at");
                    f.Anchor = anchor;
                    f.Kind = kind;
                    f.Lift = Lift(anchor, kind);
                    f.Bar = BarOf(anchor, kind);
                    _follow[kv.Key] = f;
                }
                go.transform.position = Place(anchor, f, cam, f.Text);
            }
            if (cam != null) { go.transform.rotation = cam.transform.rotation; }
        }
        if (destroyed == null) { return; }
        foreach (var h in destroyed) { Drop(h); }
    }

    // The health bar is drawn on a world canvas the game scales with the camera height. The label
    // takes the same scale and sits the spacing (in the canvas's pixels) above the bar's top edge,
    // so it grows and shrinks with the bar as if it were part of it.
    private static Vector3 Place(Transform anchor, Follow f, Camera? cam, TextMeshPro? text)
    {
        var at = anchor.position + new Vector3(0, f.Lift, 0);
        if (cam == null) { return at; }
        var up = cam.transform.up;
        var canvas = f.Bar != null ? anchor.lossyScale.y : 0f;
        var scale = System.Convert.ToSingle(NameplateLayout.LabelScale(canvas));
        if (text != null) { text.transform.localScale = new Vector3(scale, scale, scale); }
        var half = text != null ? text.bounds.extents.y * scale : 0f;
        var above = NameplateLayout.CentreAboveBar(f.Spacing, canvas > 0 ? canvas : NameplateLayout.ReferenceCanvasScale, half);
        return BarTop(f.Bar, at, up) + up * System.Convert.ToSingle(above);
    }

    // The visible parts of a health bar (the bar and its frame), or null for other anchors.
    private static RectTransform[]? BarOf(Transform anchor, World.AnchorKind kind)
    {
        if (kind != World.AnchorKind.Lifebar) { return null; }
        var rects = new List<RectTransform>();
        foreach (var r in anchor.GetComponentsInChildren<RectTransform>(true))
        {
            if (r.transform != anchor) { rects.Add(r); }
        }
        return rects.ToArray();
    }

    // The point on the bar's top edge above the anchor, along the camera's up; the anchor itself
    // when there is no bar.
    private static Vector3 BarTop(RectTransform[]? bar, Vector3 at, Vector3 up)
    {
        if (bar == null) { return at; }
        var top = float.NegativeInfinity;
        foreach (var r in bar)
        {
            if (r == null || !r.gameObject.activeInHierarchy) { continue; }
            r.GetWorldCorners(Corners);
            foreach (var c in Corners) { top = Mathf.Max(top, Vector3.Dot(c - at, up)); }
        }
        return float.IsNegativeInfinity(top) ? at : at + up * top;
    }

    private static float Lift(Transform anchor, World.AnchorKind kind) => kind switch
    {
        World.AnchorKind.Lifebar => 0f,
        World.AnchorKind.Overhead => 0.5f,
        World.AnchorKind.Head => 0.6f,
        _ => TopOf(anchor) + 0.4f,
    };

    // Height of the unit's visible top above its origin.
    private static float TopOf(Transform unit)
    {
        var top = 0f;
        foreach (var r in unit.GetComponentsInChildren<MeshRenderer>()) { top = Above(r, unit, top); }
        foreach (var r in unit.GetComponentsInChildren<SkinnedMeshRenderer>()) { top = Above(r, unit, top); }
        return top > 0f ? Mathf.Min(top, 6f) : 1.2f;
    }

    private static float Above(Renderer r, Transform unit, float top) =>
        r.enabled ? Mathf.Max(top, r.bounds.max.y - unit.position.y) : top;

    private static GameObject Create(Vector3 position, string text, string color, float size)
    {
        var go = new GameObject("ProLeak.Nameplate");
        go.transform.position = position;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = BaseFontSize * size;
        tmp.alignment = TextAlignmentOptions.Center;
        if (ColorUtility.TryParseHtmlString(string.IsNullOrEmpty(color) ? "#ffffff" : color, out var c)) { tmp.color = c; }
        return go;
    }
}
