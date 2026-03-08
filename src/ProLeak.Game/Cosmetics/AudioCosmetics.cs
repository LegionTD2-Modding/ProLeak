using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Assets.Api;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace ProLeak.Game.Cosmetics;

/// <summary>
/// Plugins' sounds in the game: loaded from their files as the game loads its UI sounds, put in
/// place of a game sound through the game's resource cache (or its UI sound table), and played
/// after the game's own music tracks.
/// </summary>
internal sealed class AudioCosmetics
{
    private const string UiPrefix = "ui:";
    // The first track of the game's music, which starts the playlist MusicSfx plays in a game.
    private const string FirstTrack = "Sounds/Music/01";

    private sealed class Sound
    {
        public UnityWebRequest? Request;
        public AudioClip? Clip;
        public string State = "loading";
    }

    private static AudioCosmetics? _instance;
    private readonly Dictionary<long, Sound> _sounds = new();
    private readonly Dictionary<string, long> _placed = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioClip?> _uiOriginals = new(StringComparer.Ordinal);
    private IReadOnlyList<long> _tracks = Array.Empty<long>();
    private long _next;

    public AudioCosmetics(Harmony harmony, Action<string> warn)
    {
        _instance = this;
        if (GameSurface.Method("cosmetics.music.play-clips") is { } play)
        {
            Patches.Install(harmony, play, "cosmetics.music", prefix: new HarmonyMethod(typeof(AudioCosmetics), nameof(PlayMusicPrefix)));
        }
        else { warn("cosmetics: the game has no SfxApi.PlayBackgroundMusic(AudioClip[]); added music is off"); }
    }

    /// <summary>The game has bound its UI: its tables may be read, its methods patched, and every place given so far is taken.</summary>
    public bool Started
    {
        get => _started;
        set
        {
            var now = value && !_started;
            _started = value;
            if (now) { foreach (var target in _placed.Keys.ToList()) { Apply(target); } }
        }
    }

    private static bool _started;

    private static IDictionary? Resources => _started ? GameSurface.Field("cosmetics.resources")?.GetValue(null) as IDictionary : null;

    private static IDictionary? UiSounds => _started ? GameSurface.Field("sounds.hud.stored-clips")?.GetValue(null) as IDictionary : null;

    public long Load(string path)
    {
        var type = string.Equals(Path.GetExtension(path), ".ogg", StringComparison.OrdinalIgnoreCase) ? AudioType.OGGVORBIS : AudioType.WAV;
        var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type);
        request.SendWebRequest();
        var id = ++_next;
        _sounds[id] = new Sound { Request = request };
        return id;
    }

    public string State(long sound) => _sounds.TryGetValue(sound, out var s) ? s.State : "freed";

    /// <summary>Each frame: a finished load turns ready (or failed) and takes the places it was given.</summary>
    public void Tick()
    {
        foreach (var kv in _sounds.Where(kv => kv.Value.State == "loading").ToList())
        {
            var s = kv.Value;
            if (s.Request is { isDone: true } request)
            {
                if (request.result == UnityWebRequest.Result.Success)
                {
                    s.Clip = DownloadHandlerAudioClip.GetContent(request);
                }
                else { s.State = "failed: " + request.error; }
                request.Dispose();
                s.Request = null;
            }
            if (s.Clip != null && s.Clip.loadState != AudioDataLoadState.Unloaded && s.Clip.loadState != AudioDataLoadState.Loading)
            {
                s.State = s.Clip.loadState == AudioDataLoadState.Loaded ? "ready" : "failed: the file holds no sound the game can play";
                if (s.State == "ready")
                {
                    foreach (var target in _placed.Where(p => p.Value == kv.Key).Select(p => p.Key).ToList()) { Apply(target); }
                }
            }
        }
    }

    public void Place(string target, long? sound)
    {
        if (sound is { } id) { _placed[target] = id; }
        else { _placed.Remove(target); }
        Apply(target);
    }

    // The game's table gets the target's sound, or its own back.
    private void Apply(string target)
    {
        var clip = _placed.TryGetValue(target, out var id) && _sounds.TryGetValue(id, out var s) && s.State == "ready" ? s.Clip : null;
        if (target.StartsWith(UiPrefix, StringComparison.Ordinal))
        {
            var name = target.Substring(UiPrefix.Length);
            if (UiSounds is not { } table) { return; }
            if (clip != null)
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
        // Without a sound of the plugin's, the game loads its own again the next time it plays it.
        if (clip != null) { cache[target] = clip; }
        else if (cache.Contains(target) && _sounds.Values.Any(v => ReferenceEquals(v.Clip, cache[target]))) { cache.Remove(target); }
    }

    public void Tracks(IReadOnlyList<long> sounds) => _tracks = sounds.ToList();

    public void Play(long sound)
    {
        if (!_started) { throw new InvalidOperationException("the game has not started yet"); }
        var clip = Ready(sound);
        SfxApi.PlayBackgroundMusic(new[] { clip });
    }

    public static void Stop()
    {
        if (_started) { SfxApi.StopBackgroundMusic(); }
    }

    public void Free(long sound)
    {
        if (!_sounds.TryGetValue(sound, out var s)) { return; }
        _sounds.Remove(sound);
        s.Request?.Dispose();
        if (s.Clip != null) { UnityEngine.Object.Destroy(s.Clip); }
    }

    public IReadOnlyList<string> Heard() =>
        Resources is { } cache ? cache.Keys.OfType<string>().Where(k => cache[k] is AudioClip).OrderBy(k => k, StringComparer.Ordinal).ToList() : Array.Empty<string>();

    private AudioClip Ready(long sound) =>
        _sounds.TryGetValue(sound, out var s) && s.State == "ready" && s.Clip != null
            ? s.Clip
            : throw new ArgumentException(s == null ? "there is no such sound" : $"the sound is not ready ({s.State})");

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
            var added = self._tracks.Select(t => self._sounds.TryGetValue(t, out var s) && s.State == "ready" ? s.Clip : null).OfType<AudioClip>();
            clips = clips.Concat(added).ToArray();
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
