using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ProLeak.Core.Cosmetics;
using ProLeak.Core.GameAssets;
using ProLeak.Core.Gating;
using ProLeak.Core.Ownership;
using ProLeak.Core.Text;

namespace ProLeak.Python;

// proleak.assets: the game's sounds, music, models, map, effects and lighting, played, placed and
// replaced by plugins, as this player hears and sees them. Each lasting change is a holding that
// names the game assets it touches; it applies only while the game's data says none of them is
// sold to players (the cosmetics), or while the game is on a local ProLeak server. The holdings
// are checked again every frame, so a change made in a local game ends as the player leaves it.
public sealed partial class Bridge
{
    /// <summary>A sound file a plugin loads may be this large.</summary>
    public const long MostSoundBytes = 32 * 1024 * 1024;
    /// <summary>A bundle a plugin loads may be this large.</summary>
    public const long MostBundleBytes = 256 * 1024 * 1024;

    private sealed class Holding
    {
        public Holding(string owner, string name, IReadOnlyList<string> paths, IReadOnlyList<long> uses, Action apply, Action unapply)
        {
            Owner = owner;
            Name = name;
            Paths = paths;
            Uses = uses;
            Apply = apply;
            Unapply = unapply;
        }

        public string Owner { get; }
        public string Name { get; }
        public IReadOnlyList<string> Paths { get; set; }
        public IReadOnlyList<long> Uses { get; set; }
        public Action Apply { get; set; }
        public Action Unapply { get; set; }
        public bool Applied { get; set; }
        public long Token { get; set; }
        /// <summary>The game the change was made in, which it ends with; null for one made outside a game.</summary>
        public ConnectionSnapshot? Game { get; set; }
    }

    private readonly Dictionary<string, Holding> _holds = new(StringComparer.Ordinal);
    private readonly Dictionary<long, (string Owner, string Kind, string GamePath)> _assets = new();
    private readonly List<(string Owner, long Sound)> _tracks = new();
    private readonly Dictionary<string, (DoodadLook Look, string? Like)> _looks = new(StringComparer.Ordinal);
    private readonly Dictionary<long, long> _effects = new();
    private Purchasables? _purchasables;
    private string? _itemsRead;
    private long _assetIds;

    // What players buy, once the game's data has loaded; read again when the game's item table is
    // another (the game keeps one string per table, so comparing references costs nothing).
    private Purchasables? Sold
    {
        get
        {
            var items = _s.Game.DataModuleJson("items");
            if (!ReferenceEquals(items, _itemsRead))
            {
                _itemsRead = items;
                _purchasables = Purchasables.From(items, _s.Game.DataModuleJson("effects"), _s.Game.DataModuleJson("projectiles"));
            }
            return _purchasables;
        }
    }

    /// <summary>Reads what players buy once the game's data has loaded, before a plugin's first asset call needs it.</summary>
    internal void WarmAssets() => _ = Sold;

    // Whether the paths may be used now: all known, and none sold unless on a local server.
    private bool Usable(IReadOnlyList<string> paths) =>
        paths.All(AssetPaths.IsPlugins) || (Sold is { } sold && paths.All(p => AssetPaths.IsPlugins(p) || !sold.Contains(p) || _s.Gate.Allows(Capability.CosmeticsModify)));

    // A path players buy, named outside a local server, is refused at once.
    private void Allow(IReadOnlyList<string> paths)
    {
        if (Sold is { } sold && paths.Any(p => !AssetPaths.IsPlugins(p) && sold.Contains(p)))
        {
            _s.Gate.Demand(Capability.CosmeticsModify);
        }
    }

    /// <summary>
    /// Each frame: what was changed in a game ends once the player leaves that game, and every
    /// holding is applied or withdrawn as the server kind and the game's data allow.
    /// </summary>
    public void AssetsTick()
    {
        EndWithTheGame();
        foreach (var h in _holds.Values.ToList())
        {
            var usable = Usable(h.Paths);
            if (usable == h.Applied) { continue; }
            h.Applied = usable;
            if (usable) { h.Apply(); }
            else { h.Unapply(); }
        }
    }

    // What a plugin changed during a game goes with it, so the next game starts from the game's
    // own; what it changed outside a game stays until it lets go.
    private void EndWithTheGame()
    {
        var now = _s.Gate.Connection;
        foreach (var h in _holds.Values.Where(h => h.Game != null && !ReferenceEquals(h.Game, now)).ToList()) { _s.Owners.Remove(h.Token); }
    }

    private void Hold(string owner, string key, string name, IReadOnlyList<string> paths, IReadOnlyList<long> uses, Action apply, Action unapply)
    {
        Allow(paths);
        if (_holds.TryGetValue(key, out var held))
        {
            if (held.Owner != owner) { throw new ArgumentException($"{held.Name} is already changed by {held.Owner}"); }
            if (held.Applied) { held.Unapply(); }
            held.Paths = paths;
            held.Uses = uses;
            held.Apply = apply;
            held.Unapply = unapply;
            held.Applied = false;
        }
        else
        {
            held = new Holding(owner, name, paths, uses, apply, unapply);
            _holds[key] = held;
            held.Token = _s.Owners.Add(owner, new OwnedAction("asset", () => Drop(key)));
        }
        held.Game = _s.Gate.Connection is { Welcomed: true } game ? game : null;
        if (Usable(paths))
        {
            held.Applied = true;
            held.Apply();
        }
    }

    private void Drop(string key)
    {
        if (!_holds.TryGetValue(key, out var h)) { return; }
        _holds.Remove(key);
        if (h.Applied) { h.Unapply(); }
    }

    private void Let(string owner, string key)
    {
        if (_holds.TryGetValue(key, out var h) && h.Owner == owner) { _s.Owners.Remove(h.Token); }
    }

    // Registering

    // The game paths each plugin registered while it loaded: the only game assets it may name.
    private readonly Dictionary<string, HashSet<string>> _registered = new(StringComparer.Ordinal);

    /// <summary>
    /// Registers the game's sounds, models and effects the calling plugin uses (a JSON list of
    /// paths), while it loads; the game loads them ahead, so their first use costs nothing.
    /// </summary>
    public void AssetRegister(string pathsJson)
    {
        var owner = Plugin("assets.register");
        RequireMain("assets.register");
        WhileLoading(owner, "assets.register");
        var paths = Registrable(pathsJson, "assets.register");
        if (!_registered.TryGetValue(owner, out var mine))
        {
            _registered[owner] = mine = new HashSet<string>(StringComparer.Ordinal);
            _s.Owners.Add(owner, new OwnedAction("asset registration", () => _registered.Remove(owner)));
        }
        mine.UnionWith(paths);
        _s.Game.AssetPrecache(paths, screen: true);
    }

    /// <summary>Main thread. The plugins that registered a game path, for a load of it that failed.</summary>
    public IReadOnlyList<string> RegisteredBy(string path) =>
        _registered.Where(kv => kv.Value.Contains(path)).Select(kv => kv.Key).ToList();

    /// <summary>Main thread. The game paths a plugin registered.</summary>
    public IReadOnlyCollection<string> RegisteredPaths(string owner) =>
        _registered.TryGetValue(owner, out var mine) ? mine.ToList() : Array.Empty<string>();

    private void WhileLoading(string owner, string api)
    {
        if (!_s.IsLoading(owner)) { throw new InvalidOperationException($"{api} works while the plugin loads (its module or on_load)"); }
    }

    /// <summary>The game paths of a JSON list, each one a path of the game's sounds, models or effects.</summary>
    internal static IReadOnlyList<string> Registrable(string pathsJson, string api)
    {
        if (JsonTree.Parse(pathsJson) is not IReadOnlyList<object?> list || list.Any(p => p is not string))
        {
            throw new ArgumentException($"{api}: a list of paths");
        }
        var paths = list.OfType<string>().Distinct(StringComparer.Ordinal).ToList();
        foreach (var p in paths)
        {
            if (AssetPaths.IsPlugins(p)) { throw new ArgumentException($"{api}: {p} is the plugin's own; load_sound and load_bundle load those"); }
            if ((p.EndsWith(".pkfx", StringComparison.Ordinal) ? AssetPaths.EffectRefusal(p) : AssetPaths.Refusal(p)) is { } refusal)
            {
                throw new ArgumentException($"{api}: {refusal}");
            }
        }
        return paths;
    }

    // A game path the plugin names must be one it registered, or one its mode registered while
    // that mode plays.
    private void Registered(string owner, string path, string api)
    {
        if (AssetPaths.IsPlugins(path)) { return; }
        if (_registered.TryGetValue(owner, out var mine) && mine.Contains(path)) { return; }
        if (_s.Gate.Kind == ProLeak.Core.Gating.ServerKind.Local && GameModes.Running is { } mode && GameModes.Catalog.Find(mode.Id, null) is { } entry
            && entry.Owner == owner && entry.Assets.Contains(path))
        {
            return;
        }
        throw new ArgumentException($"{api}: {path} is not registered; register it with assets.register while the plugin loads");
    }

    // Loading

    /// <summary>Starts loading a WAV or OGG file of the calling plugin's folder; its handle.</summary>
    public long AssetSoundLoad(string file)
    {
        var owner = Plugin("assets.load_sound");
        RequireMain("assets.load_sound");
        Require();
        WhileLoading(owner, "assets.load_sound");
        var path = PluginFile(owner, file, "a sound", new[] { ".wav", ".ogg" }, MostSoundBytes);
        var gamePath = AssetPaths.PluginSounds + owner + "/" + (++_assetIds).ToString(CultureInfo.InvariantCulture);
        var sound = _s.Game.SoundLoad(path, gamePath);
        Own(owner, sound, "sound", gamePath);
        return sound;
    }

    /// <summary>Starts loading a Unity asset bundle of the calling plugin's folder; its handle.</summary>
    public long AssetBundleLoad(string file)
    {
        var owner = Plugin("assets.load_bundle");
        RequireMain("assets.load_bundle");
        Require();
        WhileLoading(owner, "assets.load_bundle");
        var path = PluginFile(owner, file, "a bundle", null, MostBundleBytes);
        var bundle = _s.Game.BundleLoad(path);
        Own(owner, bundle, "bundle", "");
        return bundle;
    }

    private void Own(string owner, long handle, string kind, string gamePath)
    {
        _assets[handle] = (owner, kind, gamePath);
        _s.Owners.Add(owner, new OwnedAction(kind, () => FreeAsset(handle)));
    }

    /// <summary><c>loading</c>, <c>ready</c>, or why the sound or bundle failed to load.</summary>
    public string AssetState(long handle)
    {
        Mine(handle, "assets.state");
        return _s.Game.AssetState(handle);
    }

    /// <summary>Where the game finds a sound of the calling plugin, for any call that takes a sound path.</summary>
    public string AssetSoundPath(long sound) => Mine(sound, "assets.Sound.path", "sound").GamePath;

    /// <summary>The models a bundle of the calling plugin holds, as JSON; empty while it loads.</summary>
    public string AssetBundleNames(long bundle)
    {
        Mine(bundle, "assets.Bundle.names", "bundle");
        return Json.Write(_s.Game.BundleNames(bundle).ToList());
    }

    private (string Owner, string Kind, string GamePath) Mine(long handle, string api, string? kind = null)
    {
        var owner = Plugin(api);
        if (!_assets.TryGetValue(handle, out var a) || a.Owner != owner || (kind != null && a.Kind != kind))
        {
            throw new ArgumentException($"{api}: this plugin has no {kind ?? "asset"} {handle}");
        }
        return a;
    }

    // An asset let go: what uses it first, then the asset.
    private void FreeAsset(long handle)
    {
        foreach (var h in _holds.Where(kv => kv.Value.Uses.Contains(handle)).Select(kv => kv.Value).ToList()) { _s.Owners.Remove(h.Token); }
        if (_tracks.RemoveAll(t => t.Sound == handle) > 0) { _s.Game.MusicTracks(_tracks.Select(t => t.Sound).ToList()); }
        _assets.Remove(handle);
        _s.Game.AssetFree(handle);
    }

    // A source a plugin names: a game path, one of its sounds, or a model of one of its bundles.
    private (string Path, IReadOnlyList<long> Uses) Source(string owner, string source, string api)
    {
        if (source.StartsWith(AssetPaths.PluginSounds, StringComparison.Ordinal))
        {
            var mine = _assets.FirstOrDefault(a => a.Value.GamePath == source);
            if (mine.Value.Owner != owner) { throw new ArgumentException($"{api}: this plugin has no sound {source}"); }
            return (source, new[] { mine.Key });
        }
        if (AssetPaths.Bundle(source) is { } b)
        {
            if (!_assets.TryGetValue(b.Bundle, out var a) || a.Owner != owner || a.Kind != "bundle") { throw new ArgumentException($"{api}: this plugin has no bundle {b.Bundle}"); }
            return (source, new[] { b.Bundle });
        }
        if (AssetPaths.Refusal(source) is { } refusal) { throw new ArgumentException(refusal); }
        return (source, Array.Empty<long>());
    }

    // Replacing

    /// <summary>
    /// Puts a source (a game path, a sound or a bundle model of the calling plugin) in place of the
    /// game's asset at <paramref name="target"/> (a path, or <c>ui:</c> and a UI sound's name).
    /// </summary>
    public void AssetReplace(string target, string source)
    {
        var owner = Plugin("assets.replace");
        RequireMain("assets.replace");
        Require();
        if (target.StartsWith(AssetPaths.UiPrefix, StringComparison.Ordinal))
        {
            if (target.Length == AssetPaths.UiPrefix.Length) { throw new ArgumentException("a UI sound has a name"); }
        }
        else if (AssetPaths.Refusal(target) is { } refusal) { throw new ArgumentException(refusal); }
        else { Registered(owner, target, "assets.replace"); }
        var (path, uses) = Source(owner, source, "assets.replace");
        Registered(owner, path, "assets.replace");
        Hold(owner, "path:" + target, target, new[] { target, path }, uses, () => _s.Game.ResourcePlace(target, path), () => _s.Game.ResourcePlace(target, null));
    }

    /// <summary>Gives the game its own asset back; a target the plugin did not replace is ignored.</summary>
    public void AssetRestore(string target)
    {
        var owner = Plugin("assets.restore");
        RequireMain("assets.restore");
        Let(owner, "path:" + target);
    }

    /// <summary>What the calling plugin changed, as JSON: replaced paths, doodads, effects, the map and the lighting.</summary>
    public string AssetChanged()
    {
        var owner = Plugin("assets.changed");
        return Json.Write(_holds.Where(kv => kv.Value.Owner == owner && !kv.Key.StartsWith("play:", StringComparison.Ordinal))
            .Select(kv => kv.Value.Name).OrderBy(n => n, StringComparer.Ordinal).ToList());
    }

    /// <summary>The paths of the sounds and models the game has loaded this session, as JSON.</summary>
    public string AssetLoaded()
    {
        RequireMain("assets.loaded");
        Require();
        return Json.Write(_s.Game.Loaded().ToList());
    }

    // Playing

    /// <summary>Plays a sound (a game path or a plugin sound's path) everywhere, at a map point, or from a unit.</summary>
    public void AssetPlaySound(string path, string where, double x, double z, int unit)
    {
        var owner = Plugin("assets.play_sound");
        RequireMain("assets.play_sound");
        Require();
        var (source, _) = Source(owner, path, "assets.play_sound");
        Registered(owner, source, "assets.play_sound");
        if (!AssetPaths.IsPlugins(source) && Sold == null) { throw new InvalidOperationException("the game's data has not loaded yet"); }
        Allow(new[] { source });
        switch (where)
        {
            case "global":
            case "at":
                _s.Game.Sound(where, source, Convert.ToSingle(x), Convert.ToSingle(z));
                break;
            case "from":
                _s.Game.SoundUnit("from", source, unit);
                break;
            default:
                throw new ArgumentException($"a sound plays global, at a point or from a unit, not {where}");
        }
    }

    /// <summary>
    /// Starts an effect at a map point, or on a unit (-1: none) that it follows; its handle (the
    /// effect stops after <paramref name="seconds"/>, 0 for never).
    /// </summary>
    public long AssetEffectPlay(string path, double x, double z, double y, double seconds, double scale, int unit)
    {
        var owner = Plugin("assets.play_effect");
        RequireMain("assets.play_effect");
        Require();
        if (AssetPaths.EffectRefusal(path) is { } refusal) { throw new ArgumentException(refusal); }
        Registered(owner, path, "assets.play_effect");
        if (seconds < 0 || scale <= 0 || scale > DoodadLook.MostScale) { throw new ArgumentException("an effect lasts 0 seconds or more, at a scale above 0 and at most 10"); }
        var id = ++_assetIds;
        Hold(owner, "play:" + id.ToString(CultureInfo.InvariantCulture), path, new[] { path }, Array.Empty<long>(),
            () => _effects[id] = _s.Game.EffectPlay(path, Convert.ToSingle(x), Convert.ToSingle(z), Convert.ToSingle(y), Convert.ToSingle(seconds), Convert.ToSingle(scale), unit),
            () =>
            {
                if (_effects.TryGetValue(id, out var e)) { _s.Game.EffectStop(e); }
                _effects.Remove(id);
            });
        return id;
    }

    private readonly Dictionary<long, long> _laneShaders = new();

    // How high over its lane a surface layer may stand, in map units.
    private const float MostLift = 2f;

    /// <summary>
    /// Draws a lane's skin with a material of the calling plugin's bundles (and a display material
    /// after it, the last drawn on the lane in the scene with <paramref name="surface"/>, raised
    /// <paramref name="lift"/> map units over it); its handle. A lane skin is not something players
    /// buy: allowed everywhere.
    /// </summary>
    public long AssetLaneShader(int lane, string material, string? display, bool feedback, bool surface, int width, int height, float lift)
    {
        var owner = Plugin("assets.lane_shader");
        RequireMain("assets.lane_shader");
        Require();
        if (lane < 1 || lane > 8) { throw new ArgumentException("assets.lane_shader: lanes are 1 to 8"); }
        if (width < 16 || height < 16 || width > 2048 || height > 2048) { throw new ArgumentException("assets.lane_shader: a size is 16 to 2048 pixels each way"); }
        if (surface && feedback && display == null) { throw new ArgumentException("assets.lane_shader: on the surface, a material that keeps its state needs a display to show it"); }
        if (!(lift >= 0f && lift <= MostLift) || (lift > 0f && !surface)) { throw new ArgumentException("assets.lane_shader: lift is 0 to 2 map units, and only on the surface"); }
        var (path, uses) = Source(owner, material, "assets.lane_shader");
        if (AssetPaths.Bundle(path) == null) { throw new ArgumentException("assets.lane_shader: the material comes from one of the plugin's bundles"); }
        var shown = display == null ? null : Source(owner, display, "assets.lane_shader").Path;
        var id = ++_assetIds;
        Hold(owner, "lane-shader:" + id.ToString(CultureInfo.InvariantCulture), path, shown == null ? new[] { path } : new[] { path, shown }, uses,
            () => _laneShaders[id] = _s.Game.LaneShaderStart(lane, path, shown, feedback, surface, width, height, lift),
            () =>
            {
                if (_laneShaders.TryGetValue(id, out var handle)) { _s.Game.LaneShaderStop(handle); }
                _laneShaders.Remove(id);
            });
        return id;
    }

    /// <summary>Sets a value a lane shader's materials read: one number, or a vector of up to four (comma-separated, invariant culture).</summary>
    public void AssetLaneShaderSet(long shader, string name, string numbers)
    {
        Plugin("assets.LaneShader.set");
        RequireMain("assets.LaneShader.set");
        var parts = numbers.Split(',');
        if (parts.Length > 4 || !parts.All(p => float.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out _)))
        {
            throw new ArgumentException("LaneShader.set: a number, or a list of two to four numbers");
        }
        var values = parts.Select(p => float.Parse(p, NumberStyles.Float, CultureInfo.InvariantCulture)).ToArray();
        if (_laneShaders.TryGetValue(shader, out var handle)) { _s.Game.LaneShaderSet(handle, name, values); }
    }

    /// <summary>The most unit types a lane shader takes values for.</summary>
    public const int MostLaneUnitValues = 4096;

    /// <summary>
    /// Gives each unit of the named types a value a lane shader's materials read; the others read 0.
    /// <paramref name="pairs"/> is <c>type=value</c> pairs, semicolon-separated (invariant culture);
    /// each call replaces the last.
    /// </summary>
    public void AssetLaneShaderUnitValues(long shader, string pairs)
    {
        Plugin("assets.LaneShader.unit_values");
        RequireMain("assets.LaneShader.unit_values");
        var values = new Dictionary<string, float>(StringComparer.Ordinal);
        foreach (var pair in pairs.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var cut = pair.IndexOf('=');
            var type = cut > 0 ? pair.Substring(0, cut) : "";
            if (!UnitTypeId.IsMatch(type) || !float.TryParse(pair.Substring(cut + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                || float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentException("LaneShader.unit_values: a unit type such as crab_unit_id and a finite number for each");
            }
            values[type] = value;
        }
        if (values.Count > MostLaneUnitValues) { throw new ArgumentException($"LaneShader.unit_values: at most {MostLaneUnitValues} unit types"); }
        if (_laneShaders.TryGetValue(shader, out var handle)) { _s.Game.LaneShaderUnitValues(handle, values); }
    }

    private static readonly System.Text.RegularExpressions.Regex UnitTypeId = new("^[a-z0-9_]+$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>Stops a lane shader the calling plugin started.</summary>
    public void AssetLaneShaderStop(long shader)
    {
        var owner = Plugin("assets.LaneShader.remove");
        Let(owner, "lane-shader:" + shader.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Stops an effect the calling plugin started.</summary>
    public void AssetEffectStop(long effect)
    {
        var owner = Plugin("assets.Effect.stop");
        Let(owner, "play:" + effect.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Shows the effect <paramref name="to"/> wherever the game starts <paramref name="from"/>.</summary>
    public void AssetEffectSwap(string from, string to)
    {
        var owner = Plugin("assets.swap_effect");
        RequireMain("assets.swap_effect");
        Require();
        if (AssetPaths.EffectRefusal(from) is { } a) { throw new ArgumentException(a); }
        if (AssetPaths.EffectRefusal(to) is { } b) { throw new ArgumentException(b); }
        Registered(owner, from, "assets.swap_effect");
        Registered(owner, to, "assets.swap_effect");
        Hold(owner, "effect:" + from, from, new[] { from, to }, Array.Empty<long>(), () => _s.Game.EffectSwap(from, to), () => _s.Game.EffectSwap(from, null));
    }

    /// <summary>The game shows its own effect at <paramref name="from"/> again.</summary>
    public void AssetEffectRestore(string from) => Let(Plugin("assets.restore_effect"), "effect:" + from);

    // Music

    /// <summary>Adds a sound of the calling plugin to the music of a game, after the game's own tracks.</summary>
    public void AssetMusicAdd(long sound)
    {
        var owner = Mine(sound, "assets.add_music", "sound").Owner;
        RequireMain("assets.add_music");
        Require();
        if (_tracks.Any(t => t.Sound == sound)) { return; }
        _tracks.Add((owner, sound));
        _s.Game.MusicTracks(_tracks.Select(t => t.Sound).ToList());
    }

    /// <summary>Takes a track of the calling plugin out of the music of a game.</summary>
    public void AssetMusicRemove(long sound)
    {
        Mine(sound, "assets.remove_music", "sound");
        if (_tracks.RemoveAll(t => t.Sound == sound) > 0) { _s.Game.MusicTracks(_tracks.Select(t => t.Sound).ToList()); }
    }

    /// <summary>Plays a sound of the calling plugin as the music now.</summary>
    public void AssetMusicPlay(long sound)
    {
        Mine(sound, "assets.play_music", "sound");
        RequireMain("assets.play_music");
        Require();
        _s.Game.MusicPlay(sound);
    }

    /// <summary>Stops the music playing.</summary>
    public void AssetMusicStop()
    {
        Plugin("assets.stop_music");
        RequireMain("assets.stop_music");
        Require();
        _s.Game.MusicStop();
    }

    // The map

    /// <summary>The map's doodads as JSON.</summary>
    public string AssetDoodadsJson()
    {
        RequireMain("assets.doodads");
        Require();
        return _s.Game.DoodadsJson(0, 0, double.PositiveInfinity);
    }

    /// <summary>The map's doodads within <paramref name="radius"/> of map point (x, z), as JSON.</summary>
    public string AssetDoodadsNearJson(double x, double z, double radius)
    {
        RequireMain("assets.doodads");
        Require();
        if (!Finite(x) || !Finite(z)) { throw new ArgumentException("assets.doodads: near must be a map point"); }
        if (!Finite(radius) || radius <= 0) { throw new ArgumentException("assets.doodads: radius must be a positive distance"); }
        return _s.Game.DoodadsJson(x, z, radius);
    }

    private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

    /// <summary>One doodad's row (or added model's), JSON null when the map has none at the path.</summary>
    public string AssetDoodadJson(string path)
    {
        RequireMain("assets.doodad");
        Require();
        return _s.Game.DoodadJson(path ?? "");
    }

    /// <summary>Changes a doodad's look (JSON fields of <see cref="DoodadLook"/>), holding it for the calling plugin.</summary>
    public void AssetDoodadSet(string path, string lookJson)
    {
        var owner = Plugin("assets.Doodad");
        RequireMain("assets.Doodad");
        Require();
        if (string.IsNullOrEmpty(path)) { throw new ArgumentException("a doodad has a path"); }
        var key = "doodad:" + path;
        if (_holds.TryGetValue(key, out var held) && held.Owner != owner) { throw new ArgumentException($"{held.Name} is already changed by {held.Owner}"); }
        var change = DoodadLook.Parse(lookJson);
        if (!string.IsNullOrEmpty(change.Effect)) { Registered(owner, change.Effect!, "assets.Doodad.show_effect"); }
        var look = _looks.TryGetValue(path, out var was) ? was.Look.With(change) : change;
        var like = was.Like;
        if (path.StartsWith("placed:", StringComparison.Ordinal) && like == null) { throw new ArgumentException($"this plugin placed no model {path}"); }
        SetLook(owner, path, look, like);
    }

    private void SetLook(string owner, string path, DoodadLook look, string? like)
    {
        var paths = new List<string>();
        if (like != null) { paths.Add(like); }
        if (!string.IsNullOrEmpty(look.Effect)) { paths.Add(look.Effect!); }
        var uses = like != null && AssetPaths.Bundle(like) is { } b ? new[] { b.Bundle } : Array.Empty<long>();
        _looks[path] = (look, like);
        Hold(owner, "doodad:" + path, path, paths, uses,
            () =>
            {
                if (like != null) { _s.Game.DoodadAdd(path, like, look); }
                else { _s.Game.DoodadSet(path, look); }
            },
            () =>
            {
                if (like != null) { _s.Game.DoodadRemove(path); }
                else { _s.Game.DoodadSet(path, null); }
                if (!_holds.ContainsKey("doodad:" + path)) { _looks.Remove(path); }
            });
    }

    /// <summary>Gives a doodad its own look back; a placed model goes.</summary>
    public void AssetDoodadReset(string path) => Let(Plugin("assets.Doodad.reset"), "doodad:" + path);

    /// <summary>
    /// Places a model (a doodad of the map, a game model, a bundle model of the calling plugin, or
    /// a unit type's own model); its id.
    /// </summary>
    public string AssetPlace(string model, string lookJson)
    {
        var owner = Plugin("assets.place");
        RequireMain("assets.place");
        Require();
        var unit = model.StartsWith(AssetPaths.UnitPrefix, StringComparison.Ordinal);
        if (unit && AssetPaths.UnitType(model) == null) { throw new ArgumentException($"assets.place_unit: '{model.Substring(AssetPaths.UnitPrefix.Length)}' is no unit type"); }
        var (like, _) = Source(owner, model, "assets.place");
        // A copy of one of the map's doodads, or a unit's model as the game previews it, loads nothing.
        if (!unit && _s.Game.DoodadJson(like) == "null") { Registered(owner, like, "assets.place"); }
        var look = DoodadLook.Parse(lookJson);
        if (look.X == null || look.Z == null) { throw new ArgumentException("a placed model needs its x and z"); }
        var id = "placed:" + owner + ":" + (++_assetIds).ToString(CultureInfo.InvariantCulture);
        SetLook(owner, id, look, like);
        return id;
    }

    /// <summary>Shows a model (a game model or a bundle model of the calling plugin) in place of the map's ground and doodads.</summary>
    public void AssetMapReplace(string model)
    {
        var owner = Plugin("assets.replace_map");
        RequireMain("assets.replace_map");
        Require();
        var (path, uses) = Source(owner, model, "assets.replace_map");
        Registered(owner, path, "assets.replace_map");
        Hold(owner, "map", "the map", new[] { path }, uses, () => _s.Game.MapReplace(path), () => _s.Game.MapReplace(null));
    }

    /// <summary>The game's own map again.</summary>
    public void AssetMapRestore() => Let(Plugin("assets.restore_map"), "map");

    /// <summary>Sets the map's lighting (JSON fields of <see cref="LightingLook"/>).</summary>
    public void AssetLighting(string lookJson)
    {
        var owner = Plugin("assets.set_lighting");
        RequireMain("assets.set_lighting");
        Require();
        var look = LightingLook.Parse(lookJson);
        Hold(owner, "lighting", "the lighting", Array.Empty<string>(), Array.Empty<long>(), () => _s.Game.Lighting(look), () => _s.Game.Lighting(null));
    }

    /// <summary>The game's own lighting again.</summary>
    public void AssetLightingReset() => Let(Plugin("assets.reset_lighting"), "lighting");

    // A file inside the plugin's own folder, of an allowed kind (any, when none are given) and size.
    private string PluginFile(string owner, string file, string what, IReadOnlyList<string>? extensions, long most)
    {
        var dir = _s.PluginDir(owner) ?? throw new ArgumentException("the plugin's folder is not known");
        var root = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(root, file));
        if (!path.StartsWith(root, StringComparison.Ordinal)) { throw new ArgumentException($"{what} is a file inside the plugin folder: {file}"); }
        if (!File.Exists(path)) { throw new ArgumentException($"there is no file {file} in the plugin folder"); }
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (extensions != null && !extensions.Contains(ext))
        {
            throw new ArgumentException($"{what} is a {string.Join(" or ", extensions.Select(e => e.Substring(1).ToUpperInvariant()))} file: {file}");
        }
        if (new FileInfo(path).Length > most) { throw new ArgumentException($"{what} is at most {most / (1024 * 1024)} MB: {file}"); }
        return path;
    }
}
