using System.Collections.Generic;
using ProLeak.Core.Ui;
using TMPro;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>TextMeshPro labels that follow units or sit at a map point. Main thread.</summary>
internal sealed class Nameplates
{
    private readonly NameplateRegistry _registry = new();
    private readonly Dictionary<long, GameObject> _objects = new();

    // Labels stay unparented so a unit's scale never resizes them; Face() finds each unit again
    // every frame and moves its label above it.
    private readonly Dictionary<long, Follow> _follow = new();
    private int _traced;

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
        public float Lift;
        public float Offset;
    }

    public long Add(string owner, short unit, string text, string color, float size, bool nameSuffix, float offset)
    {
        var anchor = World.GameWorld.LabelAnchor(unit, out var kind);
        if (anchor == null) { return 0; }
        var handle = _registry.Add(owner, unit, text, color, nameSuffix);
        var lift = Lift(anchor, kind);
        Note(unit, kind, "follows");
        _objects[handle] = Create(anchor.position + new Vector3(0, lift + offset, 0), text, color, size);
        _follow[handle] = new Follow { Unit = unit, Anchor = anchor, Lift = lift, Offset = offset };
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

    /// <summary>The selected unit's name with any name-suffix plate on it or on its tower.</summary>
    public string DecorateName(string name, short unit) => _registry.DecorateName(name, unit, World.GameWorld.TowerOf(unit));

    public void OnUnitActivated(short unit, bool newUnit)
    {
        foreach (var h in _registry.OnUnitActivated(unit, newUnit)) { Remove(h); }
    }

    public void OnUnitDied(short unit)
    {
        foreach (var h in _registry.OnUnitDied(unit)) { Remove(h); }
    }

    /// <summary>Moves labels above their units and turns them to the camera; called from the frame pump.</summary>
    public void Face()
    {
        var cam = Camera.main;
        foreach (var kv in _objects)
        {
            var go = kv.Value;
            if (go == null) { continue; }
            if (_follow.TryGetValue(kv.Key, out var f))
            {
                var anchor = World.GameWorld.LabelAnchor(f.Unit, out var kind);
                if (anchor == null)
                {
                    if (go.activeSelf) { go.SetActive(false); }
                    continue;
                }
                if (!go.activeSelf) { go.SetActive(true); }
                if (anchor != f.Anchor)
                {
                    Note(f.Unit, kind, "unit visual rebuilt, now follows");
                    f = new Follow { Unit = f.Unit, Anchor = anchor, Lift = Lift(anchor, kind), Offset = f.Offset };
                    _follow[kv.Key] = f;
                }
                go.transform.position = anchor.position + new Vector3(0, f.Lift + f.Offset, 0);
            }
            if (cam != null) { go.transform.rotation = cam.transform.rotation; }
        }
    }

    private static float Lift(Transform anchor, World.AnchorKind kind) => kind switch
    {
        World.AnchorKind.Overhead => 1.0f,   // the health bar sits on the overhead point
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
        tmp.fontSize = 4f * size;
        tmp.alignment = TextAlignmentOptions.Center;
        if (ColorUtility.TryParseHtmlString(string.IsNullOrEmpty(color) ? "#ffffff" : color, out var c)) { tmp.color = c; }
        return go;
    }
}
