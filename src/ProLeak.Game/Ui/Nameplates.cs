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
    private readonly Dictionary<long, (Transform Target, float Height)> _follow = new();

    public long Add(string owner, short unit, string text, string color, float size)
    {
        var parent = World.GameWorld.UnitTransform(unit);
        if (parent == null) { return 0; }
        var handle = _registry.Add(owner, unit, text, color);
        var height = TopOf(parent) + 0.4f;
        _objects[handle] = Create(parent.position + new Vector3(0, height, 0), text, color, size);
        _follow[handle] = (parent, height);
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
        List<long>? gone = null;
        foreach (var kv in _objects)
        {
            var go = kv.Value;
            if (go == null) { continue; }
            if (_follow.TryGetValue(kv.Key, out var f))
            {
                if (f.Target == null)
                {
                    (gone ??= new List<long>()).Add(kv.Key);
                    continue;
                }
                go.transform.position = f.Target.position + new Vector3(0, f.Height, 0);
            }
            if (cam != null) { go.transform.rotation = cam.transform.rotation; }
        }
        if (gone == null) { return; }
        foreach (var h in gone) { Remove(h); }
    }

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
