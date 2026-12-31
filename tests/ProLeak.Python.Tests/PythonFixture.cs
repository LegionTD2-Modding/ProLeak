using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using ProLeak.Core.Config;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Logging;
using ProLeak.Core.Manifest;
using ProLeak.Core.Ownership;
using ProLeak.Core.Versioning;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

public sealed class Conn : IConnectionSource
{
    public ConnectionSnapshot Current { get; set; } = ConnectionSnapshot.Menu;
}

public sealed class FakeGame : IGameServices
{
    public readonly List<string> Said = new();
    public readonly List<string> Sent = new();
    public long Frame { get; set; } = 1;
    public ProLeak.Core.Drift.FeatureStates? Features { get; set; }
    public IReadOnlyList<IDictionary<string, object?>> UnknownMessages() => new List<IDictionary<string, object?>>();
    public void ChatSay(string text) => Said.Add(text);
    public void ChatSend(string text) => Sent.Add(text);
    public string AdvancedType(string owner, string name) => "System.Text.StringBuilder";
    public readonly List<string> UiSent = new();
    public IDictionary<string, object?>? Unit(int id) => null;
    public IReadOnlyList<IDictionary<string, object?>> Units() => new List<IDictionary<string, object?>>();
    public int LocalPlayer() => 1;
    public long Nameplate(string owner, int unit, string text, string color, double size, bool nameSuffix, double spacing) => unit == 7 ? 70 : 0;
    public (long, string?, double?, double?) LastStyle;
    public event Action<long>? NameplateGone;
    public string? World;
    public int WorldReads;
    public int HeaderReads;
    public int UnitReads;
    public string? WorldJson()
    {
        WorldReads++;
        return World;
    }

    // The header and one unit, from the whole world the test gives.
    public string? WorldHeaderJson()
    {
        HeaderReads++;
        if (World == null || System.Text.Json.Nodes.JsonNode.Parse(World) is not System.Text.Json.Nodes.JsonObject w) { return World; }
        w["units"] = new System.Text.Json.Nodes.JsonArray();
        return w.ToJsonString();
    }

    public string WorldUnitJson(short id)
    {
        UnitReads++;
        if (World == null || System.Text.Json.Nodes.JsonNode.Parse(World) is not System.Text.Json.Nodes.JsonObject w || w["units"] is not System.Text.Json.Nodes.JsonArray units) { return "null"; }
        foreach (var u in units)
        {
            if (u?["id"]?.GetValue<int>() == id) { return u.ToJsonString(); }
        }
        return "null";
    }
    public long Stamp { get; set; } = 1;
    public long WorldStamp() => Stamp;
    public System.Collections.Generic.List<string> DataRead { get; } = new();
    public string DataModuleJson(string module)
    {
        DataRead.Add(module);
        return Data.TryGetValue(module, out var json) ? json : module == "units" ? "{\"peewee_unit_id\":{\"name\":\"Peewee\"}}" : "{}";
    }
    public void DropPlate(long handle) => NameplateGone?.Invoke(handle);
    public void NameplateStyle(long handle, string? color, double? size, double? spacing) => LastStyle = (handle, color, size, spacing);
    public long WorldText(string owner, double x, double z, string text, string color, double size) => 71;
    public event Action<long>? GroundMarkGone;
    public bool InGame { get; set; } = true;
    public readonly Dictionary<long, (string Owner, string Kind, double X, double Z, double Width, double Depth, double Opacity, Dictionary<string, object?> Data)> GroundMarks = new();
    private long _nextMark = 100;
    public long GroundMark(string owner, string kind, double x, double z, double width, double depth, double opacity, Dictionary<string, object?> data)
    {
        if (!InGame) { return 0; }
        GroundMarks[++_nextMark] = (owner, kind, x, z, width, depth, opacity, data);
        return _nextMark;
    }
    public void GroundMarkMove(long handle, double x, double z) => GroundMarks[handle] = GroundMarks[handle] with { X = x, Z = z };
    public void GroundMarkRemove(long handle) => GroundMarks.Remove(handle);
    public void LeaveGame()
    {
        var gone = new List<long>(GroundMarks.Keys);
        GroundMarks.Clear();
        foreach (var h in gone) { GroundMarkGone?.Invoke(h); }
    }
    public string? ShareGroundImage(string owner, string path) => "proleak/ground/" + owner + "/" + System.IO.Path.GetFileName(path);
    public readonly List<long> PlatesRemoved = new();
    public IDictionary<string, double>? CameraValues;
    public readonly List<string> Watched = new();
    public string CameraJson() => "{}";
    public void CameraSet(IDictionary<string, double> values) => CameraValues = values;
    public int CameraCalls;
    public void CameraFocus(int unit) => CameraCalls++;
    public (string Name, IDictionary<string, string> Args)? LastAction;
    public (string, string)? LastSound;
    public bool Action(string name, IDictionary<string, string> args) { LastAction = (name, args); return true; }
    public void Sound(string kind, string name, float x, float z) => LastSound = (kind, name);
    public int LastSoundUnit;
    public IReadOnlyList<string> Sounds = Array.Empty<string>();
    public void SoundUnit(string kind, string path, int unit)
    {
        LastSound = (kind, path);
        LastSoundUnit = unit;
    }
    /// <summary>The game's own exception a game member throws when read too early, or null.</summary>
    public Exception? SoundNamesThrow { get; set; }
    public IReadOnlyList<string> SoundNames() => SoundNamesThrow is { } e ? throw e : Sounds;
    public List<string> SoundFiles { get; } = new();
    public Dictionary<string, string?> Placed { get; } = new();
    public List<long> Tracks { get; } = new();
    public List<long> Freed { get; } = new();
    public long? Playing { get; private set; }
    private long _assetHandles;
    public long SoundLoad(string path, string gamePath)
    {
        SoundFiles.Add(path);
        return ++_assetHandles;
    }
    public long BundleLoad(string path)
    {
        SoundFiles.Add(path);
        return ++_assetHandles;
    }
    public string AssetState(long handle) => "ready";
    public IReadOnlyList<string> BundleNames(long bundle) => new[] { "assets/tower.prefab" };
    public void AssetFree(long handle) => Freed.Add(handle);
    public void ResourcePlace(string target, string? source) => Placed[target] = source;
    public void MusicTracks(IReadOnlyList<long> sounds)
    {
        Tracks.Clear();
        Tracks.AddRange(sounds);
    }
    public void MusicPlay(long sound) => Playing = sound;
    public void MusicStop() => Playing = null;
    public IReadOnlyList<string> Loaded() => new[] { "Sounds/Music/Menu" };
    public Dictionary<string, ProLeak.Core.GameAssets.DoodadLook?> Doodads { get; } = new();
    public Dictionary<string, string> Added { get; } = new();
    public Dictionary<string, string?> Swaps { get; } = new();
    public Dictionary<long, string> Effects { get; } = new();
    public Dictionary<long, int> EffectUnits { get; } = new();
    public string? Map { get; private set; }
    public ProLeak.Core.GameAssets.LightingLook? Light { get; private set; }
    private const string Pine = "{\"path\":\"Trees/Pine\",\"x\":10,\"y\":0,\"z\":20,\"turn\":0,\"scale\":1,\"visible\":true,\"effect\":\"\",\"children\":0}";
    // The pine stands at (10, 20).
    public string DoodadsJson(double x, double z, double radius) =>
        (10 - x) * (10 - x) + (20 - z) * (20 - z) <= radius * radius ? "[" + Pine + "]" : "[]";
    public string DoodadJson(string path) => path == "Trees/Pine" ? Pine : "null";
    public System.Collections.Generic.List<string> Precached { get; } = new();
    public System.Collections.Generic.List<string> Screened { get; } = new();
    public void AssetPrecache(System.Collections.Generic.IReadOnlyList<string> paths, bool screen)
    {
        Precached.AddRange(paths);
        if (screen) { Screened.AddRange(paths); }
    }
    public void DoodadSet(string path, ProLeak.Core.GameAssets.DoodadLook? look) => Doodads[path] = look;
    public void DoodadAdd(string id, string like, ProLeak.Core.GameAssets.DoodadLook look)
    {
        Added[id] = like;
        Doodads[id] = look;
    }
    public void DoodadRemove(string id) => Added.Remove(id);
    public void EffectSwap(string from, string? to) => Swaps[from] = to;
    public Dictionary<long, (int Lane, string Material, string? Display, bool Surface, float Lift)> LaneShaders { get; } = new();
    public Dictionary<long, Dictionary<string, float[]>> LaneValues { get; } = new();
    public long LaneShaderStart(int lane, string material, string? display, bool feedback, bool surface, int width, int height, float lift)
    {
        LaneShaders[++_assetHandles] = (lane, material, display, surface, lift);
        LaneValues[_assetHandles] = new Dictionary<string, float[]>();
        return _assetHandles;
    }
    public void LaneShaderSet(long shader, string name, float[] value) => LaneValues[shader][name] = value;
    public Dictionary<long, IReadOnlyDictionary<string, float>> LaneUnitValues { get; } = new();
    public void LaneShaderUnitValues(long shader, IReadOnlyDictionary<string, float> values) => LaneUnitValues[shader] = values;
    public void LaneShaderStop(long shader) => LaneShaders.Remove(shader);

    public long EffectPlay(string path, float x, float z, float y, float seconds, float scale, int unit)
    {
        Effects[++_assetHandles] = path;
        EffectUnits[_assetHandles] = unit;
        return _assetHandles;
    }
    public void EffectStop(long effect) => Effects.Remove(effect);
    public void MapReplace(string? model) => Map = model;
    public void Lighting(ProLeak.Core.GameAssets.LightingLook? look) => Light = look;
    /// <summary>The data modules' JSON by name; "{}" (not loaded) for any other.</summary>
    public Dictionary<string, string> Data { get; } = new();
    public void CameraReset() => CameraCalls++;
    public bool? Inverted;
    public void CameraInvert(bool on) => Inverted = on;
    public bool Overview { get; set; }
    public string? OverviewRefused { get; set; }
    public string? CameraOverview(bool on)
    {
        if (OverviewRefused != null) { return OverviewRefused; }
        Overview = on;
        return null;
    }
    public bool CameraOverviewOn() => Overview;
    public IReadOnlyList<ProLeak.Core.World.ScreenArea>? Panes { get; private set; }
    public Dictionary<int, ProLeak.Core.World.PaneLook> Looks { get; } = new();
    public bool SplitRefused { get; set; }
    public bool FollowsMouse { get; private set; }
    public bool Split(IReadOnlyList<ProLeak.Core.World.ScreenArea> areas, bool followMouse = false)
    {
        if (SplitRefused) { return false; }
        Panes = areas;
        FollowsMouse = followMouse;
        return true;
    }
    public void Unsplit() => Panes = null;
    public string MouseJson() => "{\"x\": 0.75, \"y\": 0.5, \"pane\": 1, \"map\": [22.5, 48.0]}";
    /// <summary>Unit 7 reaches what stands left of x 50; no other unit reaches anything.</summary>
    public bool UnitReaches(short unit, double x, double z) => unit == 7 && x < 50;
    public string RegionJson(string name) => name == "Spawn1" ? "[11.5, 97.5, 13.5, 99.5]" : "null";
    public Dictionary<long, short> Panels { get; } = new();
    public List<long> PanelsShown { get; } = new();
    public int PanelsHidden { get; private set; }
    public List<bool> PanelsFollow { get; } = new();
    public long UnitPanelTake(short unit, bool follow)
    {
        if (unit == 99) { return 0; }
        PanelsFollow.Add(follow);
        Panels[Panels.Count + 1] = unit;
        return Panels.Count;
    }
    public void UnitPanelShow(long handle) => PanelsShown.Add(handle);
    public void UnitPanelHide() => PanelsHidden++;
    public void UnitPanelDrop(long handle) => Panels.Remove(handle);
    /// <summary>Fighter 10 fought for placed fighter 9; no other fighter has a stand-in.</summary>
    public List<(short Placed, string Owner)> StandIns { get; } = new();
    public short StandIn(short fighter, string owner)
    {
        if (fighter != 10) { return -1; }
        StandIns.Add((9, owner));
        return 9;
    }
    public void StandInRelease(short placed, string owner) => StandIns.Remove((placed, owner));
    public List<bool> RightClickPingsSet { get; } = new();
    public void RightClickPings(bool on) => RightClickPingsSet.Add(on);
    /// <summary>Units 3 and 7 can be selected; the selection as the game holds it.</summary>
    public List<short> Selection { get; } = new();
    public IReadOnlyList<short> SelectUnits(IReadOnlyList<short> units, bool add)
    {
        var (clear, select) = ProLeak.Core.World.SelectionPlan.For(Selection, units, add, u => u == 3 || u == 7);
        if (clear) { Selection.Clear(); }
        Selection.AddRange(select);
        return units.Where(Selection.Contains).Distinct().ToList();
    }
    public void DeselectUnits(IReadOnlyList<short>? units)
    {
        if (units == null) { Selection.Clear(); } else { Selection.RemoveAll(units.Contains); }
    }
    public List<ushort> TabBuildsRead { get; } = new();
    public string TabBuildJson(ushort player)
    {
        TabBuildsRead.Add(player);
        return "[{\"unit\": 31, \"type\": \"peewee_unit_id\", \"x\": 12.5, \"z\": 20.0, \"placed_at\": 64000}]";
    }
    public string WeeklyWinnerJson() => "{\"displayName\": \"Winner\", \"towerBuild\": {\"Wave\": 9}}";
    public void PaneLook(int pane, ProLeak.Core.World.PaneLook look) => Looks[pane] = look;
    public void PaneFit(int pane, float minX, float minZ, float maxX, float maxZ) =>
        Looks[pane] = ProLeak.Core.World.PaneLook.At((minX + maxX) / 2, (minZ + maxZ) / 2, null);
    public string PaneJson(int pane) => "null";
    public event Action? SplitGone;
    public bool Replay { get; set; }
    public bool Replaying() => Replay;
    public void EndSplit()
    {
        Panes = null;
        SplitGone?.Invoke();
    }
    public bool KeyWatch(string key)
    {
        // Enum.TryParse<KeyCode> takes "F8" and also any number.
        if (key != "F8" && !key.All(char.IsDigit)) { return false; }
        Watched.Add(key);
        return true;
    }
    public void KeyUnwatch(string key) => Watched.Remove(key);
    public readonly HashSet<string> Held = new();
    public bool? KeyHeld(string key) => key is "W" or "Mouse0" || key.All(char.IsDigit) ? Held.Contains(key) : null;
    public void NameplateText(long handle, string text) { }
    public void NameplateRemove(long handle) => PlatesRemoved.Add(handle);
    public ProLeak.Core.World.PovView? PovView;
    public long PovHandle;
    public readonly List<long> PovsEnded = new();
    public event Action<long>? PovGone;
    public long PovStart(int unit, ProLeak.Core.World.PovView view)
    {
        if (unit != 7) { return 0; }
        PovView = view;
        return PovHandle = PovHandle + 80;
    }
    public void PovSet(long handle, ProLeak.Core.World.PovView view) => PovView = view;
    public void PovEnd(long handle) => PovsEnded.Add(handle);
    public string PovJson(long handle) => "{\"unit\":7,\"anchor\":\"head\",\"type\":\"peewee_unit_id\"}";
    public void DropPov(long handle) => PovGone?.Invoke(handle);
    public int LocalPlays;
    public ProLeak.Core.Config.LocalSettings? Local;
    public (string Mode, Func<ProLeak.Server.MatchOptions, string?> Prepare)? ModePlayed;
    public System.Collections.Generic.List<(string Owner, string Path)> SharedImages { get; } = new();
    public string? ShareModeImage(string owner, string path)
    {
        SharedImages.Add((owner, path));
        return "../../proleak/modes/" + owner + "/" + System.IO.Path.GetFileName(path);
    }
    public string? SharePluginIcon(string id, string path) => "proleak/icons/" + id + "/" + System.IO.Path.GetFileName(path);
    public string? PlayMode(ProLeak.Core.Config.LocalSettings settings, string mode, Func<ProLeak.Server.MatchOptions, string?> prepare)
    {
        Local = settings;
        ModePlayed = (mode, prepare);
        return null;
    }
    public string LobbyJson() => "{\"available\": false}";
    public string FriendsPickerJson() => "[]";
    public string LobbyInstallJson() => "null";
    public string? TellHost(string owner, string message, string data) => "not in game";
    public string? LobbyAct(string action, string arg) => "not in game";
    public string? PlayLocally(ProLeak.Core.Config.LocalSettings settings)
    {
        LocalPlays++;
        Local = settings;
        return null;
    }
    public System.Collections.Generic.List<string> Recordings { get; } = new();
    public string WatchCheck(string path) => "{\"kind\":\"Same\",\"lines\":[]}";
    public string RecordingState(string path, ProLeak.Core.Recording.DemoHeader header) => "current";
    public bool RecordingStatesChanged() => false;
    public string? Watch(string path, bool accept)
    {
        Recordings.Add(path);
        return null;
    }
    public string? WatchControl(string op, float value) => null;
    public string WatchStatusJson() => "null";
    public string? Watching { get; set; }
    public string? WatchingPath() => Watching;
    public string? ShareRecording(string path, ProLeak.Core.Recording.ShareKeep keep) { Shared.Add((path, keep)); return null; }
    public List<(string Folder, string? Current)> Moved { get; } = new();
    public string? MoveOldRecordings(string folder, string? current) { Moved.Add((folder, current)); return null; }
    public List<string> Imports { get; } = new();
    public Action? Imported { get; private set; }
    public string? ImportRecording(string folder, Action imported)
    {
        Imports.Add(folder);
        Imported = imported;
        return null;
    }
    /// <summary>The folder the player picks in the folder dialog (null: they cancel).</summary>
    public string? PickedFolder { get; set; }
    public string? ImportPlugin(Func<string, Action<string?>, string?> import)
    {
        if (PickedFolder != null) { import(PickedFolder, _ => { }); }
        return null;
    }
    public readonly System.Collections.Generic.List<(string Path, ProLeak.Core.Recording.ShareKeep Keep)> Shared = new();
    /// <summary>Each debug share asked for: games or report, and the folder.</summary>
    public List<(string Kind, string Folder)> DebugShares { get; } = new();
    public Action<int, int>? DebugProgress { get; private set; }
    public Action? DebugFinished { get; private set; }
    /// <summary>What the next debug share answers (null: it starts).</summary>
    public string? DebugRefusal { get; set; }
    public string? ShareDebugGames(string folder, string? current, Action finished)
    {
        DebugShares.Add(("games", folder));
        DebugFinished = finished;
        return DebugRefusal;
    }
    public string? ShareDebugReport(string folder, string? current, Action<int, int> progress, Action finished)
    {
        DebugShares.Add(("report", folder));
        DebugProgress = progress;
        DebugFinished = finished;
        return DebugRefusal;
    }
    public bool WatchRead(string path) => true;
    public string UnitIcon(string unitType) => "hud/img/icons/" + unitType + ".png";
    public string WaveIcon(int wave) => $"hud/img/icons/Wave{wave}.png";
    public System.Collections.Generic.List<string> Opened { get; } = new();
    public void OpenUrl(string url) => Opened.Add(url);
    public void UiSend(string json) => UiSent.Add(json);
    public (PyObject? Pre, PyObject? Post) LastPatch;
    public long AdvancedPatch(string owner, string target, PyObject? pre, PyObject? post)
    {
        LastPatch = (pre, post);
        return 1;
    }
}

/// <summary>The game's single main thread, as a test double: one thread, run-and-wait.</summary>
public sealed class MainThreadRunner
{
    private readonly System.Collections.Concurrent.BlockingCollection<Action> _work = new();

    public MainThreadRunner()
    {
        var t = new System.Threading.Thread(() => { foreach (var a in _work.GetConsumingEnumerable()) { a(); } })
        {
            IsBackground = true,
            Name = "fake-unity-main",
        };
        t.Start();
    }

    public T Run<T>(Func<T> f)
    {
        T result = default!;
        Exception? error = null;
        using var done = new System.Threading.ManualResetEventSlim();
        _work.Add(() =>
        {
            try { result = f(); }
            catch (Exception e) { error = e; }
            finally { done.Set(); }
        });
        done.Wait();
        if (error != null) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw(); }
        return result;
    }

    public void Run(Action a) => Run(() => { a(); return true; });
}

/// <summary>
/// Starts ProLeak once, the way the game does: on the main thread, Python first, then the
/// bridge; plugins are discovered and loaded by each test after it writes their folders.
/// </summary>
public sealed class PythonFixture : IDisposable
{
    public PythonFixture()
    {
        var dll = Environment.GetEnvironmentVariable("PROLEAK_TEST_PYDLL")
            ?? throw new InvalidOperationException("run tools/py-env.sh and export PROLEAK_TEST_PYDLL");
        Main = new MainThreadRunner();
        Conn = new Conn();
        Game = new FakeGame();
        Ring = new MemoryRingSink(20000);
        Log = new LogHub();
        Log.AddSink(Ring);
        Root = Path.Combine(Path.GetTempPath(), "proleak-it-" + Guid.NewGuid().ToString("N"));
        Runtime = Main.Run(() => ProLeakRuntime.Create(new RuntimeOptions
        {
            Root = Root,
            Python = new PythonOptions
            {
                PythonDll = dll,
                PythonHome = Environment.GetEnvironmentVariable("PROLEAK_TEST_PYHOME"),
                ExtraPaths = new[] { Path.Combine(AppContext.BaseDirectory, "python") },
                RouteStdio = true,
            },
            Connection = Conn,
            Game = Game,
            Log = Log,
            CoreVersion = SemVer.Parse("0.1.0"),
            RegisterEvents = r =>
            {
                r.Register(new EventSpec("chat.send", EventOrigin.Curated, new[]
                {
                    new FieldSpec("text", FieldType.String, typeof(string), editable: true),
                    new FieldSpec("all_chat", FieldType.Bool, typeof(bool), editable: true),
                }, cancellable: true));
                r.Register(new EventSpec("test.tick", EventOrigin.Curated,
                    new[] { new FieldSpec("n", FieldType.Integer, typeof(int), editable: true) }, cancellable: true));
                r.Register(new EventSpec("test.lists", EventOrigin.Curated, new[]
                {
                    new FieldSpec("units", FieldType.List, typeof(IReadOnlyList<int>), editable: true),
                    new FieldSpec("types", FieldType.List, typeof(IReadOnlyList<string>), editable: true),
                }, cancellable: true));
            },
        }));
        // The tests read the plugins' info lines, which the game writes only in developer mode.
        Log.Least = LogLevel.Debug;
        Runtime.Plugins.HandlerFaulted += (owner, where, e) => Faults.Add((owner, where, e));
        Runtime.Plugins.ErrorReported += (owner, where, tb, timeout) => Errors.Add((owner, where, tb, timeout));
        Main.Run(() => Runtime.LoadPlugins());   // nothing installed yet: the product's first start
    }

    public MainThreadRunner Main { get; }
    public Conn Conn { get; }
    public FakeGame Game { get; }
    public MemoryRingSink Ring { get; }
    public LogHub Log { get; }
    public string Root { get; }
    public ProLeakRuntime Runtime { get; }
    public PythonHost Host => Runtime.Host;
    public EventRegistry Registry => Runtime.Registry;
    public EventBus Bus => Runtime.Bus;
    public OwnershipRegistry Owners => Runtime.Owners;
    public List<(string Owner, string Event, Exception Error)> Faults { get; } = new();
    public List<(string Owner, string Where, string Tb, bool Timeout)> Errors { get; } = new();

    public void Dispose() { }   // CPython cannot be restarted in-process; the test host exits instead
}

[CollectionDefinition("python")]
public sealed class PythonCollection : ICollectionFixture<PythonFixture> { }
