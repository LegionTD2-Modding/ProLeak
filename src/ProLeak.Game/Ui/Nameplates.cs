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

    public long Add(string owner, short unit, string text, string color, float size)
    {
        var parent = World.GameWorld.UnitTransform(unit);
        if (parent == null) { return 0; }
        var handle = _registry.Add(owner, unit, text, color);
        _objects[handle] = Create(parent, new Vector3(0, 1.2f, 0), text, color, size);
        return handle;
    }

    public long AddWorld(string owner, float x, float z, string text, string color, float size)
    {
        var handle = _registry.Add(owner, -1, text, color);
        _objects[handle] = Create(null, new Vector3(x, 2f, z), text, color, size);
        return handle;
    }

    public void SetText(long handle, string text)
    {
        if (_objects.TryGetValue(handle, out var go) && go != null) { go.GetComponent<TextMeshPro>().text = text; }
    }

    public void Remove(long handle)
    {
        _registry.Remove(handle);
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
        if (cam == null) { return; }
        foreach (var go in _objects.Values)
        {
            if (go != null) { go.transform.rotation = cam.transform.rotation; }
        }
    }

    private static GameObject Create(Transform? parent, Vector3 offset, string text, string color, float size)
    {
        var go = new GameObject("ProLeak.Nameplate");
        if (parent != null) { go.transform.SetParent(parent, false); }
        go.transform.localPosition = offset;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 4f * size;
        tmp.alignment = TextAlignmentOptions.Center;
        if (ColorUtility.TryParseHtmlString(string.IsNullOrEmpty(color) ? "#ffffff" : color, out var c)) { tmp.color = c; }
        return go;
    }
}
