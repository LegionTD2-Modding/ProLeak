using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using ProLeak.Python;
using Python.Runtime;

namespace ProLeak.Game;

internal sealed class GameServices : IGameServices
{
    public ProLeak.Core.Drift.FeatureStates? Features { get; set; }

    public System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IDictionary<string, object?>> UnknownMessages() =>
        Net.NetTaps.Unknown.All.Select(Row).ToList();

    private static System.Collections.Generic.IDictionary<string, object?> Row(ProLeak.Core.Drift.UnknownMessage u) =>
        new System.Collections.Generic.Dictionary<string, object?>
        {
            ["name"] = u.Name, ["tag"] = Convert.ToInt32(u.Tag), ["subject"] = Convert.ToInt32(u.Subject), ["count"] = u.Count, ["detail"] = u.Detail,
        };

    private ProLeakRuntime? _runtime;
    private Advanced.AdvancedApi? _advanced;

    public void Attach(ProLeakRuntime runtime, Advanced.AdvancedApi? advanced)
    {
        _runtime = runtime;
        _advanced = advanced;
    }

    public long Frame => _runtime?.Frame ?? 0;

    /// <summary>Told about a ProLeak call that took longer than <see cref="SlowMs"/>.</summary>
    public Action<string>? Slow { get; set; }

    /// <summary>Told about a failure that ProLeak works around.</summary>
    public Action<string>? Warn { get; set; }

    private const double SlowMs = 10;

    private T Timed<T>(string what, Func<T> call)
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var result = call();
        var ms = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (ms > SlowMs) { Slow?.Invoke($"{what} took {ms:F0} ms"); }
        return result;
    }

    private readonly ProLeak.Core.Ui.ChatHold _chat = new(HudApi.WriteGameChatOutput);

    public void ChatSay(string text) => _chat.Say(text, HudApi.CurrentView);

    /// <summary>Each frame: the chat lines said while the game started go out once its view loads.</summary>
    public void TickChat()
    {
        if (_chat.Held > 0) { _chat.Tick(HudApi.CurrentView); }
    }

    public void ChatSend(string text) => HudApi.SendInGameChatMessage(text);

    public string AdvancedType(string owner, string name) =>
        (_advanced ?? throw new System.InvalidOperationException("advanced API unavailable")).ResolveType(owner, name);

    private readonly Action<string>? _uiSink;

    /// <param name="uiSink">The UI host's send, or null when the UI is disabled.</param>
    public GameServices(Action<string>? uiSink)
    {
        _uiSink = uiSink;
    }
    /// <summary>Copies a mode's card picture for the game's UI (set once the UI is installed).</summary>
    public Func<string, string, string>? ImageShare { get; set; }

    /// <summary>Copies a plugin's icon for the game's UI (set once the UI is installed).</summary>
    public Func<string, string, string>? IconShare { get; set; }

    public string? SharePluginIcon(string id, string path)
    {
        try { return IconShare?.Invoke(id, path); }
        catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { return null; }
    }

    public string? ShareModeImage(string owner, string path)
    {
        try { return ImageShare?.Invoke(owner, path); }
        catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { return null; }
    }

    public void UiSend(string json)
    {
        Ui.SendIcons.Hidden.Heard(json);
        _uiSink?.Invoke(json);
    }

    /// <summary>Set by the plugin at startup.</summary>
    private Ui.Nameplates? _plates;

    public Ui.Nameplates? Plates
    {
        get => _plates;
        set
        {
            _plates = value;
            if (value != null) { value.Gone += h => NameplateGone?.Invoke(h); }
        }
    }

    public event System.Action<long>? NameplateGone;

    /// <summary>Set by the plugin at startup.</summary>
    private Ui.PovCamera? _pov;

    public Ui.PovCamera? Pov
    {
        get => _pov;
        set
        {
            _pov = value;
            if (value != null) { value.Gone += h => PovGone?.Invoke(h); }
        }
    }

    public event System.Action<long>? PovGone;

    public ProLeak.Core.World.WorldPump? WorldSource { get; set; }

    // A whole read slow enough to tell: how much of it the game's tables took, and how much the JSON.
    public string? WorldJson()
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var json = WorldSource?.Json();
        var ms = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (ms > SlowMs && WorldSource is { } w)
        {
            Slow?.Invoke($"world read took {ms:F0} ms (game {w.LastReadMs:F0} ms, json {ms - w.LastReadMs:F0} ms, {w.LastUnits} units)");
        }
        return json;
    }

    public string? WorldHeaderJson() => Timed("world header read", () => WorldSource?.HeaderJson());

    public string WorldUnitJson(short id) => WorldSource?.UnitJson(id) ?? "null";
    public long WorldStamp() => WorldSource?.Stamp() ?? 0;

    public World.DataCatalog Data { get; } = new();

    // The emote wheel lives in the HUD, the other modules in the game's data tables.
    public string DataModuleJson(string module) => Timed($"game data {module}",
        () => module == "emotes" ? Requests.ClientRequestFacts.EmoteModuleJson() : Data.ModuleJson(module));

    // Unit ids are shorts in the game; an id outside that range names no unit.
    private static short UnitId(int id) =>
        id < short.MinValue || id > short.MaxValue ? World.GameWorld.NoUnit : Convert.ToInt16(id);

    public System.Collections.Generic.IDictionary<string, object?>? Unit(int id) => World.GameWorld.Describe(UnitId(id));

    public System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IDictionary<string, object?>> Units()
    {
        var list = new System.Collections.Generic.List<System.Collections.Generic.IDictionary<string, object?>>();
        foreach (var id in World.GameWorld.LiveUnits())
        {
            var d = World.GameWorld.Describe(id);
            if (d != null) { list.Add(d); }
        }
        return list;
    }

    public int LocalPlayer() => World.GameWorld.LocalPlayer();

    public long Nameplate(string owner, int unit, string text, string color, double size, bool nameSuffix, double spacing) =>
        Timed($"nameplate on unit {unit}", () => Plates?.Add(owner, UnitId(unit), text, color, Convert.ToSingle(size), nameSuffix, Convert.ToSingle(spacing)) ?? 0);

    public void NameplateStyle(long handle, string? color, double? size, double? spacing) =>
        Plates?.SetStyle(handle, color, size.HasValue ? Convert.ToSingle(size.Value) : null, spacing.HasValue ? Convert.ToSingle(spacing.Value) : null);

    public long WorldText(string owner, double x, double z, string text, string color, double size) =>
        Plates?.AddWorld(owner, Convert.ToSingle(x), Convert.ToSingle(z), text, color, Convert.ToSingle(size)) ?? 0;

    public void NameplateText(long handle, string text) => Plates?.SetText(handle, text);

    public void NameplateRemove(long handle) => Plates?.Remove(handle);

    public event System.Action<long>? GroundMarkGone
    {
        add => Ui.GroundMarks.Gone += value;
        remove => Ui.GroundMarks.Gone -= value;
    }

    public long GroundMark(string owner, string kind, double x, double z, double width, double depth, double opacity,
        System.Collections.Generic.Dictionary<string, object?> data) =>
        Timed($"ground mark of {owner}", () => Ui.GroundMarks.Add(owner, kind, Convert.ToSingle(x), Convert.ToSingle(z), Convert.ToSingle(width),
            Convert.ToSingle(depth), Convert.ToSingle(opacity), data));

    public void GroundMarkMove(long handle, double x, double z) => Ui.GroundMarks.Move(handle, Convert.ToSingle(x), Convert.ToSingle(z));

    public void GroundMarkRemove(long handle) => Ui.GroundMarks.Remove(handle);

    /// <summary>Copies a plugin's picture for the ground (set once the UI is installed).</summary>
    public Func<string, string, string>? GroundImageShare { get; set; }

    public string? ShareGroundImage(string owner, string path)
    {
        try { return GroundImageShare?.Invoke(owner, path); }
        catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { return null; }
    }

    public string CameraJson()
    {
        var cam = UnityEngine.Camera.main;
        if (cam == null) { return "null"; }
        var t = cam.transform;
        return ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["x"] = t.position.x, ["y"] = t.position.y, ["z"] = t.position.z,
            ["yaw"] = t.eulerAngles.y, ["pitch"] = t.eulerAngles.x, ["fov"] = cam.fieldOfView,
        });
    }

    public void CameraSet(System.Collections.Generic.IDictionary<string, double> v)
    {
        var cam = UnityEngine.Camera.main;
        if (cam == null) { return; }
        var t = cam.transform;
        var pos = t.position;
        var rot = t.eulerAngles;
        float Get(string k, float fallback) => v.TryGetValue(k, out var d) ? Convert.ToSingle(d) : fallback;
        if (v.ContainsKey("x") || v.ContainsKey("y") || v.ContainsKey("z"))
        {
            // The game moves the camera's anchor; the camera stands where it does from it.
            var offset = t.parent != null ? pos - t.parent.position : UnityEngine.Vector3.zero;
            CameraApi.SetCameraPosition(new UnityEngine.Vector3(Get("x", pos.x), Get("y", pos.y), Get("z", pos.z)) - offset);
        }
        if (v.ContainsKey("yaw") || v.ContainsKey("pitch")) { Ui.PluginCamera.Turn(cam, UnityEngine.Quaternion.Euler(Get("pitch", rot.x), Get("yaw", rot.y), rot.z)); }
        if (v.TryGetValue("fov", out var fov)) { cam.fieldOfView = Convert.ToSingle(fov); }
    }

    public void CameraFocus(int unit) => CameraApi.FocusCameraOnUnit(UnitId(unit), true);

    public string? CameraOverview(bool on) => Ui.SpectatorOverview.Set(on);

    public bool CameraOverviewOn() => Ui.SpectatorOverview.On;

    public bool Split(System.Collections.Generic.IReadOnlyList<ProLeak.Core.World.ScreenArea> areas, bool followMouse = false) =>
        !Ui.SpectatorOverview.Shown && Ui.ScreenPanes.Shared.Begin(areas, "plugin", followMouse);


    public string MouseJson() => Ui.ScreenPanes.Shared.MouseJson();

    // The game writes its own types with Newtonsoft.Json, which it ships: the winner as it would save it.
    private static readonly System.Reflection.MethodInfo? JsonWrite = GameSurface.Method("game.json-write");

    public string WeeklyWinnerJson()
    {
        var winner = Assets.Api.ConfigApi.LastWeekWinner;
        return winner == null || JsonWrite == null ? "null" : JsonWrite.Invoke(null, new object[] { winner }) as string ?? "null";
    }

    public string TabBuildJson(ushort player) => World.TabBuild.Json(player, Started);

    public IReadOnlyList<short> SelectUnits(IReadOnlyList<short> units, bool add) =>
        Started ? World.UnitSelect.Select(units, add) : throw new InvalidOperationException("world.select: no game is running");

    public void DeselectUnits(IReadOnlyList<short>? units)
    {
        if (!Started) { throw new InvalidOperationException("world.deselect: no game is running"); }
        World.UnitSelect.Deselect(units);
    }

    public string RegionJson(string name) => World.Regions.Json(name, Started);

    private ProLeak.Core.Ui.KeptPanels<Ui.UnitPanels.Taken>? _panels;

    private ProLeak.Core.Ui.KeptPanels<Ui.UnitPanels.Taken> Panels =>
        _panels ??= new(unit => Timed("unit panel take", () => Ui.UnitPanels.Take(unit, Started)));

    public long UnitPanelTake(short unit, bool follow) => Panels.Take(unit, follow);

    public void UnitPanelShow(long handle)
    {
        if (Panels.Get(handle) is { } taken) { Ui.UnitPanels.Show(taken); }
    }

    public void UnitPanelHide() => Ui.UnitPanels.Hide();

    public void UnitPanelDrop(long handle) => Panels.Drop(handle);

    public short StandIn(short fighter, string owner) => Started ? World.StandIns.Stand(fighter, owner) : World.GameWorld.NoUnit;

    public void StandInRelease(short placed, string owner) => World.StandIns.Release(placed, owner);

    /// <summary>The unit dies or the game hides it: the panels that follow it are taken one last time.</summary>
    public void UnitLeaving(short unit) => _panels?.Leaving(unit);

    public void RightClickPings(bool on) => Ui.RightClickPings.On = on;

    public void Unsplit()
    {
        if (Ui.ScreenPanes.Shared.Holder == "plugin") { Ui.ScreenPanes.Shared.End(); }
    }

    public void PaneLook(int pane, ProLeak.Core.World.PaneLook look) => Ui.ScreenPanes.Shared.Look(pane, look);

    public void PaneFit(int pane, float minX, float minZ, float maxX, float maxZ) => Ui.ScreenPanes.Shared.Fit(pane, minX, minZ, maxX, maxZ);

    public string PaneJson(int pane) => Ui.ScreenPanes.Shared.Json(pane);

    private System.Action? _splitGone;
    private bool _splitWatched;

    public event System.Action? SplitGone
    {
        add
        {
            if (!_splitWatched)
            {
                _splitWatched = true;
                Ui.ScreenPanes.Shared.Gone += holder =>
                {
                    if (holder == "plugin") { _splitGone?.Invoke(); }
                };
            }
            _splitGone += value;
        }
        remove => _splitGone -= value;
    }

    public bool Replaying() => Local?.IsWatching == true;

    public void CameraReset() => CameraApi.ResetCamera();

    public void CameraInvert(bool on) => Ui.PluginCamera.Invert(on);

    /// <summary>Set by the plugin at startup.</summary>
    public LocalServer.LocalHost? Local { get; set; }

    public string? PlayLocally(ProLeak.Core.Config.LocalSettings settings) => Local == null ? "The local server is not available." : Local.Play(settings);

    public string? PlayMode(ProLeak.Core.Config.LocalSettings settings, string mode, Func<ProLeak.Server.MatchOptions, string?> prepare) =>
        Local == null ? "The local server is not available." : Local.Play(settings, mode, prepare);

    /// <summary>The running game's version (gameversion.txt), set by the plugin.</summary>
    public Func<string> GameVersion { get; set; } = () => "";

    public string? Watch(string path, bool accept) =>
        Local == null ? "The local server is not available." : Local.Watch(path, GameVersion(), accept);

    public string WatchCheck(string path) => Local == null
        ? ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["kind"] = "Refused", ["lines"] = new System.Collections.Generic.List<string> { "This recording cannot be replayed because the local server is not available." },
        })
        : Local.WatchCheckJson(path, GameVersion());

    public string RecordingState(string path, ProLeak.Core.Recording.DemoHeader header) =>
        Local == null ? "current" : Local.RecordingState(path, header, GameVersion());

    public bool RecordingStatesChanged() => (Local?.RecordingStatesChanged() ?? false) | System.Threading.Interlocked.Exchange(ref _recordingsMoved, 0) == 1;

    // Set once the old recordings were moved: the Recordings tab is drawn again.
    private int _recordingsMoved;
    private bool _moving;

    public string? MoveOldRecordings(string folder, string? current)
    {
        if (_runtime is not { } runtime) { return "ProLeak is not running"; }
        if (_moving) { return "the old recordings are already being moved"; }
        _moving = true;
        var main = runtime.MainQueue;
        var version = GameVersion();
        // The one playing stays: it is open.
        var keep = current ?? WatchingPath();
        System.Threading.Tasks.Task.Run(() =>
        {
            var (moved, failed) = ProLeak.Core.Recording.RecordingArchive.MoveRefused(folder,
                p => LocalServer.LocalHost.NoLongerPlays(p, version), keep);
            main.Enqueue(() =>
            {
                _moving = false;
                System.Threading.Interlocked.Exchange(ref _recordingsMoved, 1);
                var text = moved == 0 ? "Every recording still plays on this game." : $"{moved} recording(s) moved to recordings/{ProLeak.Core.Recording.RecordingArchive.Folder}.";
                if (failed.Count > 0) { text += $" {failed.Count} could not be moved: {string.Join("; ", failed.Take(3))}."; }
                runtime.Ui.Send(ProLeak.Core.Logging.LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
                {
                    ["op"] = "toast", ["header"] = "Old recordings", ["text"] = text, ["seconds"] = failed.Count > 0 ? 15 : 8, ["until_closed"] = failed.Count > 0,
                }));
            });
        });
        return null;
    }

    public string? WatchControl(string op, float value) => Local == null ? "no recording is playing" : Local.WatchControl(op, value);

    public string WatchStatusJson() => Local?.WatchStatusJson() ?? "null";

    public string? WatchingPath() => Local?.WatchingPath;

    /// <summary>The game's message types, to rewrite a shared recording's messages with; set by the plugin.</summary>
    public System.Collections.Generic.IReadOnlyList<ProLeak.Core.Net.MessageInfo> Messages { get; set; } =
        Array.Empty<ProLeak.Core.Net.MessageInfo>();

    private bool _sharing;

    public string? ShareRecording(string path, ProLeak.Core.Recording.ShareKeep keep)
    {
        if (_runtime is not { } runtime) { return "ProLeak is not running"; }
        if (_sharing) { return "a recording is already being shared"; }
        _sharing = true;
        var messages = Messages;
        var main = runtime.MainQueue;
        void Done(string header, string text, bool error) => main.Enqueue(() =>
        {
            _sharing = false;
            runtime.Ui.Send(ProLeak.Core.Logging.LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
            {
                ["op"] = "toast", ["header"] = header, ["text"] = text, ["seconds"] = error ? 15 : 10, ["until_closed"] = error,
            }));
        });
        Ui.FileDialog.Save("Share a recording", System.IO.Path.GetFileName(path), "ProLeak recording", "ltd2demo", to =>
        {
            if (to == null)
            {
                main.Enqueue(() => _sharing = false);
                return;
            }
            try
            {
                var result = Recording.RecordingShare.Write(path, to, keep, messages);
                var still = result.StillNamed > 0 ? $" {result.StillNamed} message(s) still hold a name inside a text ProLeak could not rewrite." : "";
                Done("Recording shared", $"Saved to {to}.{still}", false);
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException || e is ProLeak.Core.Recording.DemoFormatException
                                      || e is System.IO.InvalidDataException || e is InvalidOperationException)
            {
                Done("The recording could not be shared", e.Message, true);
            }
        }, problem => Done("The recording could not be shared", problem, true));
        return null;
    }

    // A zip of the debug games or their report is being made: one at a time.
    private bool _debugBusy;

    public string? ShareDebugGames(string folder, string? current, Action finished)
    {
        if (_runtime is not { } runtime) { return "ProLeak is not running"; }
        if (_debugBusy) { return "the debug games are already being shared or reported on"; }
        _debugBusy = true;
        var main = runtime.MainQueue;
        var name = "proleak-debug-games-" + DateTime.Now.ToString("yyyyMMdd-HHmm", System.Globalization.CultureInfo.InvariantCulture) + ".zip";
        // Finding the official games reads every capture's header: off the main thread.
        OfficialGames(runtime, folder, current, finished, "The debug games could not be shared", games => main.Enqueue(() =>
            Ui.FileDialog.Save("Share the debug games", name, "Zip archive", "zip", to =>
            {
                if (to == null)
                {
                    main.Enqueue(() => DebugDone(finished));
                    return;
                }
                try
                {
                    var count = ProLeak.Core.Logging.DebugGames.Zip(games, to);
                    DebugToast(runtime, "Debug games shared", $"{count} game(s) saved to {to}. They hold the players' names and account ids.", false, finished);
                }
                catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException || e is System.IO.InvalidDataException)
                {
                    DebugToast(runtime, "The debug games could not be shared", e.Message, true, finished);
                }
            }, problem => DebugToast(runtime, "The debug games could not be shared", problem, true, finished))));
        return null;
    }

    /// <summary>
    /// On a thread-pool thread, the official captures of <paramref name="folder"/>, then
    /// <paramref name="then"/> on that thread (the file dialog opens on the main thread, which
    /// owns the game's window); with none, a toast under <paramref name="header"/> and the work ends.
    /// </summary>
    private void OfficialGames(ProLeakRuntime runtime, string folder, string? current, Action finished, string header,
        Action<System.Collections.Generic.IReadOnlyList<string>> then) =>
        System.Threading.Tasks.Task.Run(() =>
        {
            var games = ProLeak.Core.Logging.DebugGames.Official(folder, current);
            if (games.Count == 0)
            {
                DebugToast(runtime, header, "No game on the official servers has been captured yet.", true, finished);
                return;
            }
            then(games);
        });

    public string? ShareDebugReport(string folder, string? current, Action<int, int> progress, Action finished)
    {
        if (_runtime is not { } runtime) { return "ProLeak is not running"; }
        if (_debugBusy) { return "the debug games are already being shared or reported on"; }
        // The replays run ProLeak's match, which a local game in progress also runs.
        if (LocalServer.LocalHost.ServesTheClient()) { return "leave the local game or the replay first"; }
        _debugBusy = true;
        var main = runtime.MainQueue;
        var maps = System.IO.Path.Combine(UnityEngine.Application.streamingAssetsPath, "Maps");
        var game = GameVersion();
        var proleak = ProLeakPlugin.CoreVersion.ToString();
        var log = runtime.Log;
        OfficialGames(runtime, folder, current, finished, "The report could not be made", games =>
        {
            main.Enqueue(() => progress(0, games.Count));
            var reports = new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object?>>();
            for (var i = 0; i < games.Count; i++)
            {
                reports.Add(Recording.DebugReplay.Of(games[i], maps, game));
                var done = i + 1;
                main.Enqueue(() => progress(done, games.Count));
            }
            var json = ProLeak.Core.Logging.DebugReport.Compose(proleak, game, DateTime.UtcNow, reports);
            log.Log(ProLeak.Core.Logging.LogHub.CoreSource, ProLeak.Core.Logging.LogLevel.Info, $"debug report: {games.Count} game(s) replayed");
            main.Enqueue(() =>
            {
                var name = "proleak-report-" + DateTime.Now.ToString("yyyyMMdd-HHmm", System.Globalization.CultureInfo.InvariantCulture) + ".json";
                Ui.FileDialog.Save("Share the report", name, "ProLeak report", "json", to =>
                {
                    if (to == null)
                    {
                        main.Enqueue(() => DebugDone(finished));
                        return;
                    }
                    try
                    {
                        System.IO.File.WriteAllText(to, json);
                        DebugToast(runtime, "Report shared", $"Saved to {to}. It names no player and holds no account id.", false, finished);
                    }
                    catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
                    {
                        DebugToast(runtime, "The report could not be saved", e.Message, true, finished);
                    }
                }, problem => DebugToast(runtime, "The report could not be saved", problem, true, finished));
            });
        });
        return null;
    }

    private void DebugToast(ProLeakRuntime runtime, string header, string text, bool error, Action finished) => runtime.MainQueue.Enqueue(() =>
    {
        runtime.Ui.Send(ProLeak.Core.Logging.LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["op"] = "toast", ["header"] = header, ["text"] = text, ["seconds"] = error ? 15 : 10, ["until_closed"] = error,
        }));
        DebugDone(finished);
    });

    private void DebugDone(Action finished)
    {
        _debugBusy = false;
        finished();
    }

    private bool _importing;
    private bool _importingPlugin;

    public string? ImportPlugin(Func<string, Action<string?>, string?> import)
    {
        if (_runtime is not { } runtime) { return "ProLeak is not running"; }
        if (_importingPlugin) { return "a plugin is already being imported"; }
        _importingPlugin = true;
        var main = runtime.MainQueue;
        void Toast(string header, string text, bool error) => runtime.Ui.Send(ProLeak.Core.Logging.LogHub.CoreSource, ProLeak.Core.Text.Json.Write(
            new System.Collections.Generic.Dictionary<string, object?>
            {
                ["op"] = "toast", ["header"] = header, ["text"] = text, ["seconds"] = error ? 15 : 10, ["until_closed"] = error,
            }));
        Ui.FileDialog.Folder("Add a plugin: choose the folder that holds its plugin.yml", folder => main.Enqueue(() =>
        {
            _importingPlugin = false;
            if (folder == null) { return; }
            var problem = import(folder, error =>
            {
                if (error == null) { Toast("Plugin added", "It is in Mods, marked Developer.", false); }
                else { Toast("The plugin could not be added", Sentence(error), true); }
            });
            if (problem != null) { Toast("The plugin could not be added", Sentence(problem), true); }
        }), problem => main.Enqueue(() =>
        {
            _importingPlugin = false;
            Toast("The plugin could not be added", problem, true);
        }));
        return null;
    }

    public string? ImportRecording(string folder, Action imported)
    {
        if (_runtime is not { } runtime) { return "ProLeak is not running"; }
        if (_importing) { return "a recording is already being imported"; }
        _importing = true;
        var main = runtime.MainQueue;
        void Done(string header, string text, bool error, bool copied) => main.Enqueue(() =>
        {
            _importing = false;
            runtime.Ui.Send(ProLeak.Core.Logging.LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
            {
                ["op"] = "toast", ["header"] = header, ["text"] = text, ["seconds"] = error ? 15 : 10, ["until_closed"] = error,
            }));
            if (copied) { imported(); }
        });
        Ui.FileDialog.Open("Import a recording", "ProLeak recording", "ltd2demo", from =>
        {
            if (from == null)
            {
                main.Enqueue(() => _importing = false);
                return;
            }
            try
            {
                var result = ProLeak.Core.Recording.RecordingImport.Copy(from, folder, DateTime.Now);
                if (result.Problem is { } problem) { Done("The recording could not be imported", Sentence(problem), true, false); }
                else if (result.Already) { Done("Recording imported", $"Your recordings already hold it, as {result.Name}.{ChainNote(result.Chain)}", false, false); }
                else { Done("Recording imported", $"It is in Mods > Recordings, as {result.Name}.{ChainNote(result.Chain)}", false, true); }
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                Done("The recording could not be imported", e.Message, true, false);
            }
        }, problem => Done("The recording could not be imported", problem, true, false));
        return null;
    }

    // What a local game's chain shows, as a sentence after the import's own; nothing without a chain.
    private static string ChainNote(ProLeak.Core.Recording.ChainCheck chain) => chain.Status switch
    {
        ProLeak.Core.Recording.ChainStatus.Intact => $" Its chain holds over {chain.Wave} wave{(chain.Wave == 1 ? "" : "s")}.",
        ProLeak.Core.Recording.ChainStatus.Altered => $" It was changed after the game: from wave {chain.Wave} on it no longer matches its chain.",
        _ => "",
    };

    private static string Sentence(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1) + ".";

    public bool WatchRead(string path) => Local == null || Local.WatchRead(path, GameVersion());

    public string UnitIcon(string unitType)
    {
        if (string.IsNullOrEmpty(unitType)) { return ""; }
        try { return aag.Natives.Lib.Misc.CosmeticInfo.GetCosmeticInfo(unitType).HudIcon ?? ""; }
        catch (Exception e) when (e is ArgumentException || e is KeyNotFoundException || e is NullReferenceException) { return ""; }
    }

    public string WaveIcon(int wave)
    {
        try { return UnitIcon(aag.Natives.Lib.Misc.WaveInfo.GetWaveInfo(wave)?.UnitType ?? ""); }
        catch (Exception e) when (e is ArgumentException || e is IndexOutOfRangeException || e is KeyNotFoundException || e is NullReferenceException)
        {
            return "";
        }
    }

    public void OpenUrl(string url) => UnityEngine.Application.OpenURL(url);

    public long PovStart(int unit, ProLeak.Core.World.PovView view) => Pov?.Start(UnitId(unit), view) ?? 0;

    public void PovSet(long handle, ProLeak.Core.World.PovView view) => Pov?.Set(handle, view);

    public void PovEnd(long handle) => Pov?.End(handle);

    public string PovJson(long handle) => Pov?.Json(handle) ?? "null";

    public bool Action(string name, System.Collections.Generic.IDictionary<string, string> a) => name switch
    {
        "build" => Build(a),
        "train" => Train(a),
        "hire" => Hire(a),
        "upgrade" => Upgrade(a),
        "toggle_pause" => Pause(),
        _ => throw new ArgumentException("unknown action " + name),
    };

    // One method per action, so each depends on its own game calls.
    private static bool Build(System.Collections.Generic.IDictionary<string, string> a) =>
        UnitApi.TryBuildUnitAtPoint(short.Parse(a["builder"], Inv), a["type"],
            new aag.Natives.Lib.Primitives.Point(float.Parse(a["x"], Inv), float.Parse(a["z"], Inv)));

    private static bool Train(System.Collections.Generic.IDictionary<string, string> a) => HudApi.TryTrainUnit(short.Parse(a["unit"], Inv), a["type"]);

    private static bool Hire(System.Collections.Generic.IDictionary<string, string> a) => HudApi.TryHireUnit(short.Parse(a["unit"], Inv), a["type"]);

    private static bool Upgrade(System.Collections.Generic.IDictionary<string, string> a) => HudApi.TryLearnResearch(a["type"], int.Parse(a["level"], Inv));

    // The pause key's request (HudPause's OnTogglePauseGame): the server pauses or resumes.
    private static bool Pause()
    {
        Assets.Api.NetworkApi.SendMessage(new aag.Natives.Lib.Networking.Messages.TryPauseGameMessage());
        return true;
    }

    private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

    public void Sound(string kind, string name, float x, float z)
    {
        switch (kind)
        {
            case "ui":
                SfxApi.PlayUISound(name);
                break;
            case "announce":
                SfxApi.PlayUISound(name, announcer: true);
                break;
            case "global":
                SfxApi.PlayGlobalSound(name);
                break;
            case "at":
                SfxApi.PlaySoundAtPoint(name, new aag.Natives.Lib.Primitives.Point(x, z), -1);
                break;
            default:
                throw new ArgumentException("unknown sound kind " + kind);
        }
    }

    public void SoundUnit(string kind, string path, int unit)
    {
        var id = Convert.ToInt16(unit);
        switch (kind)
        {
            case "from":
                SfxApi.PlaySoundFromUnit(path, id);
                break;
            case "what":
                SfxApi.PlayUnitWhatSound(id);
                break;
            default:
                throw new ArgumentException("unknown sound kind " + kind);
        }
    }

    /// <summary>
    /// The game has bound its UI. Before then ProLeak reads none of the game's static state:
    /// reading a field runs its class's static constructor, which fails that early.
    /// </summary>
    public bool Started
    {
        get => _started;
        set
        {
            _started = value;
            if (Store != null) { Store.Started = value; }
            if (Scene != null) { Scene.Started = value; }
        }
    }

    private bool _started;

    /// <summary>Set by the plugin at startup.</summary>
    public GameAssets.AssetStore? Store { get; set; }

    /// <summary>Set by the plugin at startup.</summary>
    public GameAssets.SceneAssets? Scene { get; set; }

    private GameAssets.AssetStore TheStore => Store ?? throw new InvalidOperationException("not in game");

    private GameAssets.SceneAssets TheScene => Scene ?? throw new InvalidOperationException("not in game");

    public long SoundLoad(string path, string gamePath) => TheStore.LoadSound(path, gamePath);

    public long BundleLoad(string path) => TheStore.LoadBundle(path);

    public string AssetState(long handle) => TheStore.State(handle);

    public IReadOnlyList<string> BundleNames(long bundle) => TheStore.BundleNames(bundle);

    public void AssetFree(long handle) => Store?.Free(handle);

    public void ResourcePlace(string target, string? source) => TheStore.Place(target, source);

    public void MusicTracks(IReadOnlyList<long> sounds) => TheStore.Tracks(sounds);

    public void MusicPlay(long sound) => TheStore.Play(sound);

    public void MusicStop() => GameAssets.AssetStore.Stop();

    public IReadOnlyList<string> Loaded() => TheStore.Loaded();

    public void AssetPrecache(System.Collections.Generic.IReadOnlyList<string> paths, bool screen) => Store?.Precache(paths, screen);

    public string DoodadsJson(double x, double z, double radius) => Timed("doodad list", () => Scene?.DoodadsJson(x, z, radius) ?? "[]");

    public string DoodadJson(string path) => Scene?.DoodadJson(path) ?? "null";

    public void DoodadSet(string path, ProLeak.Core.GameAssets.DoodadLook? look) => TheScene.Set(path, look);

    public void DoodadAdd(string id, string like, ProLeak.Core.GameAssets.DoodadLook look) => TheScene.Add(id, like, look);

    public void DoodadRemove(string id) => Scene?.Remove(id);

    public void EffectSwap(string from, string? to) => TheScene.Swap(from, to);

    public long EffectPlay(string path, float x, float z, float y, float seconds, float scale, int unit) => TheScene.Play(path, x, z, y, seconds, scale, unit);

    /// <summary>The lanes whose skin a plugin's shader draws.</summary>
    public GameAssets.LaneShaders Lanes => _lanes ??= new(path => Store?.BundleAsset<UnityEngine.Material>(path), m => Warn?.Invoke(m));
    private GameAssets.LaneShaders? _lanes;
    public long LaneShaderStart(int lane, string material, string? display, bool feedback, bool surface, int width, int height, float lift) =>
        Lanes.Start(lane, material, display, feedback, surface, width, height, lift);
    public void LaneShaderSet(long shader, string name, float[] value) => Lanes.Set(shader, name, value);
    public void LaneShaderUnitValues(long shader, IReadOnlyDictionary<string, float> values) => Lanes.SetUnitValues(shader, values);
    public void LaneShaderStop(long shader) => Lanes.Stop(shader);

    public void EffectStop(long effect) => Scene?.Stop(effect);

    public void MapReplace(string? model) => TheScene.ReplaceMap(model);

    public void Lighting(ProLeak.Core.GameAssets.LightingLook? look) => TheScene.Lighting(look);

    // The game keeps its UI sounds by file name in HudSounds, loaded from the player's sound set.
    public IReadOnlyList<string> SoundNames()
    {
        if (!Started) { return Array.Empty<string>(); }
        var clips = GameSurface.Field("sounds.hud.stored-clips");
        return clips?.GetValue(null) is System.Collections.IDictionary table
            ? table.Keys.OfType<string>().ToList()
            : Array.Empty<string>();
    }

    public bool KeyWatch(string key)
    {
        if (!System.Enum.TryParse<UnityEngine.KeyCode>(key, out var code) || !System.Enum.IsDefined(typeof(UnityEngine.KeyCode), code))
        {
            return false;
        }
        Hooks.InputHooks.Watch(code);
        return true;
    }

    public string? TellHost(string owner, string message, string data) =>
        Local?.Friends?.TellHost(owner, message, data) ?? "only the running mode's own plugin can tell its server";

    public string FriendsJson()
    {
        if (Local?.Friends is not { } f) { return ProLeak.Core.Text.Json.Write(new Dictionary<string, object?> { ["available"] = false }); }
        return ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            ["available"] = true, ["role"] = f.Is.ToString().ToLowerInvariant(), ["rejoin"] = f.CanRejoin,
            ["members"] = f.Members().Select<(ulong Steam, string Name, string PlayFabId, string Version), object?>(m => new Dictionary<string, object?>
            {
                ["name"] = m.Name, ["ready"] = m.PlayFabId.Length == 16 && m.Version == f.Version, ["version"] = m.Version,
            }).ToList(),
        });
    }

    public string? Friends(string action)
    {
        if (Local?.Friends is not { } f) { return "Steam is not available"; }
        switch (action)
        {
            case "host": return f.Host();
            case "invite": return f.Invite();
            case "rejoin": return f.Rejoin();
            case "leave":
                f.Leave();
                return null;
            default: return "no such action " + action;
        }
    }

    public bool? KeyHeld(string key) =>
        System.Enum.TryParse<UnityEngine.KeyCode>(key, out var code) && System.Enum.IsDefined(typeof(UnityEngine.KeyCode), code)
            ? UnityEngine.Input.GetKey(code)
            : null;

    public void KeyUnwatch(string key)
    {
        if (System.Enum.TryParse<UnityEngine.KeyCode>(key, out var code)) { Hooks.InputHooks.Unwatch(code); }
    }

    public long AdvancedPatch(string owner, string target, PyObject? pre, PyObject? post) =>
        (_advanced ?? throw new System.InvalidOperationException("advanced API unavailable")).Patch(owner, target, pre, post);
}
