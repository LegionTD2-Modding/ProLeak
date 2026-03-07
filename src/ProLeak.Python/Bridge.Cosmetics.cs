using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Cosmetics;
using ProLeak.Core.Ownership;
using ProLeak.Core.Text;

namespace ProLeak.Python;

// proleak.cosmetics: sounds and music of a plugin's own, in place of the game's or added to them.
// They change what this player hears only, so they work in every game.
public sealed partial class Bridge
{
    /// <summary>A sound file a plugin loads may be this large.</summary>
    public const long MostSoundBytes = 32 * 1024 * 1024;

    private const string UiPrefix = "ui:";

    private readonly Dictionary<long, string> _soundOwners = new();
    private readonly SoundReplacements _replaced = new();
    private readonly Dictionary<string, long> _replacedTokens = new(StringComparer.Ordinal);
    private readonly List<(string Owner, long Sound)> _tracks = new();

    /// <summary>Starts loading a WAV or OGG file of the calling plugin's folder; its handle.</summary>
    public long CosmeticSoundLoad(string file)
    {
        var owner = Plugin("cosmetics.load_sound");
        RequireMain("cosmetics.load_sound");
        Require();
        var path = PluginFile(owner, file, "a sound", new[] { ".wav", ".ogg" }, MostSoundBytes);
        var sound = _s.Game.SoundLoad(path);
        _soundOwners[sound] = owner;
        _s.Owners.Add(owner, new OwnedAction("sound", () => FreeSound(sound)));
        return sound;
    }

    /// <summary><c>loading</c>, <c>ready</c>, or why the sound or bundle failed to load.</summary>
    public string CosmeticSoundState(long sound)
    {
        OwnSound(sound, "cosmetics.Sound.state");
        return _s.Game.SoundState(sound);
    }

    /// <summary>
    /// Puts a sound of the calling plugin in place of a game sound: a sound bank path in a folder
    /// <see cref="SoundRules"/> allows, or <c>ui:</c> and a UI sound's name.
    /// </summary>
    public void CosmeticSoundReplace(string target, long sound)
    {
        var owner = OwnSound(sound, "cosmetics.replace_sound");
        RequireMain("cosmetics.replace_sound");
        Require();
        if (target.StartsWith(UiPrefix, StringComparison.Ordinal))
        {
            var name = target.Substring(UiPrefix.Length);
            var known = _s.Game.SoundNames();
            if (name.Length == 0 || (known.Count > 0 && !known.Contains(name))) { throw new ArgumentException($"there is no UI sound '{name}'"); }
        }
        else if (SoundRules.Refusal(target) is { } refusal) { throw new ArgumentException(refusal); }
        var had = _replaced.Holder(target) == owner;
        try { _replaced.Hold(owner, target, sound); }
        catch (InvalidOperationException e) { throw new ArgumentException(e.Message); }
        _s.Game.SoundPlace(target, sound);
        if (!had) { _replacedTokens[target] = _s.Owners.Add(owner, new OwnedAction("sound replacement", () => Restore(owner, target))); }
    }

    /// <summary>Gives the game its own sound back; a target the plugin does not hold is ignored.</summary>
    public void CosmeticSoundRestore(string target)
    {
        var owner = Plugin("cosmetics.restore_sound");
        RequireMain("cosmetics.restore_sound");
        if (_replaced.Holder(target) == owner && _replacedTokens.TryGetValue(target, out var token)) { _s.Owners.Remove(token); }
    }

    /// <summary>The targets the calling plugin replaced, as JSON.</summary>
    public string CosmeticSoundsReplaced() => Json.Write(_replaced.HeldBy(Plugin("cosmetics.replaced")).ToList());

    /// <summary>The sound bank paths the game has played this session, as JSON.</summary>
    public string CosmeticSoundsHeard()
    {
        RequireMain("cosmetics.heard");
        Require();
        return Json.Write(_s.Game.SoundsHeard().ToList());
    }

    /// <summary>Adds a sound of the calling plugin to the music of a game, after the game's own tracks.</summary>
    public void CosmeticMusicAdd(long sound)
    {
        var owner = OwnSound(sound, "cosmetics.add_music");
        RequireMain("cosmetics.add_music");
        Require();
        if (_tracks.Any(t => t.Sound == sound)) { return; }
        _tracks.Add((owner, sound));
        _s.Game.MusicTracks(_tracks.Select(t => t.Sound).ToList());
    }

    /// <summary>Takes a track of the calling plugin out of the music of a game.</summary>
    public void CosmeticMusicRemove(long sound)
    {
        OwnSound(sound, "cosmetics.remove_music");
        RequireMain("cosmetics.remove_music");
        if (_tracks.RemoveAll(t => t.Sound == sound) > 0) { _s.Game.MusicTracks(_tracks.Select(t => t.Sound).ToList()); }
    }

    /// <summary>Plays a sound of the calling plugin as the music now, in place of the game's.</summary>
    public void CosmeticMusicPlay(long sound)
    {
        OwnSound(sound, "cosmetics.play_music");
        RequireMain("cosmetics.play_music");
        Require();
        _s.Game.MusicPlay(sound);
    }

    /// <summary>Stops the music playing.</summary>
    public void CosmeticMusicStop()
    {
        Plugin("cosmetics.stop_music");
        RequireMain("cosmetics.stop_music");
        Require();
        _s.Game.MusicStop();
    }

    // The sound's owner, when it is the calling plugin's.
    private string OwnSound(long sound, string api)
    {
        var owner = Plugin(api);
        if (!_soundOwners.TryGetValue(sound, out var holder) || holder != owner) { throw new ArgumentException($"{api}: this plugin has no sound {sound}"); }
        return owner;
    }

    private void Restore(string owner, string target)
    {
        if (!_replaced.Release(owner, target)) { return; }
        _replacedTokens.Remove(target);
        _s.Game.SoundPlace(target, null);
    }

    // A sound let go: its replacements and tracks first, then the clip.
    private void FreeSound(long sound)
    {
        foreach (var target in _replaced.Using(sound))
        {
            if (_replacedTokens.TryGetValue(target, out var token)) { _s.Owners.Remove(token); }
        }
        if (_tracks.RemoveAll(t => t.Sound == sound) > 0) { _s.Game.MusicTracks(_tracks.Select(t => t.Sound).ToList()); }
        _soundOwners.Remove(sound);
        _s.Game.SoundFree(sound);
    }

    // A file inside the plugin's own folder, of an allowed kind and size; refused with the reason otherwise.
    private string PluginFile(string owner, string file, string what, IReadOnlyList<string> extensions, long most)
    {
        var dir = _s.PluginDir(owner) ?? throw new ArgumentException("the plugin's folder is not known");
        var root = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(root, file));
        if (!path.StartsWith(root, StringComparison.Ordinal)) { throw new ArgumentException($"{what} is a file inside the plugin folder: {file}"); }
        if (!File.Exists(path)) { throw new ArgumentException($"there is no file {file} in the plugin folder"); }
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (!extensions.Contains(ext)) { throw new ArgumentException($"{what} is a {string.Join(" or ", extensions.Select(e => e.Substring(1).ToUpperInvariant()))} file: {file}"); }
        if (new FileInfo(path).Length > most) { throw new ArgumentException($"{what} is at most {most / (1024 * 1024)} MB: {file}"); }
        return path;
    }
}
