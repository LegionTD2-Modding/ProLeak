using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Assets.Api;
using Assets.Features.Gameplay;
using HarmonyLib;
using PopcornFX;
using ProLeak.Core.Cosmetics;
using ProLeak.Core.Text;
using UnityEngine;

namespace ProLeak.Game.Cosmetics;

/// <summary>
/// Plugins' changes to the map scene: its decorations (the scene's Doodads), models placed on it,
/// effects played or swapped, the map replaced by a model, and the lighting. Each map load
/// builds the scene again, so every change is laid on again when a new Doodads object appears;
/// what a doodad looked like is kept the first time it changes, to give it back. The engine's
/// share of a change (loading and making a model, starting an effect) waits for the next frames,
/// a slice of each, so a plugin's call returns at once.
/// </summary>
internal sealed class MapCosmetics
{
    private sealed class Original
    {
        public bool Active;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
        public string Effect = "";
    }

    private static MapCosmetics? _instance;
    private readonly Dictionary<string, DoodadLook> _looks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _likes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _swaps = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Transform> _byPath = new(StringComparer.Ordinal);
    private readonly Dictionary<Transform, Original> _originals = new();
    private readonly Dictionary<string, GameObject> _added = new(StringComparer.Ordinal);
    private readonly Action<string> _warn;
    private GameObject? _root;

    public MapCosmetics(Harmony harmony, Action<string> warn)
    {
        _instance = this;
        _warn = warn;
        if (GameSurface.Method("cosmetics.effects.initialize") is { } init)
        {
            Patches.Install(harmony, init, "cosmetics.effects", prefix: new HarmonyMethod(typeof(MapCosmetics), nameof(InitializeVfxPrefix)));
        }
        else { warn("cosmetics: the game has no Helpers.InitializeVfx; swapped effects are off"); }
    }

    /// <summary>The game has bound its UI: its scene may be read.</summary>
    public bool Started { get; set; }

    /// <summary>Each frame: a newly loaded map gets every change again, and finished effects go.</summary>
    public void Tick()
    {
        if (!Started) { return; }
        var root = SceneManagement.Doodads;
        if (root == null || ReferenceEquals(root, _root)) { return; }
        _root = root;
        _byPath.Clear();
        _originals.Clear();
        _added.Clear();
        Index(root.transform, "");
        foreach (var path in _looks.Keys.ToList()) { Apply(path); }
    }

    // Each doodad by its path under Doodads; siblings of one name are told apart by #2, #3...
    private void Index(Transform parent, string prefix)
    {
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Transform child in parent)
        {
            var n = seen.TryGetValue(child.name, out var c) ? c + 1 : 1;
            seen[child.name] = n;
            var path = prefix + child.name + (n > 1 ? "#" + n.ToString(CultureInfo.InvariantCulture) : "");
            _byPath[path] = child;
            Index(child, path + "/");
        }
    }

    public void Set(string path, DoodadLook? look)
    {
        if (look == null)
        {
            _looks.Remove(path);
            Restore(path);
        }
        else
        {
            _looks[path] = look;
            Apply(path);
        }
    }

    public void Add(string id, string like, DoodadLook look)
    {
        _likes[id] = like;
        _looks[id] = look;
        Apply(id);
    }

    public void Remove(string id)
    {
        _likes.Remove(id);
        _looks.Remove(id);
        if (_added.TryGetValue(id, out var go))
        {
            _added.Remove(id);
            UnityEngine.Object.Destroy(go);
        }
    }

    public void Swap(string from, string? to)
    {
        if (to == null) { _swaps.Remove(from); }
        else { _swaps[from] = to; }
    }

    private Transform? Find(string path)
    {
        if (_likes.TryGetValue(path, out var like))
        {
            if (_added.TryGetValue(path, out var made) && made != null) { return made.transform; }
            if (_root == null) { return null; }
            GameObject? copy = null;
            if (like.StartsWith(DoodadRules.ModelFolder, StringComparison.Ordinal)) { copy = aag.Natives.Extensions.LoadObject(like, warnIfMissing: false); }
            else if (_byPath.TryGetValue(like, out var source)) { copy = UnityEngine.Object.Instantiate(source.gameObject); }
            if (copy == null)
            {
                _warn($"cosmetics: no doodad or model {like} to copy for {path}");
                return null;
            }
            copy.name = path;
            copy.transform.SetParent(_root.transform, worldPositionStays: true);
            copy.SetActive(true);
            _added[path] = copy;
            return copy.transform;
        }
        return _byPath.TryGetValue(path, out var t) && t != null ? t : null;
    }

    private void Apply(string path)
    {
        if (!_looks.TryGetValue(path, out var look) || Find(path) is not { } t) { return; }
        if (!_originals.TryGetValue(t, out var original))
        {
            original = new Original
            {
                Active = t.gameObject.activeSelf, Position = t.position, Rotation = t.rotation, Scale = t.localScale,
                Effect = t.GetComponentInChildren<PKFxEmitter>(true)?.EffectName ?? "",
            };
            _originals[t] = original;
        }
        t.gameObject.SetActive(look.Visible ?? original.Active);
        var x = look.X is { } lx ? Convert.ToSingle(lx) : original.Position.x;
        var z = look.Z is { } lz ? Convert.ToSingle(lz) : original.Position.z;
        var y = look.Y is { } ly ? Convert.ToSingle(ly)
            : look.X != null || look.Z != null ? EnvironmentApi.GetTerrainPosition(new aag.Natives.Lib.Primitives.Point(x, z)).y : original.Position.y;
        t.position = new Vector3(x, y, z);
        t.rotation = look.Turn is { } turn ? Quaternion.Euler(0f, Convert.ToSingle(turn), 0f) : original.Rotation;
        t.localScale = original.Scale * Convert.ToSingle(look.Scale ?? 1.0);
        if (look.Effect != null) { ShowEffect(t, look.Effect); }
    }

    private void Restore(string path)
    {
        if (!_byPath.TryGetValue(path, out var t) || t == null || !_originals.TryGetValue(t, out var original)) { return; }
        t.gameObject.SetActive(original.Active);
        t.position = original.Position;
        t.rotation = original.Rotation;
        t.localScale = original.Scale;
        ShowEffect(t, original.Effect);
        _originals.Remove(t);
    }

    // The doodad's effects show `effect` (none when empty).
    private static void ShowEffect(Transform t, string effect)
    {
        foreach (var fx in t.GetComponentsInChildren<PKFxEmitter>(true))
        {
            if (fx.EffectName == effect) { continue; }
            if (fx.Alive) { fx.TerminateEffect(); }
            if (effect.Length == 0) { continue; }
            Assets.Helpers.InitializeVfx(fx, effect);
            fx.StartEffect();
        }
    }

    public string DoodadsJson()
    {
        if (_root == null) { return "[]"; }
        var rows = new List<object?>();
        foreach (var kv in _byPath.Concat(_added.Where(a => a.Value != null).Select(a => new KeyValuePair<string, Transform>(a.Key, a.Value.transform))))
        {
            var t = kv.Value;
            if (t == null) { continue; }
            var scale = _originals.TryGetValue(t, out var o) && o.Scale.x != 0f ? t.localScale.x / o.Scale.x : 1f;
            var row = new Dictionary<string, object?>
            {
                ["path"] = kv.Key, ["x"] = t.position.x, ["y"] = t.position.y, ["z"] = t.position.z, ["turn"] = t.rotation.eulerAngles.y,
                ["scale"] = scale, ["visible"] = t.gameObject.activeSelf, ["effect"] = t.GetComponentInChildren<PKFxEmitter>(true)?.EffectName ?? "",
            };
            if (_likes.TryGetValue(kv.Key, out var like)) { row["like"] = like; }
            rows.Add(row);
        }
        return Json.Write(rows);
    }

    // An effect a plugin swapped shows the plugin's choice wherever the game starts it.
    [PatchBody]
    private static void InitializeVfxPrefix(ref string fxPath, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (_instance != null && fxPath != null && _instance._swaps.TryGetValue(fxPath, out var to)) { fxPath = to; }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
