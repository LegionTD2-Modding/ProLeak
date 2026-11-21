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
using aag.Natives.Api;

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
        public string Path = "";
        public float X, Z, Y, Seconds, Scale;
        // When it was asked for (Time.time): an effect on a unit waits for its model from then.
        public float Asked;
        public int Unit;
        /// <summary>Null until the effect starts.</summary>
        public GameObject? Holder;
        public float Until;
    }

    // The engine work done for plugins each frame, at most (always one change).
    private const double SliceMs = 8;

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
    private readonly MapCover<Transform> _cover = new();
    // Where each doodad stands, as indexed or as a plugin last placed it: a near query reads
    // these rather than every transform (one that moves by itself is found where it started).
    private readonly Dictionary<Transform, Vector3> _at = new();
    private readonly Dictionary<string, GameObject> _added = new(StringComparer.Ordinal);
    // The placed models that are units' models.
    private readonly HashSet<string> _unitModels = new(StringComparer.Ordinal);
    // The game's selection ring under each doodad that shows one, and those hovered now.
    private readonly Dictionary<string, GameObject> _rings = new(StringComparer.Ordinal);
    private readonly HashSet<string> _hovered = new(StringComparer.Ordinal);
    private readonly Dictionary<string, GameObject> _hitboxes = new(StringComparer.Ordinal);
    private readonly HashSet<string> _underCursor = new(StringComparer.Ordinal);

    /// <summary>A pickable model was hovered ("hovered"), left ("unhovered") or clicked ("clicked", with its button).</summary>
    public event Action<string, string, int>? Picked;
    private readonly Dictionary<long, Playing> _playing = new();
    private readonly PendingWork<string> _pendingLooks = new(StringComparer.Ordinal);
    private readonly PendingWork<long> _pendingEffects = new();
    private GameObject? _root;
    private readonly MapReplacement _map = new();
    private GameObject? _mapModel;
    private LightingLook? _lighting;
    private Color? _ambientOriginal;
    private long _nextEffect;
    private bool _listed;
    // The terrain's painted trees, as the map loaded them. While any is hidden the terrain's data
    // holds only those that show (as the game's own Hide trees option empties it), and the full
    // list goes back as the scene unloads, so the next map load finds it whole.
    private readonly TerrainTrees _trees = new();
    private TreeInstance[] _treeRows = Array.Empty<TreeInstance>();
    private Terrain? _terrain;
    private TerrainData? _gameTerrain;

    // Patches wait for the game to start (LatePatches); the store installs them.
    public SceneAssets(AssetStore store, Action<string> warn)
    {
        _instance = this;
        _store = store;
        _warn = warn;
        store.Late.Prefix("assets.effects.initialize", "assets.effects", typeof(SceneAssets), nameof(InitializeVfxPrefix));
        store.Late.Prefix("assets.lighting.theme", "assets.lighting", typeof(SceneAssets), nameof(SetLightingThemePrefix));
        // Only the terrain's own scene going takes the list back: the loading screen's and the
        // other scenes come and go during a game.
        UnityEngine.SceneManagement.SceneManager.sceneUnloaded += scene =>
        {
            if (_trees.GiveBackOn(scene.handle)) { GiveTreesBack(); }
        };
    }

    /// <summary>Told of each change to the terrain's trees.</summary>
    public Action<string>? Trace { get; set; }

    /// <summary>The game has bound its UI: its scene may be read.</summary>
    public bool Started { get; set; }

    /// <summary>Each frame: a newly loaded map gets every change again, and finished effects go.</summary>
    public void Tick()
    {
        if (!Started) { return; }
        foreach (var kv in _playing.Where(p => p.Value.Until > 0 && Time.time >= p.Value.Until).ToList()) { Stop(kv.Key); }
        Rebuilt();
        KeepTreesHidden();
        if (_map.Due(_store.BundlesLoaded)) { ShowMap(); }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        _pendingLooks.Run(path => Safely(() => Apply(path)), () => clock.Elapsed.TotalMilliseconds, SliceMs);
        _pendingEffects.Run(id => Safely(() => Start(id)), () => clock.Elapsed.TotalMilliseconds, SliceMs);
    }

    private void Safely(Action work)
    {
        try { work(); }
        catch (Exception e) { _warn("assets: " + e.Message); }
    }

    // A newly loaded map: its doodads indexed, every change queued for it again.
    private void Rebuilt()
    {
        var root = SceneManagement.Doodads;
        if (root == null || ReferenceEquals(root, _root)) { return; }
        _root = root;
        _byPath.Clear();
        _emitters.Clear();
        _at.Clear();
        _originals.Clear();
        _cover.Clear();
        _added.Clear();
        _unitModels.Clear();
        _rings.Clear();
        Unhover(null);
        _mapModel = null;
        _mapScene = null;
        _map.NewMap();
        Index(root.transform, "");
        IndexTrees();
        // The first listing costs most; it happens here rather than in a plugin's handler.
        if (!_listed && _byPath.Values.FirstOrDefault(t => t != null) is { } first)
        {
            _listed = true;
            DoodadsJson(first.position.x, first.position.z, 1);
        }
        _pendingLooks.Clear();
        foreach (var path in _looks.Keys) { _pendingLooks.Add(path); }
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

    // The terrain's painted trees, each with its map point.
    private void IndexTrees()
    {
        GiveTreesBack();
        _terrain = Terrain.activeTerrain;
        _gameTerrain = _terrain != null ? _terrain.terrainData : null;
        if (_terrain == null || _gameTerrain == null)
        {
            _treeRows = Array.Empty<TreeInstance>();
            _trees.Reset(Array.Empty<(string, float, float, float, float)>());
            return;
        }
        _treeRows = _gameTerrain.treeInstances;
        var kinds = _gameTerrain.treePrototypes;
        var origin = _terrain.GetPosition();
        var size = _gameTerrain.size;
        _trees.Reset(_treeRows.Select(t =>
        {
            var kind = t.prototypeIndex >= 0 && t.prototypeIndex < kinds.Length && kinds[t.prototypeIndex].prefab != null ? kinds[t.prototypeIndex].prefab.name : "Tree";
            var at = origin + Vector3.Scale(t.position, size);
            return (kind, at.x, at.y, at.z, t.rotation * Mathf.Rad2Deg);
        }));
        _trees.Scene = _terrain.gameObject.scene.handle;
    }

    // The terrain's data holds the trees that show; all of them once none is hidden.
    private void ShowTrees()
    {
        if (_gameTerrain == null) { return; }
        if (!_trees.AnyHidden)
        {
            GiveTreesBack();
            return;
        }
        var kept = _trees.Kept().Select(i => _treeRows[i]).ToArray();
        _gameTerrain.treeInstances = kept;
        _trees.Wrote(kept.Length);
        Trace?.Invoke($"assets: the terrain shows {kept.Length} of its {_treeRows.Length} trees");
    }

    // The game writes its own list back (as its HUD starts): the hidden trees leave it again,
    // unless the game emptied it (its Hide trees option).
    private void KeepTreesHidden()
    {
        if (_gameTerrain != null && _trees.Rewrite(_gameTerrain.treeInstanceCount)) { ShowTrees(); }
    }

    // The full list back in the terrain's data.
    private void GiveTreesBack()
    {
        if (_trees.Written < 0) { return; }
        _trees.GaveBack();
        if (_gameTerrain != null && _gameTerrain.treeInstanceCount != 0) { _gameTerrain.treeInstances = _treeRows; }
        Trace?.Invoke($"assets: the terrain shows all its {_treeRows.Length} trees again");
    }

    // A terrain tree only shows or hides.
    private void ApplyTree(string path, DoodadLook look)
    {
        if (look.X != null || look.Y != null || look.Z != null || look.Turn != null || look.Scale != null || look.Effect != null || look.Ring != null)
        {
            _warn($"assets: {path} is a tree painted on the terrain: it only shows or hides");
        }
        if (_trees.SetHidden(path, look.Visible == false)) { ShowTrees(); }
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
            _at[child] = child.position;
            _emitters[child] = child.GetComponentInChildren<PKFxEmitter>(true);
            Index(child, path + "/");
        }
    }

    public void Set(string path, DoodadLook? look)
    {
        if (look == null)
        {
            _looks.Remove(path);
            _pendingLooks.Drop(path);
            DropRing(path);
            Restore(path);
        }
        else
        {
            _looks[path] = look;
            _pendingLooks.Add(path);
        }
    }

    public void Add(string id, string like, DoodadLook look)
    {
        if (_added.TryGetValue(id, out var old) && _likes.TryGetValue(id, out var was) && was != like)
        {
            _added.Remove(id);
            if (old != null && _unitModels.Remove(id)) { Assets.Features.Core.Rendering.DestroyInstancedMaterials(old); }
            UnityEngine.Object.Destroy(old);
        }
        _likes[id] = like;
        _looks[id] = look;
        _pendingLooks.Add(id);
    }

    public void Remove(string id)
    {
        DropRing(id);
        DropHitbox(id);
        _likes.Remove(id);
        _looks.Remove(id);
        _pendingLooks.Drop(id);
        if (_added.TryGetValue(id, out var go))
        {
            _added.Remove(id);
            if (go != null)
            {
                _at.Remove(go.transform);
                // A unit's model has materials of its own, made for it.
                if (_unitModels.Remove(id)) { Assets.Features.Core.Rendering.DestroyInstancedMaterials(go); }
            }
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
        if (AssetPaths.UnitType(like) is { } type) { return UnitModel(type); }
        if (_byPath.TryGetValue(like, out var source) && source != null) { return UnityEngine.Object.Instantiate(source.gameObject); }
        return _store.Resolve(like) is GameObject prefab ? UnityEngine.Object.Instantiate(prefab) : null;
    }

    // A unit type's model as the game previews one (the build aimer, the Codex): a picture only,
    // with no collider to select or hover it and without the aimer's range circle and aura. Null
    // for a type the game does not know.
    private static GameObject? UnitModel(string type)
    {
        if (string.IsNullOrEmpty(MapApi.Get("units", type, "name"))) { return null; }
        var model = Assets.Features.Core.Rendering.CreatePreviewModel(type, new aag.Natives.Lib.Primitives.Point(0f, 0f), isCodexPreview: false, applyBuildEffects: false);
        if (model?.Container is not { } container) { return null; }
        foreach (var collider in container.GetComponentsInChildren<Collider>(includeInactive: true)) { UnityEngine.Object.Destroy(collider); }
        if (container.transform.Find(Ui.PaneFloats.CursorExtras) is { } extras) { UnityEngine.Object.Destroy(extras.gameObject); }
        return container;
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
            if (AssetPaths.UnitType(like) != null) { _unitModels.Add(path); }
            return copy.transform;
        }
        return _byPath.TryGetValue(path, out var t) && t != null ? t : null;
    }

    private static float Ground(float x, float z) => EnvironmentApi.GetTerrainPosition(new aag.Natives.Lib.Primitives.Point(x, z)).y;

    private void Apply(string path)
    {
        if (TerrainTrees.IsTree(path))
        {
            if (_looks.TryGetValue(path, out var tree)) { ApplyTree(path, tree); }
            return;
        }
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
        _at[t] = t.position;
        if (look.Effect != null) { ShowEffect(t, look.Effect); }
        if (look.Ring != null) { ShowRing(path, t, look.Ring, look.RingSide ?? "enemy"); }
        if (look.Pickable == true) { AddHitbox(path, t); }
        else if (look.Pickable == false) { DropHitbox(path); }
    }

    // The game's own Hitbox (as UnitHitboxes gives each unit): a capsule of the unit type's selection
    // size on the click layer. The game's mouse pass calls its hover and unhover, and its click
    // handler calls OnClick for a hitbox of no unit (Unit -1) and gives no ground order.
    private void AddHitbox(string path, Transform t)
    {
        if (_hitboxes.ContainsKey(path) || !_likes.TryGetValue(path, out var like) || AssetPaths.UnitType(like) is not { } type) { return; }
        var onHover = GameSurface.Field("assets.hitbox.on-hover");
        var onUnhover = GameSurface.Field("assets.hitbox.on-unhover");
        var onClick = GameSurface.Field("assets.hitbox.on-click");
        if (onHover == null || onUnhover == null || onClick == null) { throw new InvalidOperationException("the game has no unit hitbox on this version"); }
        var box = new GameObject("proleak-hitbox");
        box.transform.SetParent(t, worldPositionStays: false);
        var size = aag.Natives.Lib.Primitives.Size.GetSize(MapApi.Get("units", type, "selectionscale"));
        float modelScale = MapApi.Get("units", type, "modelscale");
        var capsule = box.AddComponent<CapsuleCollider>();
        capsule.radius = size.SelectionRadius;
        capsule.height = size.SelectionHeight * modelScale;
        box.transform.localPosition = new Vector3(0f, size.SelectionOffset, 0f);
        var hitbox = box.AddComponent(onHover.DeclaringType);
        onHover.SetValue(hitbox, new Action(() => Pick(path, "hovered", -1)));
        onUnhover.SetValue(hitbox, new Action(() => Pick(path, "unhovered", -1)));
        onClick.SetValue(hitbox, new Assets.HitboxEvent(button => Pick(path, "clicked", Convert.ToInt32(button))));
        _hitboxes[path] = box;
    }

    private void Pick(string path, string what, int button)
    {
        if (what == "hovered" && !_underCursor.Add(path)) { return; }
        if (what == "unhovered" && !_underCursor.Remove(path)) { return; }
        Picked?.Invoke(path, what, button);
    }

    // A model taken from under the cursor is left: Unity sends no exit for a destroyed collider.
    private void DropHitbox(string path)
    {
        if (!_hitboxes.TryGetValue(path, out var box)) { return; }
        _hitboxes.Remove(path);
        if (box != null) { UnityEngine.Object.Destroy(box); }
        Pick(path, "unhovered", -1);
    }

    // The game's selection ring (UnitSelection): its circle under the model, sized by the unit
    // type's selection scale (the smallest size for another model), green for the player's own,
    // yellow for an ally's, red for an enemy's; half seen while hovered, with the game's hover
    // cursor, whole when selected.
    private void ShowRing(string path, Transform t, string ring, string side)
    {
        if (ring.Length == 0)
        {
            DropRing(path);
            return;
        }
        if (!_rings.TryGetValue(path, out var circle) || circle == null)
        {
            circle = aag.Natives.Extensions.LoadObject("Extra/SelectionCircle");
            if (circle == null) { return; }
            circle.transform.SetParent(t, worldPositionStays: false);
            circle.transform.localPosition = new Vector3(0f, RingHeight, 0f);
            circle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var type = _likes.TryGetValue(path, out var like) ? AssetPaths.UnitType(like) : null;
            var size = type == null ? aag.Natives.Lib.Primitives.Size.Default : aag.Natives.Lib.Primitives.Size.GetSize(MapApi.Get("units", type, "selectionscale"));
            circle.transform.localScale = Vector3.one * size.SelectionRadius;
            _rings[path] = circle;
        }
        circle.SetActive(true);
        var hover = ring == "hover";
        var colour = side switch { "mine" => new Color(0f, 1f, 0f), "ally" => new Color(1f, 1f, 0f), _ => new Color(1f, 0f, 0f) };
        colour.a = hover ? 0.5f : 1f;
        if (circle.GetComponentInChildren<SpriteRenderer>(includeInactive: true) is { } sprite) { sprite.material.color = colour; }
        if (hover) { Hover(path); }
        else { Unhover(path); }
    }

    private void DropRing(string path)
    {
        Unhover(path);
        if (!_rings.TryGetValue(path, out var circle)) { return; }
        _rings.Remove(path);
        if (circle != null) { UnityEngine.Object.Destroy(circle); }
    }

    // The game's hover cursor shows while any ring is hovered.
    private void Hover(string path)
    {
        if (_hovered.Add(path) && _hovered.Count == 1) { Assets.Features.Hud.MouseCursor.Set(ExcitedCursor); }
    }

    // A path no longer hovered (null: none of them); the game's standard cursor once none is.
    private void Unhover(string? path)
    {
        var had = _hovered.Count > 0;
        if (path == null) { _hovered.Clear(); }
        else { _hovered.Remove(path); }
        if (had && _hovered.Count == 0) { Assets.Features.Hud.MouseCursor.Set(StandardCursor); }
    }

    // UnitSelection's ring height and the game's cursors.
    private const float RingHeight = 0.1f;
    private const string ExcitedCursor = "UI/Sprites/ExcitedCursor";
    private const string StandardCursor = "UI/Sprites/StandardCursor";

    private void Restore(string path)
    {
        if (TerrainTrees.IsTree(path))
        {
            if (_trees.SetHidden(path, false)) { ShowTrees(); }
            return;
        }
        if (!_byPath.TryGetValue(path, out var t) || t == null || !_originals.TryGetValue(t, out var original)) { return; }
        t.gameObject.SetActive(original.Active);
        t.position = original.Position;
        t.rotation = original.Rotation;
        t.localScale = original.Scale;
        _at[t] = original.Position;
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
        if (unit >= 0 && !ValidationApi.UnitExists(Convert.ToInt16(unit))) { throw new ArgumentException($"there is no unit {unit}"); }
        var id = ++_nextEffect;
        _playing[id] = new Playing { Path = path, X = x, Z = z, Y = y, Seconds = seconds, Scale = scale, Unit = unit, Asked = Time.time };
        _pendingEffects.Add(id);
        return id;
    }

    // A played effect starts; one on a unit waits for the unit's model (EffectStart), and is
    // dropped when the unit is gone or its model never shows.
    private void Start(long id)
    {
        if (!_playing.TryGetValue(id, out var p)) { return; }
        var (path, x, z, y, unit) = (p.Path, p.X, p.Z, p.Y, p.Unit);
        GameObject? on = null;
        if (unit >= 0)
        {
            var u = Convert.ToInt16(unit);
            on = World.GameWorld.UnitObject(u)?.Container;
            // A model the game has built but not yet switched on still stands where it was made.
            switch (EffectStart.Decide(ValidationApi.UnitExists(u), on != null && on.activeInHierarchy, Time.time - p.Asked))
            {
                case EffectStart.Step.Wait:
                    _pendingEffects.Add(id);
                    return;
                case EffectStart.Step.Drop:
                    _playing.Remove(id);
                    _warn($"assets: {path} on unit {unit} not played: the unit is gone or its model never showed");
                    return;
            }
        }
        var holder = new GameObject("ProLeak effect " + path);
        if (on != null)
        {
            // On a unit: the effect rides its container (moving with it, going with it), y above its feet.
            holder.transform.SetParent(on.transform, worldPositionStays: false);
            holder.transform.localPosition = new Vector3(0f, float.IsNaN(y) ? 0f : y, 0f);
        }
        else
        {
            holder.transform.position = new Vector3(x, float.IsNaN(y) ? Ground(x, z) : y, z);
            if (_root != null) { holder.transform.SetParent(_root.transform, worldPositionStays: true); }
        }
        holder.transform.localScale = Vector3.one * p.Scale;
        p.Holder = holder;
        p.Until = p.Seconds > 0 ? Time.time + p.Seconds : 0f;
        var fx = holder.AddComponent<PKFxEmitter>();
        Assets.Helpers.InitializeVfx(fx, path);
        fx.StartEffect();
    }

    public void Stop(long id)
    {
        if (!_playing.TryGetValue(id, out var p)) { return; }
        _playing.Remove(id);
        _pendingEffects.Drop(id);
        if (p.Holder != null)
        {
            var fx = p.Holder.GetComponent<PKFxEmitter>();
            if (fx != null && fx.Alive) { fx.TerminateEffect(); }
            UnityEngine.Object.Destroy(p.Holder, 2f);
        }
    }

    public void ReplaceMap(string? model)
    {
        _map.Ask(model);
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
        _map.Tried(_store.BundlesLoaded);
        if (_map.Asked is { } asked && !_map.Showing)
        {
            if (asked.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
            {
                // A bundle's scene, loaded beside the game's once its bundle has loaded.
                if (AssetPaths.Bundle(asked) is { } scene && _store.ScenePath(scene.Bundle, scene.Name) is { } path)
                {
                    UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(path, UnityEngine.SceneManagement.LoadSceneMode.Additive);
                    _mapScene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                    _map.Shown();
                }
            }
            else if (_store.Resolve(asked) is GameObject prefab)
            {
                _mapModel = UnityEngine.Object.Instantiate(prefab);
                _mapModel.name = "ProLeak map";
                _mapModel.transform.position = Vector3.zero;
                _map.Shown();
            }
        }
        var covering = _map.Covering;
        var terrain = Terrain.activeTerrain;
        if (terrain != null)
        {
            terrain.drawHeightmap = !covering;
            terrain.drawTreesAndFoliage = !covering;
        }
        foreach (Transform child in _root.transform)
        {
            if (!_likes.ContainsKey(child.name)) { child.gameObject.SetActive(_cover.Shown(child, child.gameObject.activeSelf, covering)); }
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
        var rows = new System.Text.StringBuilder("[");
        var all = double.IsPositiveInfinity(radius);
        var reach = radius * radius;
        foreach (var kv in _byPath.Concat(_added.Where(a => a.Value != null).Select(a => new KeyValuePair<string, Transform>(a.Key, a.Value.transform))))
        {
            if (kv.Value == null) { continue; }
            if (!all)
            {
                var at = _at.TryGetValue(kv.Value, out var known) ? known : kv.Value.position;
                var dx = at.x - x;
                var dz = at.z - z;
                if (dx * dx + dz * dz > reach) { continue; }
            }
            if (rows.Length > 1) { rows.Append(','); }
            Row(rows, kv.Key, kv.Value);
        }
        foreach (var i in _trees.Near(x, z, radius))
        {
            if (rows.Length > 1) { rows.Append(','); }
            TreeRow(rows, i);
        }
        return rows.Append(']').ToString();
    }

    /// <summary>One doodad's row, or JSON null when the map has none at the path.</summary>
    public string DoodadJson(string path)
    {
        if (_root == null) { return "null"; }
        if (_trees.IndexOf(path) is { } tree)
        {
            var one = new System.Text.StringBuilder();
            TreeRow(one, tree);
            return one.ToString();
        }
        var t = _added.TryGetValue(path, out var made) && made != null ? made.transform : _byPath.TryGetValue(path, out var found) ? found : null;
        if (t == null) { return "null"; }
        var row = new System.Text.StringBuilder();
        Row(row, path, t);
        return row.ToString();
    }

    private void Row(System.Text.StringBuilder sb, string path, Transform t)
    {
        var scale = _originals.TryGetValue(t, out var o) && o.Scale.x != 0f ? t.localScale.x / o.Scale.x : 1f;
        var emitter = _emitters.TryGetValue(t, out var e) ? e : t.GetComponentInChildren<PKFxEmitter>(true);
        var at = t.position;
        DoodadRows.Append(sb, path, at.x, at.y, at.z, t.rotation.eulerAngles.y, scale, t.gameObject.activeSelf,
            emitter != null ? emitter.EffectName ?? "" : "", t.childCount, _likes.TryGetValue(path, out var like) ? like : null);
    }

    private void TreeRow(System.Text.StringBuilder sb, int i)
    {
        var (path, x, y, z, turn) = _trees[i];
        DoodadRows.Append(sb, path, x, y, z, turn, 1, !_trees.Hidden(i), "", 0, null);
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
