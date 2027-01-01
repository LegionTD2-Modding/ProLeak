using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ProLeak.Core.Config;
using ProLeak.Core.Distribution;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Logging;
using ProLeak.Core.Manifest;
using ProLeak.Core.Modes;
using ProLeak.Core.Ownership;
using ProLeak.Core.Recording;
using ProLeak.Core.Text;
using Python.Runtime;

namespace ProLeak.Python;

public sealed class CoreServices
{
    public CoreServices(EventRegistry registry, EventBus bus, Gate gate, OwnershipRegistry owners, LogHub log,
        CoreConfig config, string dataRoot, IGameServices game,
        Func<string, IReadOnlyList<SettingSpec>> settingSpecs, Func<string, IDictionary<string, object?>> settingValues,
        Action<string> saveSettings, Action<string, string> requestReload,
        Action<string, string, string, bool> reportError, Func<string, bool> isActive, string coreVersion)
    {
        Registry = registry; Bus = bus; Gate = gate; Owners = owners; Log = log; Config = config;
        DataRoot = dataRoot; Game = game; SettingSpecs = settingSpecs; SettingValues = settingValues;
        SaveSettings = saveSettings; RequestReload = requestReload; ReportError = reportError;
        IsActive = isActive; CoreVersion = coreVersion;
    }

    public EventRegistry Registry { get; }
    public EventBus Bus { get; }
    public Gate Gate { get; }
    public OwnershipRegistry Owners { get; }
    public LogHub Log { get; }
    public CoreConfig Config { get; }
    public string DataRoot { get; }
    public IGameServices Game { get; }
    public Func<string, IReadOnlyList<SettingSpec>> SettingSpecs { get; }
    public Func<string, IDictionary<string, object?>> SettingValues { get; }
    public Action<string> SaveSettings { get; }
    public Action<string, string> RequestReload { get; }
    public Action<string, string, string, bool> ReportError { get; }
    public Func<string, bool> IsActive { get; }
    public string CoreVersion { get; }

    /// <summary>A handler's call that returned took this long (owner, function, ms).</summary>
    public Action<string, string, double> CallTook { get; set; } = (_, _, _) => { };

    // Mods menu support, filled by the runtime after construction.
    /// <summary>A plugin's folder, or null when no such plugin is installed.</summary>
    public Func<string, string?> PluginDir { get; set; } = _ => null;
    /// <summary>The picture a plugin's plugin.yml gives its modes' cards (<c>card</c>), or null.</summary>
    public Func<string, string?> PluginCard { get; set; } = _ => null;
    /// <summary>Where a plugin's mode keeps its options' values (plugin id, mode name); null keeps none.</summary>
    public Func<string, string, string?> ModeOptionsPath { get; set; } = (_, _) => null;
    /// <summary>Whether a plugin is loading (its module and <c>on_load</c> run); none is, unless told.</summary>
    public Func<string, bool> IsLoading { get; set; } = _ => false;
    public Func<IReadOnlyList<IDictionary<string, object?>>> PluginList { get; set; } =
        () => Array.Empty<IDictionary<string, object?>>();
    public Action<string, string> RequestPlugin { get; set; } = (_, _) => { };
    public MemoryRingSink? Ring { get; set; }
    public Func<string> Status { get; set; } = () => "{}";
    public Action<string, SettingSpec> DefineSetting { get; set; } = (_, _) => { };
    public Distributor? Distribution { get; set; }
    /// <summary>Turns developer mode on or off and saves it: null, or why not.</summary>
    public Func<bool, string?> SetDev { get; set; } = _ => "developer mode cannot be changed here";
    /// <summary>Turns the rendering savings on or off and saves it (the runtime's).</summary>
    public Action<bool> SetRenderSavings { get; set; } = _ => { };
    /// <summary>Turns the counted cave sends on or off and saves it (the runtime's).</summary>
    public Action<bool> SetCountCaveSends { get; set; } = _ => { };
    /// <summary>Turns ProLeak's debug controls on or off and saves it (the runtime's).</summary>
    public Action<bool> SetDebugControls { get; set; } = _ => { };
    /// <summary>Turns the detailed tooltips on or off and saves it (the runtime's).</summary>
    public Action<bool> SetSandboxRefunds { get; set; } = _ => { };
    public Action<bool> SetDetailedTooltips { get; set; } = _ => { };
    /// <summary>Sets a setting of the top bar's waves (a key of WaveBarSettings) and saves it (the runtime's): null, or why not.</summary>
    public Func<string, bool, string?> SetWaveBar { get; set; } = (_, _) => "the top bar's waves cannot be changed here";
    /// <summary>Sets the game menu background's opacity in percent and saves it (the runtime's).</summary>
    public Action<int> SetGameMenuOpacity { get; set; } = _ => { };
    /// <summary>Sets how long a plugin's handler may run and saves it (the runtime's).</summary>
    public Action<int> SetPluginHandlerMs { get; set; } = _ => { };
    /// <summary>Keeps the ProLeak Local card's choice in the config and saves it (the runtime's).</summary>
    public Action<LocalChoice> SetLocalChoice { get; set; } = _ => { };
    /// <summary>Sets how hard a replay jump catches up and saves it (the runtime's).</summary>
    public Action<ProLeak.Core.Recording.CatchUp> SetReplayCatchUp { get; set; } = _ => { };
    /// <summary>Sets the key acting as a modifier (none clears it) and saves it (the runtime's): null, or why not.</summary>
    public Func<string, string?, string?> SetModifierKey { get; set; } = (_, _) => "keys cannot act as modifiers here";
    /// <summary>Sets a replay setting (a key of ReplayViews) and saves it (the runtime's): null, or why not.</summary>
    public Func<string, string, string?> SetReplayView { get; set; } = (_, _) => "replay settings cannot be changed here";
    public StreamControl? Stream { get; set; }
    public RecordControl? Record { get; set; }
    public DebugControl? Debug { get; set; }
    public ProLeak.Core.Ui.UnitMenuGate UnitMenu { get; } = new();
}

/// <summary>The only object Python code uses to reach the core. Methods are called with the GIL held.</summary>
public sealed partial class Bridge
{
    private readonly CoreServices _s;
    private readonly PythonHost _host;

    public Bridge(CoreServices services, PythonHost host)
    {
        _s = services;
        _host = host;
        GameModes = new Modes.ModeHost(host, services.Gate, services.Log, owner => services.Config.BudgetFor(owner).HandlerMs, owner => services.Config.BudgetFor(owner).LoadMs);
        GameModes.SavedOptions = SavedOptions;
        _s.Game.NameplateGone += OnNameplateGone;
        _s.Game.GroundMarkGone += OnGroundMarkGone;
        _s.Game.PovGone += OnPovGone;
        _s.Game.SplitGone += OnSplitGone;
    }

    // The game removed a nameplate (unit died, tower sold): release its token now, not at unload.
    private void OnNameplateGone(long handle)
    {
        foreach (var kv in _plateHandles.Where(kv => kv.Value == handle).ToList()) { _s.Owners.Remove(kv.Key); }
    }

    public string CoreVersion => _s.CoreVersion;

    internal UiChannel? Ui { get; set; }

    private readonly Dictionary<long, long> _plateHandles = new();

    public string UnitJson(int id)
    {
        RequireMain("game.unit");
        Require();
        return Json.Write(_s.Game.Unit(id));
    }

    public string UnitsJson()
    {
        RequireMain("game.units");
        Require();
        return Json.Write(_s.Game.Units());
    }

    public int LocalPlayer()
    {
        RequireMain("game.my_slot");
        Require();
        return _s.Game.LocalPlayer();
    }

    public long Nameplate(string owner, int unit, string text, string color, double size, bool nameSuffix, double spacing)
    {
        RequireMain("ui.nameplate");
        Require();
        var h = _s.Game.Nameplate(owner, unit, text, color, size, nameSuffix, spacing);
        if (h == 0) { throw new ArgumentException($"no unit {unit} in this game"); }
        return OwnPlate(owner, h);
    }

    public long WorldText(string owner, double x, double z, string text, string color, double size)
    {
        RequireMain("ui.world_text");
        Require();
        return OwnPlate(owner, _s.Game.WorldText(owner, x, z, text, color, size));
    }

    /// <summary>Main thread. JSON object with any of color ("#rrggbb"), size (above 0), spacing (pixels).</summary>
    public void NameplateStyle(long token, string json)
    {
        RequireMain("ui.nameplate");
        if (!_plateHandles.TryGetValue(token, out var h)) { throw new ArgumentException("no such nameplate"); }
        var style = JsonObject.Strings(json);
        string? color = null;
        double? size = null;
        double? spacing = null;
        if (style.TryGetValue("color", out var c))
        {
            if (c.Length != 7 || c[0] != '#' || !c.Skip(1).All(Uri.IsHexDigit)) { throw new ArgumentException("color must be #rrggbb"); }
            color = c.ToLowerInvariant();
        }
        if (style.TryGetValue("size", out var s))
        {
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || !(v > 0) || double.IsInfinity(v))
            {
                throw new ArgumentException("size must be above 0");
            }
            size = v;
        }
        if (style.TryGetValue("spacing", out var g))
        {
            if (!double.TryParse(g, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || double.IsNaN(v) || double.IsInfinity(v))
            {
                throw new ArgumentException("spacing must be a number");
            }
            spacing = v;
        }
        Require();
        _s.Game.NameplateStyle(h, color, size, spacing);
    }

    /// <summary>Main thread. A whole game data module (units, legions, waves, ...) keyed by entity id.</summary>
    public string DataModuleJson(string module)
    {
        RequireMain("data");
        Require();
        return _s.Game.DataModuleJson(module);
    }

    /// <summary>Main thread. This frame's world as JSON, "null" outside a game.</summary>
    public string WorldJson()
    {
        RequireMain("world");
        Require();
        return _s.Game.WorldJson() ?? "null";
    }

    public long WorldStamp()
    {
        RequireMain("world");
        Require();
        return _s.Game.WorldStamp();
    }

    /// <summary>Main thread. This frame's world without its units, "null" outside a game.</summary>
    public string WorldHeaderJson()
    {
        RequireMain("world");
        Require();
        return _s.Game.WorldHeaderJson() ?? "null";
    }

    /// <summary>Main thread. One unit now, "null" when none stands on <paramref name="id"/>.</summary>
    public string WorldUnitJson(int id)
    {
        RequireMain("world");
        Require();
        return id < short.MinValue || id > short.MaxValue ? "null" : _s.Game.WorldUnitJson(Convert.ToInt16(id));
    }

    /// <summary>
    /// Main thread. Lays a mark of <paramref name="kind"/> (text, image, board) on the ground,
    /// centred on (x, z): its token. <paramref name="json"/> is the mark's data (GroundMarkSpec).
    /// </summary>
    public long GroundMark(string owner, string kind, double x, double z, double width, double depth, double opacity, string json)
    {
        RequireMain("ui.ground");
        Require();
        if (ProLeak.Core.Ui.GroundMarkSpec.Place(x, z, width, depth, opacity) is { } problem) { throw new ArgumentException(problem); }
        var (data, error) = ProLeak.Core.Ui.GroundMarkSpec.Data(kind, json, file => ShareGroundImage(owner, file));
        if (error != null) { throw new ArgumentException(error); }
        var handle = _s.Game.GroundMark(owner, kind, x, z, width, depth, opacity, data!);
        if (handle == 0) { throw new ArgumentException("ground marks are laid during a game"); }
        long token = 0;
        token = _s.Owners.Add(owner, new OwnedAction("ground mark", () =>
        {
            _markHandles.Remove(token);
            _s.Game.GroundMarkRemove(handle);
        }));
        _markHandles[token] = handle;
        return token;
    }

    /// <summary>Main thread. The mark goes to another map point.</summary>
    public void GroundMarkMove(long token, double x, double z)
    {
        RequireMain("ui.ground");
        if (!_markHandles.TryGetValue(token, out var h)) { throw new ArgumentException("no such ground mark"); }
        if (double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(z) || double.IsInfinity(z)) { throw new ArgumentException("a ground mark's centre is a map point"); }
        _s.Game.GroundMarkMove(h, x, z);
    }

    /// <summary>False once the game or the plugin removed the mark.</summary>
    public bool GroundMarkAlive(long token) => _markHandles.ContainsKey(token);

    // A picture of the plugin for the ground: the page's address of ProLeak's copy.
    private string ShareGroundImage(string owner, string image)
    {
        var path = PluginPicture(owner, image, "a ground image");
        if (!GroundFileName.IsMatch(Path.GetFileName(path))) { throw new ArgumentException($"a ground image's file name is letters, digits, spaces and _ . -: {image}"); }
        return _s.Game.ShareGroundImage(owner, path) ?? throw new ArgumentException("the game's UI cannot load pictures yet");
    }

    private static readonly System.Text.RegularExpressions.Regex GroundFileName = new("^[A-Za-z0-9_ .-]+$");
    private readonly Dictionary<long, long> _markHandles = new();

    // The game took marks away (the player left the game): release their tokens now.
    private void OnGroundMarkGone(long handle)
    {
        foreach (var kv in _markHandles.Where(kv => kv.Value == handle).ToList()) { _s.Owners.Remove(kv.Key); }
    }

    /// <summary>False once the game or the plugin removed the nameplate.</summary>
    public bool NameplateAlive(long token) => _plateHandles.ContainsKey(token);

    public void NameplateText(long token, string text)
    {
        RequireMain("ui.nameplate");
        if (!_plateHandles.TryGetValue(token, out var h)) { throw new ArgumentException("no such nameplate"); }
        Require();
        _s.Game.NameplateText(h, text);
    }

    public string CameraJson()
    {
        RequireMain("camera.get");
        Require();
        return _s.Game.CameraJson();
    }

    public void CameraSet(string owner, string json)
    {
        RequireMain("camera.set");
        Require();
        _s.Game.CameraSet(JsonObject.Numbers(json));
    }

    public bool Action(string owner, string name, string json)
    {
        RequireMain("actions." + name);
        _s.Gate.Demand(Capability.Actions);
        RequireAction(name);
        return _s.Game.Action(name, JsonObject.Strings(json));
    }

    public void Sound(string kind, string name, double x, double z)
    {
        RequireMain("sfx.play_" + kind);
        Require();
        _s.Game.Sound(kind, name, Convert.ToSingle(x), Convert.ToSingle(z));
    }

    public void SoundUnit(string kind, string path, int unit)
    {
        RequireMain("sfx." + kind);
        Require();
        _s.Game.SoundUnit(kind, path, unit);
    }

    public string SoundNames()
    {
        RequireMain("sfx.names");
        Require();
        return Json.Write(_s.Game.SoundNames().ToList());
    }

    public void CameraFocus(string owner, int unit)
    {
        RequireMain("camera.focus_unit");
        Require();
        _s.Game.CameraFocus(unit);
    }

    // The overview only changes how the watcher's own screen shows a game they spectate: no capability.
    public void CameraOverview(string owner, bool on)
    {
        RequireMain("camera.overview");
        Require();
        if (_s.Game.CameraOverview(on) is { } refused) { throw new InvalidOperationException($"the overview cannot be had: {refused}"); }
    }

    public bool CameraOverviewOn()
    {
        RequireMain("camera.is_overview");
        Require();
        return _s.Game.CameraOverviewOn();
    }

    public void CameraReset(string owner)
    {
        RequireMain("camera.reset");
        Require();
        _s.Game.CameraReset();
    }

    public void CameraInvert(string owner, bool on)
    {
        RequireMain("camera.invert");
        Require();
        _s.Game.CameraInvert(on);
    }

    // The screen's split, held by one plugin through an owned token.
    private (long Token, string Owner, int Panes)? _split;

    /// <summary>
    /// Main thread. Splits the screen into panes for <paramref name="owner"/> (JSON list of areas);
    /// the game camera keeps the first, or with <paramref name="followMouse"/> the pane under the
    /// mouse. Showing more of the map changes nothing in the game: allowed everywhere.
    /// </summary>
    public long Split(string owner, string json, bool followMouse = false)
    {
        RequireMain("camera.split");
        var (areas, error) = ProLeak.Core.World.ScreenSplit.Parse(json);
        if (areas == null) { throw new ArgumentException("camera.split: " + error); }
        if (_split is { } held && held.Owner != owner) { throw new ArgumentException($"camera.split: {held.Owner} holds the split"); }
        Require();
        if (!_s.Game.Split(areas, followMouse)) { throw new InvalidOperationException("camera.split: the screen splits in a game only, while the overview does not show"); }
        if (_split is { } mine) { _s.Owners.Remove(mine.Token); }
        long token = 0;
        token = _s.Owners.Add(owner, new OwnedAction("split", () =>
        {
            if (_split?.Token != token) { return; }
            _split = null;
            _s.Game.Unsplit();
        }));
        _split = (token, owner, areas.Count);
        return token;
    }

    public void Unsplit(long token)
    {
        RequireMain("camera.unsplit");
        _s.Owners.Remove(token);
    }

    public bool SplitAlive(long token) => _split?.Token == token;

    /// <summary>Main thread. Where the mouse is and what it points at: reading it changes nothing, so it is allowed everywhere.</summary>
    public string MouseJson()
    {
        RequireMain("camera.mouse");
        Require();
        return _s.Game.MouseJson();
    }

    public void PaneLook(long token, int pane, string json)
    {
        RequireMain("camera.pane");
        Require();
        CheckPane(token, pane);
        var (look, error) = ProLeak.Core.World.PaneLook.Parse(json);
        if (look == null) { throw new ArgumentException("pane.look_at: " + error); }
        _s.Game.PaneLook(pane, look);
    }

    public void PaneFit(long token, int pane, double minX, double minZ, double maxX, double maxZ)
    {
        RequireMain("camera.pane");
        Require();
        CheckPane(token, pane);
        if (!(minX < maxX && minZ < maxZ)) { throw new ArgumentException("pane.show: the part of the map runs from its smaller x and z to its larger ones"); }
        _s.Game.PaneFit(pane, Convert.ToSingle(minX), Convert.ToSingle(minZ), Convert.ToSingle(maxX), Convert.ToSingle(maxZ));
    }

    public string PaneJson(long token, int pane)
    {
        Require();
        CheckPane(token, pane);
        return _s.Game.PaneJson(pane);
    }

    private void CheckPane(long token, int pane)
    {
        if (_split is not { } held || held.Token != token) { throw new ArgumentException("this split has ended"); }
        if (pane < 0 || pane >= held.Panes) { throw new ArgumentException($"the split has {held.Panes} panes"); }
    }

    private void OnSplitGone()
    {
        if (_split is { } held)
        {
            _split = null;
            _s.Owners.Remove(held.Token);
        }
    }

    // One unit view at a time, held by one plugin through an owned token.
    private (long Token, long Handle, string Owner)? _pov;

    private static ProLeak.Core.World.PovView View(string json)
    {
        var (view, error) = ProLeak.Core.World.PovView.Parse(json);
        return view ?? throw new ArgumentException("camera.pov: " + error);
    }

    /// <summary>Main thread. Starts a unit view on <paramref name="unit"/> for <paramref name="owner"/>.</summary>
    public long Pov(string owner, int unit, string json)
    {
        RequireMain("camera.pov");
        var view = View(json);
        if (_pov is { } held)
        {
            if (held.Owner != owner) { throw new ArgumentException($"camera.pov: {held.Owner} holds the camera view"); }
            _s.Owners.Remove(held.Token);
        }
        Require();
        var handle = _s.Game.PovStart(unit, view);
        if (handle == 0) { throw new ArgumentException($"no unit {unit} in this game"); }
        long token = 0;
        token = _s.Owners.Add(owner, new OwnedAction("pov", () =>
        {
            if (_pov?.Token == token) { _pov = null; }
            _s.Game.PovEnd(handle);
        }));
        _pov = (token, handle, owner);
        return token;
    }

    public void PovSet(long token, string json)
    {
        RequireMain("camera.pov");
        Require();
        _s.Game.PovSet(PovHandle(token), View(json));
    }

    public void PovEnd(long token)
    {
        RequireMain("camera.pov");
        _s.Owners.Remove(token);
    }

    /// <summary>Main thread. Ends the unit view <paramref name="owner"/> holds, if any: false when it holds none.</summary>
    public bool PovEndHeld(string owner)
    {
        RequireMain("camera.end_view");
        if (_pov is not { } held || held.Owner != owner) { return false; }
        _s.Owners.Remove(held.Token);
        return true;
    }

    public bool PovAlive(long token) => _pov?.Token == token;

    public string PovJson(long token)
    {
        Require();
        return _s.Game.PovJson(PovHandle(token));
    }

    private long PovHandle(long token) =>
        _pov is { } held && held.Token == token ? held.Handle : throw new ArgumentException("this camera view has ended");

    private void OnPovGone(long handle)
    {
        if (_pov is { } held && held.Handle == handle) { _s.Owners.Remove(held.Token); }
    }

    public long KeyWatch(string owner, string key)
    {
        RequireMain("input.key");
        // Enum parsing also takes numbers ("8" is Backspace), so a key name must start with a letter.
        if (key.Length == 0 || !char.IsLetter(key[0]) || !_s.Game.KeyWatch(key)) { throw new ArgumentException($"'{key}' is not a key name (use Unity KeyCode names such as F8)"); }
        return _s.Owners.Add(owner, new OwnedAction("key", () => _s.Game.KeyUnwatch(key)));
    }

    // The lobby's members, the player's Steam friends and the leader's requests are the Mods menu's alone.
    private void RequireLobbyReader(string what)
    {
        if (_host.Caller.Current != LogHub.CoreSource) { throw new ArgumentException($"{what}: only the Mods menu reads the lobby"); }
    }

    /// <summary>The ProLeak lobby, for the Mods menu and the party bar.</summary>
    public string LobbyJson()
    {
        RequireLobbyReader("lobby");
        Require();
        return _s.Game.LobbyJson();
    }

    /// <summary>Main thread. The Mods menu and the party bar act on the ProLeak lobby. Null, or why not.</summary>
    public string? LobbyAct(string action, string arg)
    {
        RequireMain("lobby");
        if (_host.Caller.Current != LogHub.CoreSource) { throw new ArgumentException("lobby: only the Mods menu acts on the lobby"); }
        Require();
        return _s.Game.LobbyAct(action, arg ?? "");
    }

    /// <summary>The player's online Steam friends to invite, for the Mods menu.</summary>
    public string FriendsPickerJson()
    {
        RequireLobbyReader("lobby");
        Require();
        return _s.Game.FriendsPickerJson();
    }

    /// <summary>The install the lobby's leader asked of this player; <c>null</c> when none.</summary>
    public string LobbyInstallJson()
    {
        RequireLobbyReader("lobby");
        Require();
        return _s.Game.LobbyInstallJson();
    }

    /// <summary>Main thread. Whether a key or mouse button is held now: reading it changes nothing, so it is allowed everywhere.</summary>
    public bool KeyHeld(string key)
    {
        RequireMain("input.held");
        Require();
        // Enum parsing also takes numbers, as for KeyWatch.
        if (key.Length == 0 || !char.IsLetter(key[0]) || _s.Game.KeyHeld(key) is not { } held)
        {
            throw new ArgumentException($"'{key}' is not a key name (use Unity KeyCode names such as F8 or Mouse0)");
        }
        return held;
    }

    private long OwnPlate(string owner, long handle)
    {
        long token = 0;
        token = _s.Owners.Add(owner, new OwnedAction("nameplate", () =>
        {
            _plateHandles.Remove(token);
            _s.Game.NameplateRemove(handle);
        }));
        _plateHandles[token] = handle;
        return token;
    }

    public string PluginsJson() => Json.Write(_s.PluginList().Select(row =>
    {
        // A plugin's icon is copied where the game's UI reads it.
        var shown = new Dictionary<string, object?>(row);
        shown.Remove("icon_path");
        shown["icon"] = row.TryGetValue("icon_path", out var path) && path is string file ? _s.Game.SharePluginIcon(row["id"] as string ?? "", file) : null;
        return shown;
    }).ToList());

    // Changing another plugin is for the Mods menu only, which runs as the core. Reading the list,
    // the status and the log stays open to every plugin.
    private void RequireModsMenu(string what)
    {
        if (_host.Caller.Current != LogHub.CoreSource)
        {
            throw new ArgumentException($"{what}: only the Mods menu can change other plugins");
        }
    }

    public void SetPluginEnabled(string id, bool enabled)
    {
        RequireModsMenu("SetPluginEnabled");
        _s.RequestPlugin(enabled ? "Enable" : "Disable", id);
    }

    public void ReloadPlugin(string id)
    {
        RequireModsMenu("ReloadPlugin");
        _s.RequestPlugin("Reload", id);
    }

    /// <summary>Registry plugins, available updates and ProLeak's own update state, as JSON (null before startup).</summary>
    public string DistributionJson() => _s.Distribution?.StatusJson(_s.Game.SharePluginIcon) ?? "null";

    public void BrowsePlugins()
    {
        RequireModsMenu("BrowsePlugins");
        _s.Distribution?.Browse();
    }

    // Each returns null once the work has started, else why it cannot start.
    public string? InstallPlugin(string id)
    {
        RequireModsMenu("InstallPlugin");
        return _s.Distribution == null ? NoDistribution : _s.Distribution.Install(id);
    }

    public string? UpdatePlugin(string id)
    {
        RequireModsMenu("UpdatePlugin");
        return _s.Distribution == null ? NoDistribution : _s.Distribution.Update(id);
    }

    /// <summary>Turns developer mode on or off and saves it; turned off, the imported plugins are disabled. Null, or why not.</summary>
    public string? SetDevMode(bool on)
    {
        RequireModsMenu("SetDevMode");
        return _s.SetDev(on);
    }

    /// <summary>Turns the counted cave sends (<c>count_cave_sends:</c>) on or off and saves it.</summary>
    public void SetCountCaveSends(bool on)
    {
        RequireModsMenu("SetCountCaveSends");
        _s.SetCountCaveSends(on);
    }

    /// <summary>Turns ProLeak's debug controls (<c>debug_controls:</c>) on or off and saves it.</summary>
    public void SetDebugControls(bool on)
    {
        RequireModsMenu("SetDebugControls");
        _s.SetDebugControls(on);
    }

    /// <summary>Turns the sandbox's free purchases (<c>sandbox_refunds:</c>) on or off and saves it.</summary>
    public void SetSandboxRefunds(bool on)
    {
        RequireModsMenu("SetSandboxRefunds");
        _s.SetSandboxRefunds(on);
    }

    /// <summary>Turns the detailed tooltips (<c>detailed_tooltips:</c>) on or off and saves it.</summary>
    public void SetDetailedTooltips(bool on)
    {
        RequireModsMenu("SetDetailedTooltips");
        _s.SetDetailedTooltips(on);
    }

    /// <summary>
    /// Turns a setting of the top bar's waves on or off and saves it: <c>wave_signals</c>,
    /// <c>wave_timer_types</c>, <c>wave_type_chart</c> or <c>wave_hover_fighter</c>. Null, or why not.
    /// </summary>
    public string? SetWaveBar(string key, bool on)
    {
        RequireModsMenu("SetWaveBar");
        return _s.SetWaveBar(key, on);
    }

    /// <summary>Sets the game menu background's opacity (<c>game_menu_opacity:</c>), 0 to 100, and saves it.</summary>
    public void SetPluginHandlerMs(int ms)
    {
        RequireModsMenu("SetPluginHandlerMs");
        _s.SetPluginHandlerMs(ms);
    }

    public void SetGameMenuOpacity(int percent)
    {
        RequireModsMenu("SetGameMenuOpacity");
        _s.SetGameMenuOpacity(percent);
    }

    /// <summary>
    /// Sets the key acting as <paramref name="modifier"/> (<c>shift</c>, <c>ctrl</c> or <c>alt</c>;
    /// <c>shift_key:</c> and so on), a Unity key name such as <c>Mouse3</c>, or none to clear it,
    /// and saves it; it acts at once. Null, or why not.
    /// </summary>
    public string? SetModifierKey(string modifier, string? key)
    {
        RequireModsMenu("SetModifierKey");
        return _s.SetModifierKey(modifier, key);
    }

    /// <summary>
    /// Sets how hard a replay jump catches up (<c>replay_catch_up:</c>: normal, smooth, balanced,
    /// fast or fastest) and saves it. Null, or why not.
    /// </summary>
    public string? SetReplayCatchUp(string level)
    {
        RequireModsMenu("SetReplayCatchUp");
        if (ProLeak.Core.Recording.CatchUps.Parse(level) is not { } catchUp) { return $"{level} is not a catch-up level"; }
        _s.SetReplayCatchUp(catchUp);
        return null;
    }

    /// <summary>
    /// Sets a replay setting and saves it: <c>replay_autotab</c>, <c>replay_start_hide_interface</c>
    /// or <c>replay_start_timeline</c> to true or false, <c>replay_autotab_icons</c> to over, alone or
    /// ground, <c>replay_start_view</c> to overview, top_down or standard. Null, or why not.
    /// </summary>
    public string? SetReplayView(string key, string value)
    {
        RequireModsMenu("SetReplayView");
        return _s.SetReplayView(key, value);
    }

    /// <summary>Turns the rendering savings (<c>render_savings:</c>) on or off and saves it.</summary>
    public void SetRenderSavings(bool on)
    {
        RequireModsMenu("SetRenderSavings");
        _s.SetRenderSavings(on);
    }

    /// <summary>
    /// Developer mode: asks which folder holds a plugin, then imports it into the plugins folder;
    /// a card says how it went. Null when the dialog opened, else why not.
    /// </summary>
    public string? ImportDevPlugin()
    {
        RequireModsMenu("ImportDevPlugin");
        if (_s.Distribution is not { } distribution) { return NoDistribution; }
        return _s.Game.ImportPlugin((folder, finished) => distribution.Import(folder, finished));
    }

    public string? UninstallPlugin(string id)
    {
        RequireModsMenu("UninstallPlugin");
        return _s.Distribution == null ? NoDistribution : _s.Distribution.Uninstall(id);
    }

    public string? UpdateProLeak()
    {
        RequireModsMenu("UpdateProLeak");
        return _s.Distribution == null ? NoDistribution : _s.Distribution.UpdateCore();
    }

    private const string NoDistribution = "installing and updating is not available";

    /// <summary>Starts a solo game on ProLeak's local server: null, or why not.</summary>
    public string? PlayLocally()
    {
        RequireModsMenu("PlayLocally");
        Require();
        if (ClassicCard(ClassicSeats(_s.Config.LocalTeams, _s.Config.LocalSettings.Experimental)) is { Enabled: false } card) { return card.Reason; }
        return _s.Game.PlayLocally(_s.Config.LocalSettings);
    }

    /// <summary>
    /// Starts the plain local game with the ProLeak Local card's choice (<see cref="LocalChoice"/>
    /// JSON), which the config keeps for the next one: null, or why not.
    /// </summary>
    public string? PlayClassic(string json)
    {
        RequireModsMenu("PlayClassic");
        Require();
        var (choice, error) = LocalChoice.Parse(json);
        if (choice == null) { return error; }
        if (ClassicCard(ClassicSeats(choice.Teams, choice.Experimental)) is { Enabled: false } card) { return card.Reason; }
        _s.SetLocalChoice(choice);
        return _s.Game.PlayLocally(_s.Config.LocalSettings);
    }

    /// <summary>Main thread. The local server's game ended (left, or over): the mode it played plays no more.</summary>
    public void LocalGameEnded()
    {
        RequireMain("local game end");
        GameModes.Ended();
    }

    /// <summary>The game modes plugins registered.</summary>
    public Modes.ModeHost GameModes { get; }

    /// <summary>
    /// Python runs a plugin's function for the core (a chat command, a timer, a task, a UI
    /// callback): C# knows that plugin as the caller until the scope is disposed. Only over the
    /// core's own scope or none, on the main thread; under a plugin's scope, and for the core
    /// itself, the caller stays as it is and the result is null.
    /// </summary>
    public IDisposable? EnterPlugin(string owner)
    {
        RequireMain("EnterPlugin");
        var current = _host.Caller.Current;
        if (owner == LogHub.CoreSource || owner == current || (current != null && current != LogHub.CoreSource)) { return null; }
        return _host.Caller.Enter(owner);
    }

    // The plugin calling: modes are registered and played by a plugin for itself.
    private string Plugin(string what) =>
        _host.Caller.Current is { } owner && owner != LogHub.CoreSource ? owner : throw new ArgumentException($"{what}: only a plugin's own code can call it");

    /// <summary>A mode card's picture may be this large.</summary>
    public const long MostModeImageBytes = 2 * 1024 * 1024;

    /// <summary>
    /// Registers a game mode of the calling plugin; its id is <c>plugin:name</c>. Its card on the
    /// Solo &amp; Co-op screen shows the title, the subtitle and the image (a PNG or JPG in the
    /// plugin's folder, else the plugin's <c>card</c>, else ProLeak's helmet), the tooltip over
    /// it, its hover glow in the hue given (NaN for the default purple), and the info link under
    /// it that opens the info popup's text.
    /// </summary>
    public string ModeRegister(string name, string title, string subtitle, string map, int players, string image, string tooltip, double hue,
        string info, string infoPopup, PyObject? setup, string assets = "[]", bool record = false, PyObject? seat = null,
        string options = "[]", PyObject? mapFn = null)
    {
        var owner = Plugin("modes.mode");
        Require();
        var declared = ProLeak.Core.Modes.ModeOptions.Parse(options);
        var used = Registrable(assets, "modes.mode");
        var card = new Modes.ModeCard(title, subtitle, "", tooltip ?? "", double.IsNaN(hue) ? null : hue, info ?? "", infoPopup ?? "");
        if (card.Problem() is { } problem) { throw new ArgumentException(problem); }
        // The mode's own image, else the card its plugin.yml gives, else ProLeak's helmet.
        var file = string.IsNullOrEmpty(image) ? _s.PluginCard(owner) ?? "" : image;
        var picture = string.IsNullOrEmpty(file) ? "" : ShareModeImage(owner, file);
        card = new Modes.ModeCard(card.Title, card.Subtitle, picture, card.Tooltip, card.Hue, card.Info, card.InfoPopup);
        var entry = GameModes.Catalog.Register(owner, name, card, map ?? "", players,
            setup == null || setup.IsNone() ? null : setup, seat == null || seat.IsNone() ? null : seat);
        entry.Assets = used;
        entry.Record = record;
        entry.Options = declared;
        entry.MapFn = mapFn == null || mapFn.IsNone() ? null : mapFn;
        _s.Owners.Add(owner, new OwnedAction("mode", () =>
        {
            GameModes.Released(owner);
            GameModes.Catalog.Forget(owner, name);
        }));
        return entry.Id;
    }

    /// <summary>Subscribes a server-scope handler of the calling plugin, used while its mode runs.</summary>
    public long ModeOn(string eventName, bool pre, int priority, PyObject fn)
    {
        var owner = Plugin("modes.on");
        Require();
        var registry = ServerEvents.Registry();
        if (!registry.TryGet(eventName, out var spec)) { throw new UnknownEventException(eventName); }
        if (pre && spec.PostOnly) { throw new PostOnlyEventException(eventName); }
        var handler = GameModes.Catalog.On(owner, eventName, pre, priority, fn);
        return _s.Owners.Add(owner, new OwnedAction("mode handler", () => GameModes.Catalog.Off(handler.Id)));
    }

    // A picture in the plugin's own folder, handed to the game's UI; refused with the reason otherwise.
    private string ShareModeImage(string owner, string image) => _s.Game.ShareModeImage(owner, PluginPicture(owner, image, "a mode's image")) ?? "";

    /// <summary>A picture of the calling plugin for the HUD: its address from the UI's root, or null while the game's UI cannot load it.</summary>
    public string? HudPicture(string what, string file) =>
        Plugin(what) is var owner && ShareModeImage(owner, file) is { Length: > 0 } shared ? shared.Replace("../../", "") : null;

    // The full path of a PNG or JPG of at most 2 MB inside the plugin's folder; refused with the reason otherwise.
    private string PluginPicture(string owner, string image, string what)
    {
        var dir = _s.PluginDir(owner) ?? throw new ArgumentException("the plugin's folder is not known");
        var root = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(root, image));
        if (!path.StartsWith(root, StringComparison.Ordinal)) { throw new ArgumentException($"{what} is a file inside its plugin folder: {image}"); }
        if (!File.Exists(path)) { throw new ArgumentException($"there is no file {image} in the plugin folder"); }
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") { throw new ArgumentException($"{what} is a PNG or JPG: {image}"); }
        if (new FileInfo(path).Length > MostModeImageBytes) { throw new ArgumentException($"{what} is at most 2 MB: {image}"); }
        return path;
    }

    /// <summary>The modes, as JSON: the default game first (with the choice its card opens on), then each plugin's.</summary>
    public string ModesJson() => Json.Write(new[] { Classic() }.Concat(GameModes.Catalog.Modes.Select(m => new Dictionary<string, object?>
    {
        ["id"] = m.Id, ["owner"] = m.Owner, ["name"] = m.Name, ["title"] = m.Title, ["map"] = m.Map, ["players"] = m.Players,
        ["subtitle"] = m.Card.Subtitle, ["image"] = m.Card.Image, ["tooltip"] = m.Card.Tooltip, ["hue"] = m.Card.Hue,
        ["info"] = m.Card.Info, ["info_popup"] = m.Card.InfoPopup, ["playing"] = GameModes.Running?.Id == m.Id,
        ["card"] = CardJson(GameModes.Card(m)),
        ["options"] = m.Options.Options.Count == 0 ? null : m.Options.Rows(SavedOptions(m)),
    })).ToList());

    // A mode's options' values as saved for its next game, defaults where none; a value that no
    // longer fits its option is logged and dropped.
    private IReadOnlyDictionary<string, object?> SavedOptions(Modes.ModeEntry entry)
    {
        if (entry.Options.Options.Count == 0) { return new Dictionary<string, object?>(); }
        if (_s.ModeOptionsPath(entry.Owner, entry.Name) is not { } path) { return entry.Options.Resolve(new Dictionary<string, object?>()).Values; }
        var (values, warnings) = entry.Options.Load(path);
        foreach (var w in warnings) { _s.Log.Log(entry.Owner, ProLeak.Core.Logging.LogLevel.Warning, $"mode {entry.Name} options: {w}"); }
        return values;
    }

    /// <summary>The values of the running mode's options, as JSON.</summary>
    public string ModeOptionsJson() => Json.Write(GameModes.RunningOptions);

    private static Dictionary<string, object?> CardJson(ProLeak.Core.Lobby.CardState card) => new()
    {
        ["enabled"] = card.Enabled, ["reason"] = card.Reason,
        ["ask_install"] = card.AskInstall.Select(id => id.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList(),
        ["leader_updates"] = card.LeaderUpdates,
    };

    // The ProLeak Local card glows the orange of its helmet.
    private const int ClassicHue = 25;

    private Dictionary<string, object?> Classic() => new()
    {
        ["id"] = ProLeak.Python.Modes.ModeCatalog.ClassicId, ["owner"] = "proleak", ["name"] = "classic", ["title"] = "ProLeak Local", ["map"] = "", ["players"] = 0,
        ["subtitle"] = "Play on a local ProLeak server any mode you want.", ["image"] = ProLeak.Python.Modes.ModeCatalog.ClassicImage,
        ["tooltip"] = "", ["hue"] = ClassicHue, ["info"] = "", ["info_popup"] = "", ["playing"] = false, ["setup"] = LocalChoice.Of(_s.Config).ToCard(),
        // The card opens the window that chooses the table, so it is judged on the largest one.
        ["card"] = CardJson(ClassicCard(ClassicSeats(ProLeak.Server.SlotOption.LastWestSlot, Array.Empty<string>()))),
    };

    private ProLeak.Core.Lobby.CardState ClassicCard(ProLeak.Core.Lobby.ModeSeats seats) =>
        ProLeak.Core.Lobby.CardStates.For(GameModes.LobbyView(), "ProLeak Local", seats, null);

    // The classic game seats the player alone, or with players a side has open seats on each side
    // that plays. A player of every lane has the west to themselves.
    private static ProLeak.Core.Lobby.ModeSeats ClassicSeats(int? teams, IReadOnlyList<string> experimental) => Modes.ModeHost.SeatsOf(
        teams is { } perSide
            ? ProLeak.Server.MatchOptions.Teams(perSide, !experimental.Contains(CoreConfig.NoEnemyTeam), experimental.Contains(CoreConfig.EveryLane))
            : Array.Empty<ProLeak.Server.SlotOption>());

    /// <summary>
    /// Starts a local game with a mode: the Mods menu plays any, a plugin its own by name. The
    /// default game plays as <see cref="PlayLocally"/> does. Null, or why not.
    /// </summary>
    public string? ModePlay(string name, string? optionsJson = null)
    {
        var caller = _host.Caller.Current ?? throw new ArgumentException("modes.play: only a plugin's own code or the Mods menu can call it");
        Require();
        if (name == ProLeak.Python.Modes.ModeCatalog.ClassicId)
        {
            return ClassicCard(ClassicSeats(_s.Config.LocalTeams, _s.Config.LocalSettings.Experimental)) is { Enabled: false } classic ? classic.Reason : _s.Game.PlayLocally(_s.Config.LocalSettings);
        }
        var entry = GameModes.Catalog.Find(name, caller == LogHub.CoreSource ? null : caller);
        if (entry == null || (caller != LogHub.CoreSource && entry.Owner != caller)) { return $"there is no mode {name}"; }
        // The lobby must be able to play it: its card says why not, and a setup that fails says why.
        if (entry.Seat == null && GameModes.SeatsProblem(entry) is { } unprepared) { return unprepared; }
        if (GameModes.Card(entry) is { Enabled: false } card) { return card.Reason; }
        // The options chosen in the mode's window are checked and kept for its next game; a start
        // from code plays the values kept.
        var values = SavedOptions(entry);
        if (optionsJson != null && entry.Options.Options.Count > 0)
        {
            if (JsonTree.Parse(optionsJson) is not IReadOnlyDictionary<string, object?> chosen) { return "the mode's options are a table"; }
            var (resolved, problems) = entry.Options.Resolve(chosen);
            if (problems.Count > 0) { return $"the mode's options: {string.Join("; ", problems)}"; }
            values = resolved;
            if (_s.ModeOptionsPath(entry.Owner, entry.Name) is { } path) { entry.Options.Save(path, values); }
        }
        // A mode with a seat function places the lobby now, with this game's own draw.
        Modes.ModeHost.SeatPlan? seated = null;
        if (entry.Seat != null)
        {
            var view = GameModes.LobbyView();
            seated = GameModes.Seating(entry, view, ProLeak.Server.MatchSeed.Of(entry.Id, view.Members.Select(m => m.Name), DateTimeOffset.UtcNow.ToUnixTimeSeconds()), values);
            if (seated.Lanes == null) { return seated.Refusal ?? Modes.ModeHost.SeatBroken; }
        }
        var s = _s.Config.LocalSettings;
        // A mode that names no map plays local_map, or the one its lanes call for. Its setup seats
        // the lanes: local_teams is the plain local game's, and a lane the mode leaves is closed.
        // A mode plays a normal game: local_sandbox is the plain local game's too, and the mode's
        // own cheat rule decides debug mode.
        var map = entry.Map.Length > 0 ? entry.Map : s.Map;
        if (entry.MapFn != null)
        {
            try
            {
                using (Py.GIL())
                {
                    using var picked = entry.MapFn.Invoke(new PyString(Json.Write(values)));
                    map = picked.ToString() ?? map;
                }
            }
            catch (PythonException e) { return $"the mode {entry.Id} could not pick its map: {e.Message}"; }
        }
        var settings = new LocalSettings(s.GameElo, map, s.AutoPick, s.AutoPickSeconds, null, sandbox: false,
            maphackShowsKing: s.MaphackShowsKing, showAllReady: s.ShowAllReady, seasonal: s.Seasonal, seed: s.Seed);
        // The mode's assets load while its server starts.
        _s.Game.AssetPrecache(entry.Assets, screen: false);
        return _s.Game.PlayMode(settings, entry.Id, o => GameModes.Prepare(entry, o, seated, values));
    }

    public void ModeSetSystem(string name, bool on) => GameModes.SetSystem(name, on);
    public bool ModeSystem(string name) => GameModes.System(name);
    public void ModeSetPolicy(string name, PyObject? fn) => GameModes.SetPolicy(name, fn);
    public ProLeak.Server.ServerGame ModeGame() => GameModes.Game();

    /// <summary>Main thread. A player's fighters as the scoreboard (Tab) shows them.</summary>
    public string TabBuildJson(int slot)
    {
        RequireMain("world.Player.tab_build");
        Require();
        if (slot < 1 || slot > 8) { throw new ArgumentException("players are slots 1 to 8"); }
        return _s.Game.TabBuildJson(Convert.ToUInt16(slot));
    }

    /// <summary>
    /// Main thread. Selects the units (a JSON list of ids) as the game's click does, replacing the
    /// selection unless <paramref name="add"/>: those now selected, as a JSON list.
    /// </summary>
    public string SelectJson(string json, bool add)
    {
        RequireMain("world.select");
        Require();
        return Json.Write(_s.Game.SelectUnits(UnitIds(json, "world.select"), add).Select(u => Convert.ToInt32(u)).ToList());
    }

    /// <summary>Main thread. Deselects the units (a JSON list of ids), or every unit when null.</summary>
    public void Deselect(string? json)
    {
        RequireMain("world.deselect");
        Require();
        _s.Game.DeselectUnits(json == null ? null : UnitIds(json, "world.deselect"));
    }

    private static IReadOnlyList<short> UnitIds(string json, string api)
    {
        if (JsonTree.Parse(json) is not IReadOnlyList<object?> list) { throw new ArgumentException($"{api}: expected a list of unit ids"); }
        return list.Select(v => short.TryParse(v as string, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id)
            ? id : throw new ArgumentException($"{api}: there is no unit {v}")).ToList();
    }

    // Each kept unit panel's game handle, by its token.
    private readonly Dictionary<long, long> _panelHandles = new();

    /// <summary>
    /// Main thread. Keeps the game's unit panel for <paramref name="unit"/> as it is now (and, with
    /// <paramref name="follow"/>, as it last is when it leaves the game), for <paramref name="owner"/>;
    /// its token, or 0 for a unit the game does not hold.
    /// </summary>
    public long UnitPanelTake(string owner, int unit, bool follow)
    {
        RequireMain("ui.unit_panel");
        Require();
        if (unit < 0 || unit > short.MaxValue) { throw new ArgumentException($"there is no unit {unit}"); }
        var handle = _s.Game.UnitPanelTake(Convert.ToInt16(unit), follow);
        if (handle == 0) { return 0; }
        long token = 0;
        token = _s.Owners.Add(owner, new OwnedAction("unit panel", () =>
        {
            _panelHandles.Remove(token);
            _s.Game.UnitPanelDrop(handle);
        }));
        _panelHandles[token] = handle;
        return token;
    }

    /// <summary>
    /// Main thread. Stands the placed fighter that the other team's wave fighter
    /// <paramref name="fighter"/> fought for in the last fight, for <paramref name="owner"/>: a
    /// token whose release lets go of it, with the placed fighter's id; (0, -1) when there is none.
    /// </summary>
    public long[] StandIn(string owner, int fighter)
    {
        RequireMain("world.stand_in");
        Require();
        if (fighter < 0 || fighter > short.MaxValue) { throw new ArgumentException($"there is no unit {fighter}"); }
        var placed = _s.Game.StandIn(Convert.ToInt16(fighter), owner);
        if (placed < 0) { return new long[] { 0, -1 }; }
        var token = _s.Owners.Add(owner, new OwnedAction("stand-in", () => _s.Game.StandInRelease(placed, owner)));
        return new long[] { token, placed };
    }

    /// <summary>Main thread. Shows a kept unit panel in the game's own.</summary>
    public void UnitPanelShow(long token)
    {
        RequireMain("ui.UnitPanel.show");
        Require();
        if (!_panelHandles.TryGetValue(token, out var handle)) { throw new ArgumentException("no such unit panel"); }
        _s.Game.UnitPanelShow(handle);
    }

    private int _pingHolds;

    /// <summary>
    /// Main thread. The game's right click pings no more while <paramref name="owner"/> holds it
    /// (until it releases the token or unloads); the player's option holds again once no plugin does.
    /// </summary>
    public long PingsHold(string owner)
    {
        RequireMain("ui.right_click_pings");
        Require();
        if (++_pingHolds == 1) { _s.Game.RightClickPings(false); }
        return _s.Owners.Add(owner, new OwnedAction("right-click pings off", () =>
        {
            if (--_pingHolds == 0) { _s.Game.RightClickPings(true); }
        }));
    }

    /// <summary>Main thread. Closes the game's unit panel when it shows a kept one.</summary>
    public void UnitPanelHide()
    {
        RequireMain("ui.hide_unit_panel");
        Require();
        _s.Game.UnitPanelHide();
    }

    /// <summary>Main thread. A named region of the map (letters and digits, such as <c>Spawn1</c>).</summary>
    public string RegionJson(string name)
    {
        RequireMain("world.region");
        Require();
        if (string.IsNullOrEmpty(name) || name.Length > 64 || !name.All(char.IsLetterOrDigit)) { throw new ArgumentException($"'{name}' is no region name: letters and digits, such as Spawn1"); }
        return _s.Game.RegionJson(name);
    }

    /// <summary>Main thread. Whether a living unit can walk to a map point around the map's walls.</summary>
    public bool UnitReaches(int unit, double x, double z)
    {
        RequireMain("Unit.can_reach");
        Require();
        return unit is >= 0 and <= short.MaxValue && ProLeak.Core.Ui.GroundMarkSpec.Place(x, z, 1, 1, 1) == null
            && _s.Game.UnitReaches(Convert.ToInt16(unit), x, z);
    }

    public string WeeklyWinnerJson()
    {
        RequireMain("game.weekly_winner");
        Require();
        return _s.Game.WeeklyWinnerJson();
    }

    /// <summary>
    /// Whether a local game of <paramref name="mode"/> is recorded when Record games is on: ProLeak's
    /// own copy of the game always, a plugin's mode when it asked to be.
    /// </summary>
    public bool ModeRecords(string? mode) =>
        string.IsNullOrEmpty(mode) || mode == ProLeak.Python.Modes.ModeCatalog.ClassicId || GameModes.Catalog.Find(mode!, null)?.Record == true;

    /// <summary>Client scope: the running mode's plugin tells its server side something (JSON data).</summary>
    public void ModeTell(string owner, string name, string data)
    {
        RequireMain("modes.tell");
        if (name.Length == 0 || name.Length > 64) { throw new ArgumentException("modes.tell: a message's name is 1 to 64 characters"); }
        if (name.StartsWith("core/", StringComparison.Ordinal)) { throw new ArgumentException("modes.tell: names starting with core/ are ProLeak's own"); }
        if (data.Length > 16384) { throw new ArgumentException("modes.tell: a message's data is at most 16 KB"); }
        // At a friend's computer the mode runs on the host's: the message goes there over Steam.
        if (GameModes.Running == null)
        {
            if (_s.Game.TellHost(owner, name, data) is { } problem) { throw new ArgumentException("modes.tell: " + problem); }
            return;
        }
        GameModes.Tell(owner, name, data);
    }
    public string ModeCheatRule() => GameModes.CheatRule();
    public void ModeSetCheatRule(string rule) => GameModes.SetCheatRule(rule);
    public bool ModeCommandOn(string name) => GameModes.CommandOn(name);
    public void ModeSwitchCommand(string name, bool on) => GameModes.SwitchCommand(name, on);
    public string ModeCommandsJson() => Json.Write(ProLeak.Core.Modes.ModeCommands.Names.ToList());
    public long ModeAfter(long ms, PyObject fn, bool repeat) => GameModes.After(ms, fn, repeat);
    public void ModeAddUnitSpell(string key, string title, string text, string image, int gold, PyObject cast, PyObject? ready) =>
        GameModes.AddUnitSpell(key, title, text, image, gold, cast, ready);
    public void ModeCancel(long timer) => GameModes.Cancel(timer);

    /// <summary>
    /// The <paramref name="most"/> newest recordings and how many there are, as JSON
    /// <c>{total, recordings}</c>, each recording its file, map, queue, the recorded player's slot,
    /// result, waves, cut, size, the game version it was played on and whether it plays on this
    /// one (<see cref="IGameServices.RecordingState"/>).
    /// </summary>
    public string RecordingsJson(int most) => RecordingsJson(most, 0);

    /// <summary>A page of the list: as <see cref="RecordingsJson(int)"/>, past the <paramref name="skip"/> newest.</summary>
    public string RecordingsJson(int most, int skip)
    {
        RequireModsMenu("RecordingsJson");
        if (_s.Record == null) { return Json.Write(new Dictionary<string, object?> { ["total"] = 0, ["recordings"] = new List<object?>() }); }
        var listed = RecordingList.Of(_s.Record.Folder, Math.Max(0, most), Math.Max(0, skip)).Select(Listed).ToList();
        // The next page is read now, off the main thread, so going to it reads nothing on the frame.
        RecordingsReadAhead = RecordingList.ReadAhead(_s.Record.Folder, Math.Max(0, most),
            m => _s.Log.Log(LogHub.CoreSource, LogLevel.Warning, m), Math.Max(0, skip) + Math.Max(0, most));
        return Json.Write(new Dictionary<string, object?> { ["total"] = RecordingList.Count(_s.Record.Folder), ["recordings"] = listed });
    }

    // A recording as the list shows it.
    private object? Listed(RecordingSummary r) => new Dictionary<string, object?>
    {
        ["file"] = System.IO.Path.GetFileName(r.Path), ["map"] = r.Header.Map, ["queue"] = r.Header.Queue, ["slot"] = r.Header.Slot,
        ["local"] = r.Header.Local, ["result"] = r.Footer?.Result, ["waves"] = r.Footer?.Waves, ["cut"] = r.Cut, ["size"] = r.Size,
        ["version"] = r.Header.GameVersion, ["replay"] = _s.Game.RecordingState(r.Path, r.Header),
        ["card"] = r.Footer?.Card is { } c ? CardJson(c) : null,
        // The creature of the wave the game ended on, as the game's match history shows it;
        // a game left before wave 1 shows wave 1's.
        ["wave_icon"] = _s.Game.WaveIcon(Math.Max(1, r.Footer?.Waves ?? 1)),
    };

    /// <summary>
    /// Every recording, newest first, as JSON: each its file, map, queue, whether it is local, its
    /// result, whether it was cut and the game version it was played on (what a search or filter
    /// of the list looks at). Reads the head and end of each recording not read yet.
    /// </summary>
    public string RecordingIndexJson()
    {
        RequireModsMenu("RecordingIndexJson");
        if (_s.Record == null) { return "[]"; }
        return Json.Write(RecordingList.Of(_s.Record.Folder, int.MaxValue).Select<RecordingSummary, object?>(r => new Dictionary<string, object?>
        {
            ["file"] = System.IO.Path.GetFileName(r.Path), ["map"] = r.Header.Map, ["queue"] = r.Header.Queue, ["local"] = r.Header.Local,
            ["result"] = r.Footer?.Result, ["cut"] = r.Cut, ["version"] = r.Header.GameVersion,
        }).ToList());
    }

    /// <summary>
    /// The recordings named in <paramref name="files"/> (a JSON list of file names in the recordings
    /// folder), in that order, as <see cref="RecordingsJson(int)"/> lists them. A name that is not
    /// a recording there is left out.
    /// </summary>
    public string RecordingsNamedJson(string files)
    {
        RequireModsMenu("RecordingsNamedJson");
        var names = JsonTree.Parse(files) as IReadOnlyList<object?> ?? throw new ArgumentException("RecordingsNamedJson: a JSON list of file names");
        if (names.Count > RecordingsPage) { throw new ArgumentException($"RecordingsNamedJson: at most {RecordingsPage} recordings"); }
        var listed = new List<object?>();
        foreach (var name in names.OfType<string>())
        {
            if (RecordingPath(name).Path is not { } path) { continue; }
            try { listed.Add(Listed(RecordingList.Summarise(path))); }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException || e is DemoFormatException)
            {
                // A file this version cannot read as a recording, now or at all: left out, as from the list.
            }
        }
        return Json.Write(new Dictionary<string, object?> { ["total"] = listed.Count, ["recordings"] = listed });
    }

    /// <summary>The reading ahead of the page after the last listing.</summary>
    internal System.Threading.Tasks.Task RecordingsReadAhead { get; private set; } = System.Threading.Tasks.Task.CompletedTask;

    // A recording's card as the list draws it, each unit as the game's icon.
    private Dictionary<string, object?> CardJson(RecordingCard c)
    {
        string Image(string icon) => icon.Length == 0 ? "" : "hud/img/" + icon;
        List<object?> Units(IReadOnlyList<(string Type, int Count)> units) => units
            .Select<(string Type, int Count), object?>(u => new Dictionary<string, object?> { ["icon"] = _s.Game.UnitIcon(u.Type), ["count"] = u.Count }).ToList();
        return new Dictionary<string, object?>
        {
            ["value"] = c.Value, ["workers"] = c.Workers, ["income"] = c.Income, ["leak_first"] = c.LeakFirst, ["leak_second"] = c.LeakSecond,
            ["wave_icon"] = _s.Game.UnitIcon(c.WaveUnit), ["legion_icon"] = Image(c.LegionIcon), ["spell_icon"] = Image(c.SpellIcon),
            ["opening"] = Units(c.Opening), ["build"] = Units(c.Build),
        };
    }

    /// <summary>How many recordings a page of the Mods page lists at most (fewer when fewer fit the screen).</summary>
    public const int RecordingsPage = 20;

    /// <summary><see cref="RecordingsPage"/>, for the Mods page.</summary>
    public int RecordingsPageSize => RecordingsPage;

    /// <summary>
    /// Plays the recording named <paramref name="file"/> in the recordings folder (a name only:
    /// nothing outside the folder plays). Null, or why not.
    /// </summary>
    public string? Watch(string file, bool accept = false)
    {
        RequireModsMenu("Watch");
        var (path, problem) = RecordingPath(file);
        if (path == null) { return problem; }
        Require();
        return _s.Game.Watch(path, accept);
    }

    /// <summary>
    /// Whether the recording named <paramref name="file"/> plays on the running game, as JSON:
    /// <c>kind</c> (Same, Translated, Refused) and the <c>lines</c> to show before watching.
    /// </summary>
    public string WatchCheck(string file)
    {
        RequireModsMenu("WatchCheck");
        var (path, problem) = RecordingPath(file);
        if (path == null)
        {
            return Json.Write(new Dictionary<string, object?> { ["kind"] = "Refused", ["lines"] = new List<string> { $"This recording cannot be replayed because {problem}." } });
        }
        var check = _s.Game.WatchCheck(path);
        // Still being read: the frame tells the Mods menu once it is (WatchReadNow).
        _readingWatch = check.Contains("\"kind\":\"Reading\"") ? path : null;
        return check;
    }

    private string? _readingWatch;

    /// <summary>True once after a listed recording's check finished: the Recordings tab marks it.</summary>
    internal bool RecordingStatesNow() => _s.Game.RecordingStatesChanged();

    /// <summary>True once, when the recording the Mods menu waits for has been read.</summary>
    internal bool WatchReadNow()
    {
        if (_readingWatch == null || !_s.Game.WatchRead(_readingWatch)) { return false; }
        _readingWatch = null;
        return true;
    }

    /// <summary>
    /// Deletes the recording named <paramref name="file"/> in the recordings folder (a name only).
    /// The file this game records to and the one playing are kept. Null, or why not.
    /// </summary>
    public string? DeleteRecording(string file)
    {
        RequireModsMenu("DeleteRecording");
        var (path, problem) = RecordingPath(file);
        if (path == null) { return problem; }
        var full = System.IO.Path.GetFullPath(path);
        if (_s.Record?.CurrentFile?.Invoke() is { } current && System.IO.Path.GetFullPath(current) == full) { return "this game is being recorded to it"; }
        if (_s.Game.WatchingPath() is { } watching && System.IO.Path.GetFullPath(watching) == full) { return "it is playing"; }
        try
        {
            System.IO.File.Delete(path);
            return null;
        }
        catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
        {
            return $"it could not be deleted: {e.Message}";
        }
    }

    /// <summary>
    /// Moves the recordings that no longer play on this game into the recordings folder's
    /// <c>.old</c> folder, out of the list (the game being recorded stays). Null when it started,
    /// else why not; a card says how many once done.
    /// </summary>
    public string? MoveOldRecordings()
    {
        RequireModsMenu("MoveOldRecordings");
        if (_s.Record == null) { return "recording games is not available"; }
        Require();
        return _s.Game.MoveOldRecordings(_s.Record.Folder, _s.Record.CurrentFile?.Invoke());
    }

    /// <summary>
    /// Saves a copy of the recording named <paramref name="file"/> (a name only) where the player
    /// chooses, keeping of the players' names and ids what the Recordings tab sets. Null, or why not.
    /// </summary>
    public string? ShareRecording(string file)
    {
        RequireModsMenu("ShareRecording");
        var (path, problem) = RecordingPath(file);
        if (path == null) { return problem; }
        if (_s.Record?.CurrentFile?.Invoke() is { } current && System.IO.Path.GetFullPath(current) == System.IO.Path.GetFullPath(path))
        {
            return "this game is still being recorded to it";
        }
        Require();
        return _s.Game.ShareRecording(path, _s.Record!.ShareKeep);
    }

    /// <summary>
    /// Asks which recording to import, then copies it into the recordings folder; the Mods menu is
    /// told once it is in. Null when the dialog opened, else why not.
    /// </summary>
    public string? ImportRecording()
    {
        RequireModsMenu("ImportRecording");
        if (_s.Record == null) { return "recordings are not available"; }
        return _s.Game.ImportRecording(_s.Record.Folder, () => _imported = true);
    }

    private bool _imported;

    /// <summary>True once, when a recording has been imported: the Mods menu shows it.</summary>
    internal bool ImportedNow()
    {
        var now = _imported;
        _imported = false;
        return now;
    }

    /// <summary>Opens one of ProLeak's own pages (github, website, kofi) in the player's browser. Null, or why not.</summary>
    public string? OpenLink(string name)
    {
        RequireModsMenu("OpenLink");
        if (ProLeak.Core.Distribution.ProjectLinks.Url(name) is not { } url) { return $"no link named {name}"; }
        _s.Game.OpenUrl(url);
        return null;
    }

    /// <summary>Sets what a shared recording keeps, from the names of <c>share_keep:</c> (a JSON list). Null, or why not.</summary>
    public string? SetShareKeep(string namesJson)
    {
        RequireModsMenu("SetShareKeep");
        if (_s.Record == null) { return "recordings are not available"; }
        if (JsonTree.Parse(namesJson) is not IReadOnlyList<object?> list || list.Any(n => n is not string)) { return "a list of names"; }
        var keep = ProLeak.Core.Recording.ShareKeeps.Parse(list.OfType<string>(), out var unknown);
        if (unknown.Count > 0) { return $"{unknown[0]} is none of " + string.Join(", ", ProLeak.Core.Recording.ShareKeeps.All.Select(a => a.Name)); }
        _s.Record.SetShareKeep(keep);
        return null;
    }

    // A recording is named by its file name in the recordings folder; nothing outside it plays.
    private (string? Path, string? Problem) RecordingPath(string file)
    {
        if (_s.Record == null) { return (null, "recordings are not available"); }
        var name = System.IO.Path.GetFileName(file ?? "");
        if (name.Length == 0 || name != file || !name.EndsWith(RecordingList.Extension, StringComparison.Ordinal)) { return (null, "a recording is named by its file name"); }
        var path = System.IO.Path.Combine(_s.Record.Folder, name);
        return System.IO.File.Exists(path) ? (path, null) : (null, $"there is no recording {name}");
    }

    /// <summary>Controls the recording playing: pause, resume, rate, leave. Null, or why not.</summary>
    public string? WatchControl(string op, float value)
    {
        RequireModsMenu("WatchControl");
        Require();
        return _s.Game.WatchControl(op, value);
    }

    /// <summary>The recording playing, as JSON, or <c>null</c>.</summary>
    public string WatchStatusJson() => _s.Game.WatchStatusJson();

    /// <summary>
    /// Main thread. Whether any plugin has a unit menu entry (Alt + right-click on a unit opens the
    /// menu), and whether any entry shows on a plain right-click.
    /// </summary>
    public void SetUnitMenuWanted(bool any, bool plain)
    {
        RequireMain("ui.unit_menu");
        _s.UnitMenu.Wanted = any;
        _s.UnitMenu.Plain = plain;
    }

    /// <summary>The leak stream's state, as JSON <c>{enabled, running, port, clients, error}</c>.</summary>
    public string StreamStatusJson() => _s.Stream?.StatusJson() ?? "null";

    /// <summary>Replaces the stream token; clients holding the old one are disconnected.</summary>
    public string? RenewStreamToken()
    {
        RequireModsMenu("RenewStreamToken");
        return _s.Stream == null ? "the stream is not available" : _s.Stream.Renew();
    }

    /// <summary>Sets and saves what the leak stream shares: events, log lines, the world and its rate a second.</summary>
    public void SetStreamShares(bool events, bool log, bool world, int rate)
    {
        RequireModsMenu("SetStreamShares");
        if (_s.Stream == null) { throw new InvalidOperationException("the stream is not available"); }
        _s.Stream.SetShares(events, log, world, rate);
    }

    /// <summary>Turns the leak stream on or off and saves it. Null, or why it could not start.</summary>
    public string? SetStream(bool on)
    {
        RequireModsMenu("SetStream");
        return _s.Stream == null ? "the stream is not available" : _s.Stream.Set(on);
    }

    /// <summary>
    /// Record debug games' state, as JSON <c>{on, capturing, games, official, bytes, work, done,
    /// total, problem}</c>, or <c>null</c> when it is not available.
    /// </summary>
    public string DebugGamesJson() => _s.Debug?.StatusJson() ?? "null";

    /// <summary>Turns Record debug games on or off and saves it; it applies from the next game. Null, or why not.</summary>
    public string? SetDebugGames(bool on)
    {
        RequireModsMenu("SetDebugGames");
        if (_s.Debug == null) { return "debug games are not available"; }
        _s.Debug.Set(on);
        return null;
    }

    /// <summary>
    /// Starts removing every debug game but the one being captured, off the main thread; Record
    /// games' recordings stay. Null when it started, or why not.
    /// </summary>
    public string? ClearDebugGames()
    {
        RequireModsMenu("ClearDebugGames");
        if (_s.Debug == null) { return "debug games are not available"; }
        return _s.Debug.Clear();
    }

    /// <summary>Asks where to save a zip of the official debug games, then writes it. Null when the dialog opened, else why not.</summary>
    public string? ShareDebugGames()
    {
        RequireModsMenu("ShareDebugGames");
        if (_s.Debug is not { } debug) { return "debug games are not available"; }
        if (!debug.Begin("games")) { return "the debug games are already being shared or reported on"; }
        var problem = _s.Game.ShareDebugGames(debug.Folder, debug.CurrentFile?.Invoke(), debug.Finish);
        if (problem != null) { debug.Finish(); }
        return problem;
    }

    /// <summary>
    /// Replays each official debug game against the local server, then asks where to save the
    /// report and writes it. Null when the replays started, else why not.
    /// </summary>
    public string? ShareDebugReport()
    {
        RequireModsMenu("ShareDebugReport");
        if (_s.Debug is not { } debug) { return "debug games are not available"; }
        if (!debug.Begin("report")) { return "the debug games are already being shared or reported on"; }
        var problem = _s.Game.ShareDebugReport(debug.Folder, debug.CurrentFile?.Invoke(), debug.Progress, debug.Finish);
        if (problem != null) { debug.Finish(); }
        return problem;
    }

    /// <summary>True once after the debug games' work moved on: the Mods menu shows it.</summary>
    internal bool DebugChangedNow() => _s.Debug?.ChangedNow() == true;

    private int _friendsChanged;
    private int _friendsJoined;

    /// <summary>Any thread. The friends lobby changed: the Mods menu shows it at the next frame.</summary>
    public void FriendsChanged() => System.Threading.Interlocked.Exchange(ref _friendsChanged, 1);

    /// <summary>Any thread. This player joined a friend's lobby: the Mods menu opens on Multiplayer.</summary>
    public void FriendsJoined() => System.Threading.Interlocked.Exchange(ref _friendsJoined, 1);

    internal bool FriendsChangedNow() => System.Threading.Interlocked.Exchange(ref _friendsChanged, 0) == 1;

    internal bool FriendsJoinedNow() => System.Threading.Interlocked.Exchange(ref _friendsJoined, 0) == 1;

    private int _peopleChanged;

    /// <summary>Any thread. A Steam friend's name or state changed: the open invite list shows it.</summary>
    public void PeopleChanged() => System.Threading.Interlocked.Exchange(ref _peopleChanged, 1);

    internal bool PeopleChangedNow() => System.Threading.Interlocked.Exchange(ref _peopleChanged, 0) == 1;

    private int _installAsked;

    /// <summary>Any thread. The lobby's leader asked this player to install a plugin: the Mods menu asks them.</summary>
    public void InstallAsked() => System.Threading.Interlocked.Exchange(ref _installAsked, 1);

    internal bool InstallAskedNow() => System.Threading.Interlocked.Exchange(ref _installAsked, 0) == 1;

    /// <summary>Record games' state, as JSON <c>{on, folder, file, error}</c>.</summary>
    public string RecordStatusJson() => _s.Record?.StatusJson() ?? "null";

    /// <summary>Turns Record games on or off and saves it; it applies from the next game. Null, or why not.</summary>
    public string? SetRecord(bool on)
    {
        RequireModsMenu("SetRecord");
        if (_s.Record == null) { return "recording games is not available"; }
        _s.Record.Set(on);
        return null;
    }

    public string LogTail(string source, int count)
    {
        var records = _s.Ring?.Snapshot(source.Length == 0 ? null : source) ?? Array.Empty<LogRecord>();
        return Json.Write(records.Skip(Math.Max(0, records.Count - count))
            .Select(r => $"{r.Utc:HH:mm:ss} {r.Level.ToString().ToUpperInvariant()} {r.Source}: {r.Message}").ToList());
    }

    public string StatusJson() => _s.Status();

    /// <summary>
    /// The running game against the build, for the Mods menu: versions, whether anything differs,
    /// every feature not ready with its state and reason, and the messages ProLeak does not know.
    /// </summary>
    public string DriftJson()
    {
        var f = _s.Game.Features;
        var report = f?.Report;
        var features = f == null ? new List<object?>() : f.All.Where(x => x.State != ProLeak.Core.Drift.FeatureState.Ready)
            .Select(x => Plain(new Dictionary<string, object?> { ["id"] = x.Id, ["state"] = x.State.ToString(), ["reason"] = x.Reason })).ToList();
        return Json.Write(new Dictionary<string, object?>
        {
            ["built"] = report?.Built ?? "", ["running"] = report?.Running ?? "", ["same"] = report?.Same ?? true,
            ["files_differ"] = report?.FilesDiffer ?? false, ["features"] = features, ["unknown"] = _s.Game.UnknownMessages(),
        });
    }

    private static object? Plain(object value) => value;

    /// <summary>Runs a changed feature anyway, from now and at each start while the game still changes it: null when done, else why it cannot.</summary>
    public string? ForceFeature(string id)
    {
        RequireModsMenu("ForceFeature");
        return _s.Game.Features?.Force(id) ?? null;
    }

    /// <summary>Empty when an event, action or feature runs on the running game, else the reason.</summary>
    public string Available(string name)
    {
        var reason = _s.Registry.UnavailableReason(name);
        if (reason == null && _s.Game.Features is { } f && !f.Allowed(name)) { reason = f.Reason(name); }
        return reason ?? "";
    }

    public void SetPluginSettingJson(string id, string key, string json)
    {
        RequireModsMenu("SetPluginSettingJson");
        SetSettingJson(id, key, json);
    }

    public void UiSend(string owner, string json)
    {
        if (Ui == null) { throw new ArgumentException("UI is not available"); }
        var refusal = Ui.Send(owner, json);   // null when sent
        if (refusal != null) { throw new ArgumentException(refusal); }
    }

    public bool IsMainThread() => _host.IsMainThread;

    public long Frame() => _s.Game.Frame;

    public void Log(string owner, string level, string message)
    {
        var l = level switch
        {
            "debug" => LogLevel.Debug,
            "warning" => LogLevel.Warning,
            "error" => LogLevel.Error,
            _ => LogLevel.Info,
        };
        _s.Log.Log(owner, l, message);
    }

    public long Subscribe(string owner, string eventName, bool pre, int priority, PyObject fn)
    {
        RequireMain("proleak.on");
        var handler = new PythonHandler(_host, owner, priority, fn, () => _s.Config.BudgetFor(owner).StopMs,
            () => _s.IsActive(owner));
        var sub = _s.Bus.Subscribe(eventName, pre ? Phase.Pre : Phase.Post, handler);
        return _s.Owners.Add(owner, new OwnedAction("handler", sub.Dispose));
    }

    public long Own(string owner, string kind, PyObject release)
    {
        var budget = _s.Config.BudgetFor(owner).LoadMs;
        return _s.Owners.Add(owner, new OwnedAction(kind, () =>
        {
            using (Py.GIL())
            {
                using var caller = _host.Caller.Enter(owner);
                try
                {
                    _host.Runtime.InvokeMethod("release", owner.ToPython(), budget.ToPython(), release).Dispose();
                }
                catch (Exception e) when (e is not PluginTimeoutException && e is not PluginErrorException)
                {
                    throw PythonHandler.Translate(owner, e);
                }
            }
        }));
    }

    public void Release(long token) => _s.Owners.Remove(token);

    public void ReportError(string owner, string where, string traceback, bool isTimeout) =>
        _s.ReportError(owner, where, traceback, isTimeout);

    /// <summary>The ms after which a handler of the owner's is stopped.</summary>
    public int HandlerStopMs(string owner) => _s.Config.BudgetFor(owner).StopMs;

    /// <summary>A handler's call that returned (<paramref name="what"/>, the function) took this long.</summary>
    public void CallTook(string owner, string what, double ms) => _s.CallTook(owner, what, ms);

    public string ServerKind() => ServerKindNames.Of(_s.Gate.Kind);

    public bool Allows(string capability) => _s.Gate.Allows(CapabilityNames.Parse(capability));

    public void Demand(string capability) => _s.Gate.Demand(CapabilityNames.Parse(capability));

    public volatile bool NeedsTick;

    public void SetNeedsTick(bool value) => NeedsTick = value;

    public string SettingsJson(string owner) => Json.Write(_s.SettingValues(owner));

    /// <summary>
    /// Declares a setting from a plugin's code. <paramref name="min"/> and <paramref name="max"/> are
    /// NaN when unbounded; <paramref name="choices"/> holds one choice per line.
    /// </summary>
    public void DefineSetting(string owner, string key, string type, string label, string subtitle, string help,
        string defaultJson, double min, double max, string choices)
    {
        RequireMain("settings.add");
        if (!System.Text.RegularExpressions.Regex.IsMatch(key, "^[a-z][a-z0-9_]*$"))
        {
            throw new ArgumentException($"setting key '{key}' must be lowercase letters, digits and underscores");
        }
        if (!Enum.TryParse<SettingType>(type, ignoreCase: true, out var kind) || !Enum.IsDefined(typeof(SettingType), kind))
        {
            throw new ArgumentException($"setting type '{type}' must be int, float, bool, string, choice, color, multi or key");
        }
        var values = choices.Length == 0 ? Array.Empty<string>() : choices.Split('\n');
        if ((kind == SettingType.Choice || kind == SettingType.Multi) && values.Length == 0)
        {
            throw new ArgumentException($"{key}: a {type} setting needs choices");
        }
        if (kind == SettingType.Multi && values.Any(v => v.Contains(",")))
        {
            throw new ArgumentException($"{key}: multi choices cannot contain a comma");
        }
        _s.DefineSetting(owner, new SettingSpec(key, kind, label.Length > 0 ? label : key, ParseScalar(defaultJson),
            double.IsNaN(min) ? null : min, double.IsNaN(max) ? null : max, values, subtitle, help));
    }

    public void SetSettingJson(string owner, string key, string json)
    {
        RequireMain("settings.set");
        var raw = ParseScalar(json);
        PluginSettingsStore.Set(_s.SettingSpecs(owner), _s.SettingValues(owner), key, raw);
        _s.SaveSettings(owner);
    }

    public string DataDir(string owner)
    {
        var dir = Path.Combine(_s.DataRoot, owner);
        Directory.CreateDirectory(dir);
        return dir;
    }

    public void RequestReload(string owner, string target)
    {
        if (owner != target) { throw new ArgumentException("a plugin can only reload itself"); }
        _s.RequestReload(owner, target);
    }

    public string ChatPrefix() => _s.Config.ChatPrefix;

    public void ChatSay(string owner, string text)
    {
        RequireMain("chat.say");
        Require();
        _s.Game.ChatSay(text);
    }

    public void ChatSend(string owner, string text)
    {
        RequireMain("chat.send");
        _s.Gate.Demand(Capability.Actions);
        Require();
        _s.Game.ChatSend(text);
    }

    public string AdvancedType(string owner, string name)
    {
        RequireMain("advanced.type");
        _s.Gate.Demand(Capability.RawAccess);
        return _s.Game.AdvancedType(owner, name);
    }

    public long AdvancedPatch(string owner, string target, PyObject? pre, PyObject? post)
    {
        RequireMain("advanced.patch");
        _s.Gate.Demand(Capability.Actions);
        // Python's None arrives as a PyObject wrapping None, not as null.
        return _s.Game.AdvancedPatch(owner, target, NoneToNull(pre), NoneToNull(post));
    }

    private static PyObject? NoneToNull(PyObject? o) => o == null || o.IsNone() ? null : o;

    /// <summary>
    /// The ProLeak feature each bridge method needs on the running game; <c>actions.*</c> stands
    /// for the action the call names. Python reads this table to work out what a plugin needs from
    /// its imports, and each method below checks its own entry.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> GatedFeatures = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Action"] = "actions.*",
        ["AssetBundleLoad"] = "assets.models",
        ["AssetDoodadJson"] = "assets.map",
        ["AssetDoodadSet"] = "assets.map",
        ["AssetDoodadsJson"] = "assets.map",
        ["AssetDoodadsNearJson"] = "assets.map",
        ["AssetEffectPlay"] = "assets.effects",
        ["AssetEffectSwap"] = "assets.effects",
        ["AssetLighting"] = "assets.lighting",
        ["AssetLoaded"] = "assets.resources",
        ["AssetMapReplace"] = "assets.map",
        ["AssetMusicAdd"] = "assets.music",
        ["AssetMusicPlay"] = "assets.music",
        ["AssetMusicStop"] = "assets.music",
        ["AssetPlace"] = "assets.map",
        ["AssetLaneShader"] = "assets.lanes",
        ["AssetPlaySound"] = "assets.sounds",
        ["AssetReplace"] = "assets.resources",
        ["AssetSoundLoad"] = "assets.sounds",
        ["CameraFocus"] = "camera",
        ["CameraJson"] = "camera",
        ["CameraOverview"] = "camera",
        ["CameraOverviewOn"] = "camera",
        ["GroundMark"] = "camera",
        ["Split"] = "camera",
        ["MouseJson"] = "camera",
        ["KeyHeld"] = "camera",
        ["LobbyJson"] = "local-server",
        ["LobbyAct"] = "local-server",
        ["FriendsPickerJson"] = "local-server",
        ["LobbyInstallJson"] = "local-server",
        ["WeeklyWinnerJson"] = "world",
        ["TabBuildJson"] = "world",
        ["RegionJson"] = "world",
        ["UnitReaches"] = "camera",
        ["UnitPanelTake"] = "ui",
        ["UnitPanelShow"] = "ui",
        ["UnitPanelHide"] = "ui",
        ["StandIn"] = "world",
        ["PingsHold"] = "ui",
        ["PaneLook"] = "camera",
        ["PaneFit"] = "camera",
        ["PaneJson"] = "camera",
        ["CameraReset"] = "camera",
        ["CameraInvert"] = "camera",
        ["CameraSet"] = "camera",
        ["ChatSay"] = "chat",
        ["ChatSend"] = "chat",
        ["DataModuleJson"] = "world",
        ["LocalPlayer"] = "world",
        ["Nameplate"] = "ui",
        ["NameplateStyle"] = "ui",
        ["NameplateText"] = "ui",
        ["ModeOn"] = "local-server",
        ["ModePlay"] = "local-server",
        ["ModeRegister"] = "local-server",
        ["PlayLocally"] = "local-server",
        ["PlayClassic"] = "local-server",
        ["SelectJson"] = "world",
        ["Deselect"] = "world",
        ["Pov"] = "camera",
        ["PovJson"] = "camera",
        ["PovSet"] = "camera",
        ["Sound"] = "sounds",
        ["SoundNames"] = "sounds",
        ["ShareRecording"] = "recorder",
        ["MoveOldRecordings"] = "recorder",
        ["SoundUnit"] = "sounds",
        ["UnitJson"] = "world",
        ["UnitsJson"] = "world",
        ["Watch"] = "playback",
        ["WatchControl"] = "playback",
        ["WorldJson"] = "world",
        ["WorldStamp"] = "world",
        ["WorldHeaderJson"] = "world",
        ["WorldUnitJson"] = "world",
        ["WorldText"] = "ui",
    };

    /// <summary>The bridge methods' features, as JSON, for the plugin import analysis.</summary>
    public string GatedFeaturesJson() => Json.Write(GatedFeatures.ToDictionary(kv => kv.Key, kv => kv.Value));

    // A feature that changed on the running game is refused until the user forces it (Mods > About > Game version).
    private void Require([System.Runtime.CompilerServices.CallerMemberName] string method = "")
    {
        var feature = GatedFeatures.TryGetValue(method, out var f0) ? f0 : throw new InvalidOperationException($"{method} has no feature in GatedFeatures");
        if (_s.Game.Features is { } f && !f.Allowed(feature)) { throw new FeatureUnavailableException(feature, f.Reason(feature)); }
    }

    private void RequireAction(string name)
    {
        var feature = "actions." + name;
        if (_s.Game.Features is { } f && !f.Allowed(feature)) { throw new ActionUnavailableException(feature, f.Reason(feature)); }
    }

    private void RequireMain(string api)
    {
        if (!_host.IsMainThread) { throw new WrongThreadException(api); }
    }

    // Settings values arrive as JSON scalars from Python's json.dumps.
    private static object? ParseScalar(string json)
    {
        var t = json.Trim();
        if (t == "null") { return null; }
        if (t == "true") { return true; }
        if (t == "false") { return false; }
        if (t.StartsWith("\"") && t.EndsWith("\"") && t.Length >= 2)
        {
            return System.Text.RegularExpressions.Regex.Unescape(t.Substring(1, t.Length - 2));
        }
        if (t.StartsWith("[")) { return JsonTree.Parse(t); }
        if (long.TryParse(t, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var l)) { return l; }
        if (double.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d)) { return d; }
        throw new ArgumentException("settings values must be a string, number, bool, list or null");
    }
}
