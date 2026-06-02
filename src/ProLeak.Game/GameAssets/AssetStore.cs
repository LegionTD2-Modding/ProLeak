using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Assets.Api;
using HarmonyLib;
using PopcornFX;
using ProLeak.Core.GameAssets;
using UnityEngine;
using UnityEngine.Networking;
using aag.Natives;

namespace ProLeak.Game.GameAssets;

/// <summary>
/// Plugins' sounds and bundles in the game, and the game's assets they replace. A sound loads as
/// the game loads its UI sounds and is known to the game at its own path; a bundle loads with
/// Unity's AssetBundle. A replacement goes through the game's resource cache (or its UI sound
/// table), so the game uses the plugin's asset the next time it loads the path.
/// </summary>
internal sealed class AssetStore
{
    // The first track of the game's music, which starts the playlist MusicSfx plays in a game.
    private const string FirstTrack = "Sounds/Music/01";

    private sealed class Asset
    {
        public UnityWebRequest? Request;
        public AssetBundleCreateRequest? BundleRequest;
        public AudioClip? Clip;
        public AssetBundle? Bundle;
        public string GamePath = "";
        public string State = "loading";
        public readonly Dictionary<string, GameObject?> Models = new(StringComparer.Ordinal);
    }

    private static AssetStore? _instance;
    private static bool _started;
    private readonly Dictionary<long, Asset> _assets = new();
    private readonly Dictionary<string, string> _placed = new(StringComparer.Ordinal);
    private readonly Dictionary<string, UnityEngine.Object> _put = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioClip?> _uiOriginals = new(StringComparer.Ordinal);
    // Each path's own asset kind, and the replacements already refused for not being of it.
    private readonly Dictionary<string, Type?> _kinds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _refused = new(StringComparer.Ordinal);
    // Places given and not yet taken: the game loads what they name on the next frames, a slice of
    // each, so a plugin's call returns at once.
    private readonly PendingWork<string> _pending = new(StringComparer.Ordinal);
    private const double SliceMs = 8;
    private IReadOnlyList<long> _tracks = Array.Empty<long>();
    private long _next;
    // Paths plugins registered, loaded ahead in the background once the game has started: a sound
    // or model goes into the game's own cache, as its first use would put it there; an effect is
    // preloaded as the game preloads its own, and kept.
    private readonly HashSet<string> _precached = new(StringComparer.Ordinal);
    private readonly Queue<string> _toPrecache = new();
    private readonly Dictionary<string, ResourceRequest> _precaching = new(StringComparer.Ordinal);
    private readonly List<PKFxEffectAsset> _effects = new();
    private const int MostPrecaching = 8;
    private readonly PrecacheScreen _screen = new();

    /// <summary>The precache screen changed (shown, paths loaded, paths in all); raised on a frame, from the game's start on.</summary>
    public event Action<bool, int, int>? ScreenChanged;

    /// <summary>A game path asked for ahead finished loading: null when it did, else why it did not.</summary>
    public event Action<string, string?>? Precached;

    private readonly ProLeak.Core.GameAssets.AssetFailures _failures = new();

    /// <summary>Whether a game path asked for ahead is still loading.</summary>
    public bool Precaching(string path) => _precaching.ContainsKey(path) || _toPrecache.Contains(path);

    private readonly Harmony _harmony;

    private readonly Action<string> _warn;

    // Patches wait for the game to start (LatePatches).
    public AssetStore(Harmony harmony, LatePatches late, Action<string> warn)
    {
        _instance = this;
        _warn = warn;
        _harmony = harmony;
        Late = late;
        late.Prefix("assets.music.play-clips", "assets.music", typeof(AssetStore), nameof(PlayMusicPrefix));
    }

    /// <summary>The patches waiting for the game to start, shared with the scene.</summary>
    public LatePatches Late { get; }

    /// <summary>The game has bound its UI: its tables may be read, its methods patched, and every place given so far is taken.</summary>
    public bool Started
    {
        get => _started;
        set
        {
            var now = value && !_started;
            _started = value;
            if (!now) { return; }
            Late.Install(LatePatches.WithHarmony(_harmony));
            HoldLoading();
            Refresh();
        }
    }

    /// <summary>Plugins' assets still loading: registered ones, sounds and bundles.</summary>
    public bool Loading => _toPrecache.Count > 0 || _precaching.Count > 0 || _assets.Values.Any(a => a.State == "loading");

    /// <summary>How many of the plugins' assets have finished loading (or failed to).</summary>
    public long Progress => _precached.Count - _toPrecache.Count - _precaching.Count + _assets.Values.Count(a => a.State != "loading");

    // Each loading screen holds until plugins' assets have loaded: a task joins those the game adds
    // for its own map and units.
    private void HoldLoading()
    {
        var added = GameSurface.Type("assets.loading.add-tasks") is { } map ? ProLeak.Core.Drift.Surface.Event(map, "assets.loading.add-tasks") : null;
        var add = GameSurface.Method("assets.loading.add-task");
        var finish = GameSurface.Method("assets.loading.finish-task");
        if (added == null || add == null || finish == null)
        {
            _warn("assets: the game's loading screen has changed; it no longer waits for plugins' assets");
            return;
        }
        SimpleEvent hold = () =>
        {
            try
            {
                if (!Loading) { return; }
                add.Invoke(null, new object[] { LoadingHold.Until(() => Loading, () => Finish(finish)) });
            }
            catch (Exception e) { _warn($"assets: the loading screen does not wait for plugins' assets: {e.Message}"); }
        };
        added.AddEventHandler(null, hold);
    }

    private void Finish(MethodInfo finish)
    {
        try { finish.Invoke(null, null); }
        catch (Exception e) { _warn($"assets: the loading screen did not take the end of plugins' assets: {e.Message}"); }
    }

    private static IDictionary? Resources => _started ? GameSurface.Field("assets.resources")?.GetValue(null) as IDictionary : null;

    private static IDictionary? UiSounds => _started ? GameSurface.Field("sounds.hud.stored-clips")?.GetValue(null) as IDictionary : null;

    /// <summary>
    /// Loads the game's assets at <paramref name="paths"/> ahead, under the precache screen when
    /// <paramref name="screen"/>; a path already asked for is left.
    /// </summary>
    public void Precache(IReadOnlyList<string> paths, bool screen)
    {
        // A path the game loads once per session: one that failed fails again for whoever asks.
        _failures.Asked(paths);
        foreach (var p in paths.Where(_precached.Add))
        {
            _toPrecache.Enqueue(p);
            if (screen) { _screen.Add(p); }
        }
    }

    // A few loads at a time; each frame takes those done, and preloads at most one effect (the
    // one step that runs on the frame).
    private void TickPrecache()
    {
        while (_precaching.Count < MostPrecaching && _toPrecache.Count > 0)
        {
            var p = _toPrecache.Dequeue();
            _precaching[p] = p.EndsWith(".pkfx", StringComparison.Ordinal)
                ? UnityEngine.Resources.LoadAsync<PKFxEffectAsset>("PackFx/" + p)
                : UnityEngine.Resources.LoadAsync(p);
        }
        var effectDone = false;
        foreach (var kv in _precaching.Where(kv => kv.Value.isDone).ToList())
        {
            var asset = kv.Value.asset;
            string? failure = null;
            if (asset is PKFxEffectAsset effect)
            {
                if (effectDone) { continue; }
                effectDone = true;
                PKFxEmitter.PreloadEffectFromAsset(effect);
                _effects.Add(effect);
            }
            else if (asset == null)
            {
                failure = $"{kv.Key} names nothing the game has";
                _failures.Failed(kv.Key, failure);
                _warn("assets: " + failure);
            }
            else
            {
                if (asset is AudioClip clip && clip.loadState == AudioDataLoadState.Unloaded) { clip.LoadAudioData(); }
                if (Resources is { } cache && !cache.Contains(kv.Key)) { cache[kv.Key] = asset; }
            }
            _precaching.Remove(kv.Key);
            _screen.Done(kv.Key);
            try { Precached?.Invoke(kv.Key, failure); }
            catch (Exception e) { _warn($"assets: after loading {kv.Key}: {e.Message}"); }
        }
        if (_screen.Changed() is { } now)
        {
            try { ScreenChanged?.Invoke(now.Shown, now.Done, now.Total); }
            catch (Exception e) { _warn($"assets: the precache screen: {e.Message}"); }
        }
    }

    public long LoadSound(string path, string gamePath)
    {
        var type = string.Equals(Path.GetExtension(path), ".ogg", StringComparison.OrdinalIgnoreCase) ? AudioType.OGGVORBIS : AudioType.WAV;
        var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type);
        request.SendWebRequest();
        var id = ++_next;
        _assets[id] = new Asset { Request = request, GamePath = gamePath };
        return id;
    }

    public long LoadBundle(string path)
    {
        var id = ++_next;
        _assets[id] = new Asset { BundleRequest = AssetBundle.LoadFromFileAsync(path) };
        return id;
    }

    public string State(long id) => _assets.TryGetValue(id, out var a) ? a.State : "freed";

    /// <summary>A loaded bundle's assets and scenes (paths ending .unity), sorted.</summary>
    public IReadOnlyList<string> BundleNames(long id) =>
        _assets.TryGetValue(id, out var a) && a.Bundle != null
            ? a.Bundle.GetAllAssetNames().Concat(a.Bundle.GetAllScenePaths()).OrderBy(n => n, StringComparer.Ordinal).ToList()
            : Array.Empty<string>();

    /// <summary>The loaded bundle's scene <paramref name="path"/> names, in any case, as the bundle spells it; or null.</summary>
    public string? ScenePath(long id, string path) =>
        _assets.TryGetValue(id, out var a) && a.Bundle != null ? AssetPaths.Scene(a.Bundle.GetAllScenePaths(), path) : null;

    /// <summary>How many bundles have finished loading.</summary>
    public int BundlesLoaded { get; private set; }

    /// <summary>Each frame: finished loads turn ready (or failed) and take the places they were given.</summary>
    public void Tick()
    {
        foreach (var (path, reason) in _failures.Drain())
        {
            try { Precached?.Invoke(path, reason); }
            catch (Exception e) { _warn($"assets: after loading {path} again: {e.Message}"); }
        }
        var changed = false;
        foreach (var a in _assets.Values.Where(a => a.State == "loading").ToList())
        {
            if (a.Request is { isDone: true } request)
            {
                if (request.result == UnityWebRequest.Result.Success) { a.Clip = DownloadHandlerAudioClip.GetContent(request); }
                else { a.State = "failed: " + request.error; }
                request.Dispose();
                a.Request = null;
            }
            if (a.Clip != null && a.Clip.loadState != AudioDataLoadState.Unloaded && a.Clip.loadState != AudioDataLoadState.Loading)
            {
                a.State = a.Clip.loadState == AudioDataLoadState.Loaded ? "ready" : "failed: the file holds no sound the game can play";
                changed |= a.State == "ready";
            }
            if (a.BundleRequest is { isDone: true } bundle)
            {
                a.Bundle = bundle.assetBundle;
                a.State = a.Bundle != null ? "ready" : "failed: the file is no asset bundle of this Unity version";
                a.BundleRequest = null;
                BundlesLoaded++;
                changed |= a.Bundle != null;
            }
        }
        if (changed) { Refresh(); }
        if (_started) { TickPrecache(); }
        if (_started && _pending.Count > 0)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            _pending.Run(target =>
            {
                try { Apply(target); }
                catch (Exception e) { _warn($"assets: {target}: {e.Message}"); }
            }, () => clock.Elapsed.TotalMilliseconds, SliceMs);
        }
    }

    // Every loaded sound at its own path, and every place taken again.
    private void Refresh()
    {
        if (Resources is { } cache)
        {
            foreach (var a in _assets.Values.Where(a => a.State == "ready" && a.Clip != null)) { cache[a.GamePath] = a.Clip; }
        }
        foreach (var target in _placed.Keys) { _pending.Add(target); }
    }

    /// <summary>
    /// The object a path names: a plugin sound, a bundle model, or the game's own resource (not
    /// through the cache, so a replaced one is the game's still). Null while it loads or when there
    /// is none.
    /// </summary>
    /// <summary>An asset of a loaded bundle (a material, say) by its bundle path; null until the bundle has loaded or when it holds none of that kind.</summary>
    public T? BundleAsset<T>(string path) where T : UnityEngine.Object =>
        AssetPaths.Bundle(path) is { } b && _assets.TryGetValue(b.Bundle, out var a) && a.Bundle != null ? a.Bundle.LoadAsset<T>(b.Name) : null;

    public UnityEngine.Object? Resolve(string path)
    {
        if (path.StartsWith(AssetPaths.PluginSounds, StringComparison.Ordinal))
        {
            return _assets.Values.FirstOrDefault(a => a.GamePath == path && a.State == "ready")?.Clip;
        }
        if (AssetPaths.Bundle(path) is { } b)
        {
            if (!_assets.TryGetValue(b.Bundle, out var a) || a.Bundle == null) { return null; }
            if (!a.Models.TryGetValue(b.Name, out var model)) { a.Models[b.Name] = model = a.Bundle.LoadAsset<GameObject>(b.Name); }
            return model;
        }
        return _started ? UnityEngine.Resources.Load(path) : null;
    }

    public void Place(string target, string? source)
    {
        if (source != null) { _placed[target] = source; }
        else { _placed.Remove(target); }
        _pending.Add(target);
    }

    // The game's table gets the target's source, or its own back.
    private void Apply(string target)
    {
        var obj = _placed.TryGetValue(target, out var source) ? Resolve(source) : null;
        if (target.StartsWith(AssetPaths.UiPrefix, StringComparison.Ordinal))
        {
            var name = target.Substring(AssetPaths.UiPrefix.Length);
            if (UiSounds is not { } table) { return; }
            if (obj is AudioClip clip)
            {
                if (!_uiOriginals.ContainsKey(name)) { _uiOriginals[name] = table.Contains(name) ? table[name] as AudioClip : null; }
                table[name] = clip;
            }
            else if (_uiOriginals.TryGetValue(name, out var original))
            {
                if (original != null) { table[name] = original; }
                else { table.Remove(name); }
                _uiOriginals.Remove(name);
            }
            return;
        }
        if (Resources is not { } cache) { return; }
        if (obj != null && source != null) { obj = Fitting(target, source, obj); }
        if (obj != null)
        {
            cache[target] = obj;
            _put[target] = obj;
        }
        // Without a replacement, the game loads its own again the next time it uses the path.
        else if (_put.TryGetValue(target, out var put))
        {
            if (cache.Contains(target) && ReferenceEquals(cache[target], put)) { cache.Remove(target); }
            _put.Remove(target);
        }
    }

    // The game casts what it finds at a path to the kind of its own asset there: a source of
    // another kind is looked up as that kind, or refused (once, with a warning).
    private UnityEngine.Object? Fitting(string target, string source, UnityEngine.Object found)
    {
        if (!_kinds.TryGetValue(target, out var kind)) { _kinds[target] = kind = UnityEngine.Resources.Load(target)?.GetType(); }
        var fit = AssetKinds.Fit(found, kind, k => AssetPaths.Bundle(source) == null && !source.StartsWith(AssetPaths.PluginSounds, StringComparison.Ordinal)
            ? UnityEngine.Resources.Load(source, k) : null);
        if (fit == null && _refused.Add(target + "\n" + source))
        {
            _warn($"assets: {source} is a {found.GetType().Name}, not a {kind?.Name} as the game's {target}; the game keeps its own");
        }
        return fit;
    }

    public void Tracks(IReadOnlyList<long> sounds) => _tracks = sounds.ToList();

    public void Play(long sound)
    {
        if (!_started) { throw new InvalidOperationException("the game has not started yet"); }
        var clip = _assets.TryGetValue(sound, out var a) && a.State == "ready" && a.Clip != null
            ? a.Clip
            : throw new ArgumentException(a == null ? "there is no such sound" : $"the sound is not ready ({a.State})");
        SfxApi.PlayBackgroundMusic(new[] { clip });
    }

    public static void Stop()
    {
        if (_started) { SfxApi.StopBackgroundMusic(); }
    }

    public void Free(long id)
    {
        if (!_assets.TryGetValue(id, out var a)) { return; }
        _assets.Remove(id);
        a.Request?.Dispose();
        if (Resources is { } cache && a.GamePath.Length > 0 && cache.Contains(a.GamePath)) { cache.Remove(a.GamePath); }
        if (a.Clip != null) { UnityEngine.Object.Destroy(a.Clip); }
        if (a.Bundle != null) { a.Bundle.Unload(true); }
    }

    /// <summary>The paths of the sounds and models the game has loaded, the plugins' own left out.</summary>
    public IReadOnlyList<string> Loaded() =>
        Resources is { } cache
            ? cache.Keys.OfType<string>().Where(k => !AssetPaths.IsPlugins(k) && (cache[k] is AudioClip || cache[k] is GameObject))
                .OrderBy(k => k, StringComparer.Ordinal).ToList()
            : Array.Empty<string>();

    // MusicSfx starts a game's music as one playlist of its tracks: the plugins' tracks follow them.
    [PatchBody]
    private static void PlayMusicPrefix(ref AudioClip[] clips, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            var self = _instance;
            if (self == null || self._tracks.Count == 0 || clips == null || clips.Length == 0) { return; }
            if (Resources is not { } cache || !cache.Contains(FirstTrack) || !ReferenceEquals(cache[FirstTrack], clips[0])) { return; }
            var added = self._tracks.Select(t => self._assets.TryGetValue(t, out var a) && a.State == "ready" ? a.Clip : null).OfType<AudioClip>();
            clips = clips.Concat(added).ToArray();
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
