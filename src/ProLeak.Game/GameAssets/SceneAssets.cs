using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Assets.Api;
using Assets.Features.Gameplay;
using HarmonyLib;
using PopcornFX;
using ProLeak.Core.GameAssets;
using ProLeak.Core.Text;
using UnityEngine;

namespace ProLeak.Game.GameAssets;

/// <summary>
/// Plugins' changes to the map scene: its decorations (the scene's Doodads), models placed on it,
/// effects played or swapped, the map replaced by a model, and the lighting. Each map load
/// builds the scene again, so every change is laid on again when a new Doodads object appears;
/// what a doodad looked like is kept the first time it changes, to give it back. The engine's
/// share of a change (loading and making a model, starting an effect) waits for the next frames,
/// a slice of each, so a plugin's call returns at once.
/// </summary>
internal sealed class SceneAssets
{
    private sealed class Original
    {
        public bool Active;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
        public string Effect = "";
    }

    private sealed class Playing
    {
        public GameObject Holder = null!;
        public float Until;
    }

    private static SceneAssets? _instance;
    private readonly AssetStore _store;
    private readonly Action<string> _warn;
    private readonly Dictionary<string, DoodadLook> _looks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _likes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _swaps = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Transform> _byPath = new(StringComparer.Ordinal);
    // The emitter showing each doodad's effect, found once per map load.
    private readonly Dictionary<Transform, PKFxEmitter?> _emitters = new();
    private readonly Dictionary<Transform, Original> _originals = new();
    private readonly Dictionary<string, GameObject> _added = new(StringComparer.Ordinal);
    private readonly Dictionary<long, Playing> _playing = new();
    private GameObject? _root;
    private string? _map;
    private GameObject? _mapModel;
    private LightingLook? _lighting;
    private Color? _ambientOriginal;
    private long _nextEffect;

    // Patches wait for the game to start (LatePatches); the store installs them.
    public SceneAssets(AssetStore store, Action<string> warn)
    {
        _instance = this;
        _store = store;
        _warn = warn;
        store.Late.Prefix("assets.effects.initialize", "assets.effects", typeof(SceneAssets), nameof(InitializeVfxPrefix));
        store.Late.Prefix("assets.lighting.theme", "assets.lighting", typeof(SceneAssets), nameof(SetLightingThemePrefix));
    }

    /// <summary>The game has bound its UI: its scene may be read.</summary>
    public bool Started { get; set; }

    /// <summary>Each frame: a newly loaded map gets every change again, and finished effects go.</summary>
    public void Tick()
    {
        if (!Started) { return; }
        foreach (var kv in _playing.Where(p => p.Value.Until > 0 && Time.time >= p.Value.Until).ToList()) { Stop(kv.Key); }
        var root = SceneManagement.Doodads;
        if (root == null || ReferenceEquals(root, _root)) { return; }
        _root = root;
        _byPath.Clear();
        _emitters.Clear();
        _originals.Clear();
        _added.Clear();
        _mapModel = null;
        _mapScene = null;
        Index(root.transform, "");
        foreach (var path in _looks.Keys.ToList()) { Apply(path); }
        ShowMap();
        if (_lighting?.Theme is { } t) { EnvironmentApi.SetLightingTheme(t); }
    }

    /// <summary>After the game's own frame: the lighting a plugin set stays over the game's blending.</summary>
    public void LateTick()
    {
        if (!Started || _lighting == null) { return; }
        if (_lighting.Color != null || _lighting.Intensity != null)
        {
            var light = GameObject.Find("Environment/Lights/GameLight")?.GetComponent<Light>();
            if (light != null)
            {
                if (_lighting.Color is { } c) { light.color = new Color(c[0], c[1], c[2]); }
                if (_lighting.Intensity is { } i) { light.intensity = i; }
            }
        }
        if (_lighting.Ambient is { } a)
        {
            _ambientOriginal ??= RenderSettings.ambientLight;
            RenderSettings.ambientLight = new Color(a[0], a[1], a[2]);
        }
    }

    // Each doodad by its path under Doodads; siblings of one name are told apart by #2, #3...
    private void Index(Transform parent, string prefix)
    {
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Transform child in parent)
        {
            if (_likes.ContainsKey(child.name)) { continue; }
            var n = seen.TryGetValue(child.name, out var c) ? c + 1 : 1;
            seen[child.name] = n;
            var path = prefix + child.name + (n > 1 ? "#" + n.ToString(CultureInfo.InvariantCulture) : "");
            _byPath[path] = child;
            _emitters[child] = child.GetComponentInChildren<PKFxEmitter>(true);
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
        if (_added.TryGetValue(id, out var old) && _likes.TryGetValue(id, out var was) && was != like)
        {
            _added.Remove(id);
            UnityEngine.Object.Destroy(old);
        }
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

    // A copy of a doodad of this map, an instance of a game or bundle model, or a unit type's model.
    private GameObject? Make(string like)
    {
        if (_byPath.TryGetValue(like, out var source) && source != null) { return UnityEngine.Object.Instantiate(source.gameObject); }
        return _store.Resolve(like) is GameObject prefab ? UnityEngine.Object.Instantiate(prefab) : null;
    }

    private Transform? Find(string path)
    {
        if (_likes.TryGetValue(path, out var like))
        {
            if (_added.TryGetValue(path, out var made) && made != null) { return made.transform; }
            if (_root == null) { return null; }
            var copy = Make(like);
            if (copy == null) { return null; }
            copy.name = path;
            copy.transform.SetParent(_root.transform, worldPositionStays: true);
            copy.SetActive(true);
            _added[path] = copy;
            return copy.transform;
        }
        return _byPath.TryGetValue(path, out var t) && t != null ? t : null;
    }

    private static float Ground(float x, float z) => EnvironmentApi.GetTerrainPosition(new aag.Natives.Lib.Primitives.Point(x, z)).y;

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
        var y = look.Y is { } ly ? Convert.ToSingle(ly) : look.X != null || look.Z != null ? Ground(x, z) : original.Position.y;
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

    public long Play(string path, float x, float z, float y, float seconds, float scale, int unit)
    {
        if (!Started) { throw new InvalidOperationException("the game has not started yet"); }
        var holder = new GameObject("ProLeak effect " + path);
        if (unit >= 0)
        {
            // On a unit: the effect rides its container (moving with it, going with it), y above its feet.
            var on = World.GameWorld.UnitObject(Convert.ToInt16(unit)) ?? throw new ArgumentException($"unit {unit} is not shown");
            holder.transform.SetParent(on.Container.transform, worldPositionStays: false);
            holder.transform.localPosition = new Vector3(0f, float.IsNaN(y) ? 0f : y, 0f);
        }
        else
        {
            holder.transform.position = new Vector3(x, float.IsNaN(y) ? Ground(x, z) : y, z);
            if (_root != null) { holder.transform.SetParent(_root.transform, worldPositionStays: true); }
        }
        holder.transform.localScale = Vector3.one * scale;
        var fx = holder.AddComponent<PKFxEmitter>();
        Assets.Helpers.InitializeVfx(fx, path);
        fx.StartEffect();
        var id = ++_nextEffect;
        _playing[id] = new Playing { Holder = holder, Until = seconds > 0 ? Time.time + seconds : 0f };
        return id;
    }

    public void Stop(long id)
    {
        if (!_playing.TryGetValue(id, out var p)) { return; }
        _playing.Remove(id);
        if (p.Holder != null)
        {
            var fx = p.Holder.GetComponent<PKFxEmitter>();
            if (fx != null && fx.Alive) { fx.TerminateEffect(); }
            UnityEngine.Object.Destroy(p.Holder, 2f);
        }
    }

    public void ReplaceMap(string? model)
    {
        _map = model;
        if (_mapModel != null)
        {
            UnityEngine.Object.Destroy(_mapModel);
            _mapModel = null;
        }
        UnloadMapScene();
        ShowMap();
    }

    private UnityEngine.SceneManagement.Scene? _mapScene;

    private void UnloadMapScene()
    {
        if (_mapScene is { } scene && scene.isLoaded) { UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene); }
        _mapScene = null;
    }

    // The map's ground and doodads hidden under the model a plugin shows in their place (the
    // ground keeps its collider, which places things on it), once that model shows.
    private void ShowMap()
    {
        if (!Started || _root == null) { return; }
        var terrain = Terrain.activeTerrain;
        if (terrain != null)
        {
            terrain.drawHeightmap = _map == null;
            terrain.drawTreesAndFoliage = _map == null;
        }
        foreach (Transform child in _root.transform)
        {
            if (!_likes.ContainsKey(child.name)) { child.gameObject.SetActive(_map == null && (!_originals.TryGetValue(child, out var o) || o.Active)); }
        }
        if (_map != null && _map.EndsWith(".unity", StringComparison.Ordinal))
        {
            // A bundle's scene, loaded beside the game's once its bundle has loaded.
            if (_mapScene == null && AssetPaths.Bundle(_map) is { } scene && _store.HasScene(scene.Bundle, scene.Name))
            {
                UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.Name, UnityEngine.SceneManagement.LoadSceneMode.Additive);
                _mapScene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scene.Name);
            }
        }
        else if (_map != null && _mapModel == null && _store.Resolve(_map) is GameObject prefab)
        {
            _mapModel = UnityEngine.Object.Instantiate(prefab);
            _mapModel.name = "ProLeak map";
            _mapModel.transform.position = Vector3.zero;
        }
        foreach (var path in _looks.Keys.ToList()) { Apply(path); }
    }

    public void Lighting(LightingLook? look)
    {
        var was = _lighting;
        _lighting = look;
        if (!Started) { return; }
        if (look?.Theme is { } theme) { EnvironmentApi.SetLightingTheme(theme); }
        else if (was?.Theme != null && look == null) { EnvironmentApi.SetLightingTheme("day"); }
        if (look?.Ambient == null && _ambientOriginal is { } ambient)
        {
            RenderSettings.ambientLight = ambient;
            _ambientOriginal = null;
        }
    }

    /// <summary>The doodads within <paramref name="radius"/> of map point (x, z) on the ground plane; all of them for an infinite radius.</summary>
    public string DoodadsJson(double x, double z, double radius)
    {
        if (_root == null) { return "[]"; }
        var rows = new List<object?>();
        var all = double.IsPositiveInfinity(radius);
        var reach = radius * radius;
        foreach (var kv in _byPath.Concat(_added.Where(a => a.Value != null).Select(a => new KeyValuePair<string, Transform>(a.Key, a.Value.transform))))
        {
            if (kv.Value == null) { continue; }
            if (!all)
            {
                var at = kv.Value.position;
                var dx = at.x - x;
                var dz = at.z - z;
                if (dx * dx + dz * dz > reach) { continue; }
            }
            rows.Add(Row(kv.Key, kv.Value));
        }
        return Json.Write(rows);
    }

    /// <summary>One doodad's row, or JSON null when the map has none at the path.</summary>
    public string DoodadJson(string path)
    {
        if (_root == null) { return "null"; }
        var t = _added.TryGetValue(path, out var made) && made != null ? made.transform : _byPath.TryGetValue(path, out var found) ? found : null;
        return t != null ? Json.Write(Row(path, t)) : "null";
    }

    private Dictionary<string, object?> Row(string path, Transform t)
    {
        var scale = _originals.TryGetValue(t, out var o) && o.Scale.x != 0f ? t.localScale.x / o.Scale.x : 1f;
        var emitter = _emitters.TryGetValue(t, out var e) ? e : t.GetComponentInChildren<PKFxEmitter>(true);
        var row = new Dictionary<string, object?>
        {
            ["path"] = path, ["x"] = t.position.x, ["y"] = t.position.y, ["z"] = t.position.z, ["turn"] = t.rotation.eulerAngles.y,
            ["scale"] = scale, ["visible"] = t.gameObject.activeSelf, ["effect"] = emitter != null ? emitter.EffectName ?? "" : "",
            ["children"] = t.childCount,
        };
        if (_likes.TryGetValue(path, out var like)) { row["like"] = like; }
        return row;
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

    // A theme a plugin locked stays whatever theme the game asks for.
    [PatchBody]
    private static void SetLightingThemePrefix(ref string theme, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (_instance?._lighting is { Lock: true, Theme: { } locked }) { theme = locked; }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
