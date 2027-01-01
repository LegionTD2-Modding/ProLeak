using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Api;
using BepInEx;
using HarmonyLib;
using ProLeak.Core.Curated;
using ProLeak.Core.Hooks;
using ProLeak.Core.Logging;
using ProLeak.Core.Net;
using ProLeak.Core.Distribution;
using ProLeak.Core.Runtime;
using ProLeak.Core.Versioning;
using ProLeak.Game.Gating;
using ProLeak.Python;
using UnityEngine;
using aag.Natives.Lib.Networking.Messages;
using CoreLevel = ProLeak.Core.Logging.LogLevel;

namespace ProLeak.Game;

[BepInProcess(GameExe)]
[BepInPlugin(Guid, Name, Version)]
public sealed class ProLeakPlugin : BaseUnityPlugin
{
    /// <summary>The game's executable, in the game folder.</summary>
    public const string GameExe = "Legion TD 2.exe";
    public const string Guid = "ltd2.proleak";
    public const string Name = "ProLeak";
    public const string Version = "0.1.0";
    /// <summary>The GitHub repo ProLeak's releases and plugin registry come from.</summary>
    public const string Repo = "LegionTD2-Modding/ProLeak";
    /// <summary>The repository whose authority file names the plugin registry.</summary>
    public const string AuthorityRepo = "LegionTD2-Modding/.github";

    /// <summary>The version this build was released as; <see cref="Version"/> is only BepInEx's plugin version.</summary>
    internal static readonly SemVer CoreVersion = BuildVersion.Of(typeof(ProLeakPlugin).Assembly);

    // The note left in the game's own logs: this ProLeak and the plugins running now.
    private string LogMarkLine() => GameLogMark.Line(CoreVersion.ToString(),
        Runtime!.Plugins.Plugins.Where(p => Runtime.Plugins.IsRunning(p.Id) && p.Manifest != null).Select(p => (p.Id, p.Manifest!.Version.ToString())));

    private readonly Harmony _harmony = new(Guid);
    // The UI's own patches: they stay when ProLeak fails to start, so its card can still show.
    private readonly Harmony _uiHarmony = new(Guid + ".ui");
    private readonly LogHub _log = new();

    internal ProLeakRuntime? Runtime { get; private set; }
    internal ConnectionTracker? Tracker { get; private set; }
    internal Ui.UiHost? UiHost { get; private set; }
    internal MemoryRingSink Ring { get; } = new(2000);

    private void Awake()
    {
        // Warnings and errors until the config is read; then errors only, or every line in developer mode.
        _log.Least = LogHub.BeforeConfig;
        _log.AddSink(new BepInExLogSink());
        _log.AddSink(Ring);
        var paths = new GamePaths(Paths.GameRootPath);
        try
        {
            Directory.CreateDirectory(paths.Logs);
            _log.AddSink(new RotatingFileSink(paths.Logs));
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"no file logs: {e.Message}");
        }
        try
        {
            Boot(paths);
        }
        catch (Exception e)
        {
            FailToLoad(paths, e);
        }
    }

    private bool _failed;

    // ProLeak could not start: none of it runs, and nothing it queued for the game page shows.
    // Only its UI patches stay, to show the card that says why once the page is up. Its check for
    // a newer ProLeak runs too: that release may run on this game.
    private void FailToLoad(GamePaths paths, Exception e)
    {
        _log.Log(LogHub.CoreSource, CoreLevel.Error, "ProLeak failed to start. The game runs unmodified. " + e);
        try { Runtime?.Shutdown(); }
        catch (Exception shutdown) { _log.Log(LogHub.CoreSource, CoreLevel.Error, "shutdown: " + shutdown); }
        Harmony.UnpatchID(Advanced.AdvancedApi.HarmonyId);
        _harmony.UnpatchSelf();
        Runtime = null;
        _failed = true;
        if (UiHost is { } host)
        {
            host.Discard();
            var failure = new StartupFailure("core", "ProLeak", StartupSeverity.Core, Reason(e));
            host.Bound += () => host.Send(CardJson(failure));
        }
        StartRescue(paths);
        StartPump();
    }

    // The rescue check's downloads, which the frame pump drains once ProLeak failed to start.
    private ProLeak.Core.Runtime.MainThreadQueue? _rescueQueue;

    // After a failed start, a newer ProLeak release still installs and runs at the next launch.
    // It waits for FinishPendingUpdates, since both write the same files.
    private void StartRescue(GamePaths paths)
    {
        if (!_cleanupDone || _distributor != null) { return; }
        try
        {
            var config = ProLeak.Core.Config.CoreConfig.Load(new PluginPaths(paths.Root).CoreConfigPath);
            var options = DistributionOptions(paths, config);
            // A failed start logs warnings whatever the config says, and the check's lines are warnings.
            options.Log = m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m);
            if (_log.Least > CoreLevel.Warning) { _log.Least = CoreLevel.Warning; }
            var queue = new ProLeak.Core.Runtime.MainThreadQueue();
            var distributor = new Distributor(options, new Distribution.HttpFetch(queue, $"ProLeak/{CoreVersion}"),
                new NoPlugins(), new Distribution.ThreadPoolWorker(queue));
            distributor.Updated += notice => UiHost?.Send(notice.ToastJson());
            _rescueQueue = queue;
            _distributor = distributor;
            _log.Log(LogHub.CoreSource, CoreLevel.Warning, "looking for a newer ProLeak release");
            distributor.StartCoreOnly();
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, CoreLevel.Error, "looking for a newer ProLeak release: " + e);
        }
    }

    // The rescue check only updates ProLeak itself: no plugin is loaded to swap.
    private sealed class NoPlugins : IPluginHost
    {
        public void Replace(string id, Action swap, Action rollback, Action<string?> done) => done("ProLeak failed to start");

        public void Remove(string id, Action delete, Action<string?> done) => done("ProLeak failed to start");
    }

    // An exception's message as the reason a card gives: its first line, without its last stop.
    private static string Reason(Exception e)
    {
        var line = (e.Message ?? e.GetType().Name).Split('\n')[0].Trim().TrimEnd('.');
        return line.Length == 0 ? e.GetType().Name : line;
    }

    // The game's notification card, top right in the menus: it stays until the player closes it,
    // in the game's red when ProLeak itself failed.
    private static string CardJson(StartupFailure failure)
    {
        var card = failure.Card();
        return ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            ["op"] = "toast", ["header"] = card.Header, ["seconds"] = 15, ["until_closed"] = true,
            ["tone"] = failure.Severity == StartupSeverity.Core ? "error" : null,
            ["text"] = card.Text.Length == 0 ? "" : card.Text.Substring(0, 1).ToUpperInvariant() + card.Text.Substring(1),
        });
    }

    private void Boot(GamePaths paths)
    {
        CheckGameVersion(paths);
        Features = new ProLeak.Core.Drift.FeatureStates(Drift!,
            id => ProLeak.Core.Drift.EventSources.For(id, CuratedEvents.Mappings.Select(m => (m.Event, m.MessageName))));
        // The UI host is up before anything that may fail, so a failure can say why on screen.
        try
        {
            if (!Features.Allowed("ui"))
            {
                throw new InvalidOperationException($"the game's UI changed ({Features.Reason("ui")}); to run it anyway, write {{\"features\": [\"ui\"]}} in ProLeak/config/run-anyway.json");
            }
            UiHost = new Ui.UiHost(paths.GameRoot, _uiHarmony, _log);
            Ui.GroundArt.Root = UiHost.Aeon;
            Ui.SolidPixels.Cache = new ProLeak.Core.Ui.SolidCache(Path.Combine(paths.Root, "cache", "solid"), Ui.SolidPixels.Png);
            UiHost.EndScreenAsked += ReopenEndScreen;
            UiHost.RestartAsked += () => RestartGame(paths);
            UiHost.PlaybackButton += (button, value) => _local?.PressPlaybackButton(button, value);
            UiHost.Install();
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, CoreLevel.Error, "UI disabled: " + e);
            UiHost = null;
        }
        FinishPendingUpdates(paths);
        if (!File.Exists(paths.PythonDll))
        {
            throw new FileNotFoundException($"{paths.PythonDll} is missing; reinstall ProLeak");
        }
        Tracker = new ConnectionTracker();
        // Leaving a local game or a recording: the client forgets its id, so none reaches the official servers.
        Tracker.Disconnected += () => ConfigApi.GameId = LocalServer.LocalHost.GameIds.Forget(ConfigApi.GameId);
        Tracker.Disconnected += Requests.ClientRequestFacts.GameLeft;
        var messages = RuntimeMessages.Build(w => _log.Log(LogHub.CoreSource, CoreLevel.Warning, w));
        var unresolved = HookTable.Unresolved(HookTable.All,
            (type, method) => HookTable.Exists(GameSurface.ByName(type), method));
        // The page hears ProLeak from its first message on, which ProLeak sends while it starts.
        var services = new GameServices(UiHost == null ? null : UiHost.Send) { Features = Features, MapTables = map => MapTables(paths, map) };
        Runtime = ProLeakRuntime.Create(new RuntimeOptions
        {
            Root = paths.Root,
            Python = new PythonOptions
            {
                PythonDll = paths.PythonDll,
                PythonHome = paths.PythonDir,
                ExtraPaths = new[] { paths.Lib },
                RouteStdio = true,
            },
            Connection = Tracker.Machine,
            Game = services,
            Log = _log,
            Ring = Ring,
            Status = () => ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
            {
                ["version"] = CoreVersion.ToString(), ["build_time"] = BuildVersion.TimeOf(typeof(ProLeakPlugin).Assembly), ["game_built"] = _gameBuilt, ["game_running"] = _gameRunning,
                ["dev"] = Runtime?.Config.Dev == true, ["render_savings"] = Runtime?.Config.RenderSavings != false,
                ["count_cave_sends"] = Runtime?.Config.CountCaveSends != false,
                ["debug_controls"] = Runtime?.Config.DebugControls != false,
                ["sandbox_refunds"] = Runtime?.Config.SandboxRefunds != false,
                ["detailed_tooltips"] = Runtime?.Config.DetailedTooltips == true,
                ["wave_bar"] = ProLeak.Core.Ui.WaveBarSettings.Keys.ToDictionary<string, string, object?>(k => k,
                    k => Runtime == null || ProLeak.Core.Ui.WaveBarSettings.On(Runtime.Config, k)),
                ["game_menu_opacity"] = Runtime?.Config.GameMenuOpacity ?? ProLeak.Core.Config.CoreConfig.DefaultGameMenuOpacity,
                ["plugin_handler_ms"] = Runtime?.Config.PluginHandlerMs ?? ProLeak.Core.Config.Budget.Default.HandlerMs,
                ["modifier_keys"] = Runtime?.Config.ModifierKeys.ToDictionary<KeyValuePair<string, string>, string, object?>(kv => kv.Key, kv => kv.Value)
                    ?? new Dictionary<string, object?>(),
                ["replay_catch_up"] = ProLeak.Core.Recording.CatchUps.Name(Runtime?.Config.ReplayCatchUp ?? ProLeak.Core.Recording.CatchUp.Fastest),
                ["replay"] = ProLeak.Core.Recording.ReplayViews.Keys.ToDictionary<string, string, object?>(k => k,
                    k => ProLeak.Core.Recording.ReplayViews.Get(Runtime?.Config ?? new ProLeak.Core.Config.CoreConfig(), k)),
            }),
            CoreVersion = CoreVersion,
            RegisterEvents = registry =>
            {
                registry.Drift = ev => Features.Allowed(ev) ? null : Features.Reason(ev);
                foreach (var spec in MessageSchema.Events(messages, CosmeticTable.Default)) { registry.Register(spec); }
                foreach (var spec in CuratedEvents.Specs) { registry.Register(spec); }
                foreach (var h in unresolved)
                {
                    var reason = $"{h} not found in this game version";
                    HookTable.MarkUnavailable(registry, h, reason);
                    _log.Log(LogHub.CoreSource, CoreLevel.Warning, reason);
                }
            },
        });
        RunAnyway(paths);
        PatchGuard.States = Features;
        if (Runtime.Config.DriftDumpEnabled) { WriteDriftDump(paths); }
        var guarded = Runtime;
        PatchGuard.Told = (text, e) =>
        {
            _log.Log(LogHub.CoreSource, CoreLevel.Error, text + Environment.NewLine + e);
            guarded.MainQueue.Enqueue(() => guarded.Ui.Send(LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
            {
                ["op"] = "toast", ["header"] = "Game version", ["seconds"] = 8, ["text"] = text + ".",
            })));
        };
        Hooks.ModifierKeyHooks.Set(Runtime.Config.ModifierKeys);
        Runtime.ModifierKeysChanged = Hooks.ModifierKeyHooks.Set;
        try { Hooks.ModifierKeyHooks.Patch(_harmony); }
        catch (Exception e) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"keys acting as shift, ctrl or alt are off: {e.Message}"); }
        var advanced = new Advanced.AdvancedApi(Runtime);
        services.Attach(Runtime, advanced);
        _plates = new Ui.Nameplates { Trace = m => _log.Log(LogHub.CoreSource, CoreLevel.Info, m) };
        services.Plates = _plates;
        Action<string> warn = m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m);
        services.Store = new GameAssets.AssetStore(_harmony, new GameAssets.LatePatches(id => GameSurface.Method(id), warn), warn);
        services.Scene = new GameAssets.SceneAssets(services.Store, warn) { Trace = m => _log.Log(LogHub.CoreSource, CoreLevel.Info, m) };
        services.Scene.Picked += (path, what, button) =>
        {
            var name = "model." + what;
            if (!Runtime.Bus.HasHandlers(name, ProLeak.Core.Events.Phase.Post)) { return; }
            var fields = new Dictionary<string, object?> { ["model"] = path };
            if (what == "clicked") { fields["button"] = button; }
            Runtime.Bus.Post(name, new ProLeak.Core.Events.DictionaryPayload(fields), Runtime.Frame);
        };
        services.Store.Precached += (path, failure) =>
        {
            if (failure == null || Runtime == null) { return; }
            foreach (var owner in Runtime.Bridge.RegisteredBy(path)) { PluginFailed(owner, failure); }
        };
        services.Pov = new Ui.PovCamera(m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m),
            m => _log.Log(LogHub.CoreSource, CoreLevel.Info, m));
        Ui.GroundLines.Problem += problem => _log.Log(LogHub.CoreSource, CoreLevel.Warning, "ground lines cannot go around the walls: " + problem);
        Hooks.InputHooks.ViewHolds = () => services.Pov?.Holding == true;
        Hooks.InputHooks.EndView = () => services.Pov?.Leave();
        Hooks.UnitHooks.Died = unit => services.Pov?.UnitDied(unit);
        Hooks.UnitHooks.Leaving = services.UnitLeaving;
        _local = new LocalServer.LocalHost(_log, Runtime.MainQueue, CoreVersion.ToString(), _harmony);
        // A local game's recording keeps each wave's state under its chain.
        _local.WaveSettled += (wave, state) => _recording?.WaveState(wave, aag.Natives.Snapshot.CurrentTime, state);
        StartPrecompile(Runtime.MainQueue);
        var runtime = Runtime;
        _local.Failed += problem => runtime.Ui.Send(LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            // The game's popup: a notification shows on the main menu only, and the player is on the screen they started from.
            ["op"] = "popup", ["id"] = LogHub.CoreSource + "/local-game", ["title"] = "The game did not start", ["buttons"] = new List<object?> { "OK" },
            ["text"] = problem.Substring(0, 1).ToUpperInvariant() + problem.Substring(1) + ".",
        }));
        _local.Loading += loading => runtime.Ui.Send(LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            ["op"] = "logo.loading", ["id"] = LogHub.CoreSource + "/logo", ["show"] = loading,
        }));
        _local.BarChanged += json => runtime.Ui.Send(LogHub.CoreSource, json);
        // A watched game's HUD: whether the overview shows, where the boards go, the players' sends,
        // the waves, and the lanes under the mouse.
        Ui.WatchHud.ToUi += json =>
        {
            if (runtime.Ui.Send(LogHub.CoreSource, json) is { } refused) { _log.Log(LogHub.CoreSource, CoreLevel.Error, "HUD message refused: " + refused); }
        };
        Ui.BarPicker.ToUi += json =>
        {
            if (runtime.Ui.Send(LogHub.CoreSource, json) is { } refused) { _log.Log(LogHub.CoreSource, CoreLevel.Error, "HUD message refused: " + refused); }
        };
        Ui.WatchHud.Problem += problem => _log.Log(LogHub.CoreSource, CoreLevel.Error, "watching: " + problem);
        LocalServer.BuildGrids.Problem += problem => _log.Log(LogHub.CoreSource, CoreLevel.Error, "build grids: " + problem);
        Ui.WatchHud.DevMode = () => runtime.Config.Dev;
        Ui.WatchHud.FighterSpells = services.Data.FighterSpells;
        Ui.SpectatorOverview.Tuned += line => _log.Log(LogHub.CoreSource, CoreLevel.Info, "cameras: " + line);
        // The camera tool's settings, both views', across starts.
        ProLeak.Core.Ui.PaneTuning.Shared.Load(Path.Combine(paths.Root, "config", "cameras.json"));
        if (runtime.Config.Dev)
        {
            Ui.ScreenPanes.Shared.Traced += line => _log.Log(LogHub.CoreSource, CoreLevel.Info, "panes: " + line);
            Ui.PaneFloats.Traced += line => _log.Log(LogHub.CoreSource, CoreLevel.Info, "panes: " + line);
        }
        Ui.WatchHud.Patch(services.Store.Late);
        Ui.WatchHides.Patch(services.Store.Late);
        Recording.ClientBoard.Patch(services.Store.Late);
        Recording.JumpQuiet.Patch(services.Store.Late);
        Ui.PanePicking.Patch(services.Store.Late);
        Ui.PovCamera.Patch(services.Store.Late);
        Ui.RightClickPings.Patch(services.Store.Late);
        Ui.SpectatorOverview.Patch(services.Store.Late);
        Ui.SpectatorPings.Patch(services.Store.Late);
        Ui.SellPrices.Patch(services.Store.Late);
        Ui.SpectatorFloats.Patch(services.Store.Late);
        Ui.SpectatorEndSounds.Patch(services.Store.Late);
        Ui.SpectatorAlarms.Patch(services.Store.Late);
        Ui.PaneSavings.Start(() => runtime.Config.RenderSavings);
        Ui.UiHost.CountCaveSends = () => runtime.Config.CountCaveSends;
        Ui.WatchHud.DebugControls = () => runtime.Config.DebugControls;
        Ui.SandboxRefunds.Setting = () => runtime.Config.SandboxRefunds;
        Ui.WaveBar.Setting = key => ProLeak.Core.Ui.WaveBarSettings.On(runtime.Config, key);
        _local.ReplayCatchUp = () => runtime.Config.ReplayCatchUp;
        _local.ReplayStart = () => runtime.Config;
        Ui.WatchHud.AutotabSetting = () => runtime.Config.ReplayAutotab;
        Ui.WatchHud.IconsSetting = () => runtime.Config.ReplayAutotabIcons;
        Ui.WatchHud.PhaseViews = () => (runtime.Config.ReplayStartView, runtime.Config.ReplayBuildView, runtime.Config.ReplayFightView);
        Ui.SpectatorOverview.TwoCameras2v2 = () => runtime.Config.ReplayOverview2v2 == ProLeak.Core.Recording.Overview2v2.TwoCameras;
        Ui.WatchHud.ReplayAt = _local.ReplayAt;
        Ui.LeakMarks.Marks = () => runtime.Config.ReplayLaneMarks;
        Recording.ClientBoard.KeepUnchanged = () => runtime.Config.ReplayKeepUnits;
        Ui.SpectatorChat.Patch(services.Store.Late);
        Ui.SpectatorPointers.Patch(services.Store.Late);
        services.Store.ScreenChanged += (shown, done, total) =>
        {
            _screen = (shown, done, total);
            SendLoading();
        };
        services.Local = _local;
        services.GameVersion = () => _gameRunning;
        if (UiHost != null)
        {
            services.ImageShare = UiHost.ShareModeImage;
            services.GroundImageShare = UiHost.ShareGroundImage;
            services.IconShare = UiHost.SharePluginIcon;
            UiHost.FromJs += json => Runtime?.Ui.FromGame(json);
            UiHost.PageEvent += (name, fields) =>
            {
                var rt = Runtime;
                if (rt != null && rt.Bus.HasHandlers(name, ProLeak.Core.Events.Phase.Post)) { rt.Bus.Post(name, new ProLeak.Core.Events.DictionaryPayload(fields), rt.Frame); }
            };
        }
        services.Data.Warn = m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m);
        services.Slow = m => _log.Log(LogHub.CoreSource, CoreLevel.Info, "slow: " + m);
        services.Warn = m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m);
        _services = services;
        GameLookups.LocalPlayer = () => Assets.Api.ClientApi.GetLocalPlayer();
        GameLookups.NextLevel = research =>
            aag.Natives.Snapshot.PlayerProperties[Assets.Api.ClientApi.GetLocalPlayer()].GetResearchLevel(research) + 1;
        GameLookups.ByDescription = services.Data.ByDescription;
        GameLookups.SpellOfAbility = services.Data.SpellOfAbility;
        GameLookups.ChosenSpell = () =>
            aag.Natives.Snapshot.PlayerProperties[Assets.Api.ClientApi.GetLocalPlayer()].PowerupSelected.Get() ?? "";
        GameLookups.HudItem = Requests.ClientRequestFacts.HudItem;
        GameLookups.Playstyle = Requests.ClientRequestFacts.Playstyle;
        GameLookups.PlaystyleNumber = Requests.ClientRequestFacts.PlaystyleNumber;
        ProLeak.Core.Requests.RequestFacts.Current =
            new Requests.ClientRequestFacts(() => Features.Allowed("request-edits") ? null : Features.Reason("request-edits"));
        var connection = Tracker;
        var reader = new World.SnapshotReader(() => connection.Machine.Current is { InGameServer: true, Welcomed: true },
            services.Data.UpgradeRelated, services.Data.SpellMarks, () => services.Started);
        _reader = reader;
        _world = new ProLeak.Core.World.WorldPump(() => reader.Read(Time.frameCount), Runtime.Bus, () => Time.frameCount,
            services.Data.UpgradesInto, () => reader.ReadHeader(Time.frameCount), reader.ReadUnit);
        services.WorldSource = _world;
        _messages = messages;
        services.Messages = messages;
        _unresolved = unresolved;
        Features.Changed += OnFeatureChanged;
        Net.NetTaps.Install(_harmony, Runtime, messages, Tracker, Skipped(unresolved));
        StartCapture(paths);
        StartRecording(paths);
        var tracker = Tracker;
        var world = _world;
        Hooks.UnitHooks.Attach(Runtime, _plates, () => tracker.Machine.Current, world.Invalidate, reader.End);
        Hooks.InputHooks.Attach(Runtime);
        InstallHooks(HookTable.UnitHooksAtStartup, Skipped(unresolved));
        var late = HookTable.All.Where(t => t.AfterGameStart).ToList();
        if (UiHost != null)
        {
            var done = false;
            UiHost.Bound += () =>
            {
                if (done || Runtime == null) { return; }
                done = true;
                _uiBound = true;
                Ui.CodexLight.Attach(m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m));
                if (_services != null) { _services.Started = true; }
                StartLobby();
                var n = InstallHooks(late, Skipped(unresolved));
                _log.Log(LogHub.CoreSource, CoreLevel.Info, $"game started: {n} of {late.Count} late hooks installed");
                StartupLogin.Install(_harmony, _phase, m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m));
                OldLogsSnooze.Install(_harmony, System.IO.Path.Combine(paths.Root, "data", "old-logs-asked.txt"),
                    m => _log.Log(LogHub.CoreSource, CoreLevel.Info, m), m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m));
                if (GameLogMarks.Install(_harmony, LogMarkLine(), m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m)))
                {
                    Runtime.Plugins.StateChanged += _ => GameLogMarks.Update(LogMarkLine());
                }
                TickLoading();
                try { Hooks.PurchaseHooks.Attach(Runtime); }
                catch (Exception e)
                {
                    Runtime.Registry.MarkUnavailable("purchase.failed", "the game's purchase checks could not be watched: " + e.Message);
                    _log.Log(LogHub.CoreSource, CoreLevel.Warning, "purchase.failed: " + e);
                }
            };
        }
        else
        {
            foreach (var t in late) { HookTable.MarkUnavailable(Runtime.Registry, t, $"{t} waits for the game UI, which is disabled"); }
        }
        Runtime.LoadPlugins();
        Runtime.Stream.StartFromConfig();
        StartDistribution(paths);
        var loaded = Runtime.Plugins.Plugins.Count(p => p.State == PluginState.Loaded);
        StartPump();
        _log.Log(LogHub.CoreSource, CoreLevel.Info,
            $"ProLeak ready ({CoreVersion}): {loaded} plugin(s) loaded, {Runtime.Registry.All.Count} events");
    }

    // Before anything else loads: finish or undo a ProLeak update and a plugin swap the last run
    // left. A rolled-back ProLeak update leaves this process holding the new assemblies, so it stops.
    private void FinishPendingUpdates(GamePaths paths)
    {
        var cleanup = StartupCleanup.Run(paths.GameRoot);
        foreach (var w in cleanup.Warnings) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, w); }
        if (!cleanup.MayStart) { throw new InvalidOperationException(cleanup.Note); }
        _cleanupDone = true;
    }

    private bool _cleanupDone;

    // While the game loads, ProLeak's own code that touches no game state (the local server and
    // the core) is compiled on a low-priority thread: the game's runtime would otherwise compile it
    // as it first runs, all at once in a local game's first wave.
    private void StartPrecompile(ProLeak.Core.Runtime.MainThreadQueue main)
    {
        _compiling = true;
        var thread = new System.Threading.Thread(() =>
        {
            // An exception left on this thread would end the game.
            try
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var (compiled, failed) = (0, 0);
                foreach (var assembly in new[] { typeof(ProLeak.Server.LocalMatch).Assembly, typeof(ProLeak.Core.Runtime.Precompile).Assembly })
                {
                    var (c, f) = ProLeak.Core.Runtime.Precompile.Assembly(assembly);
                    compiled += c;
                    failed += f;
                }
                var line = $"compiled {compiled} methods ahead in {clock.ElapsedMilliseconds} ms" + (failed > 0 ? $" ({failed} could not be)" : "");
                main.Enqueue(() =>
                {
                    _compiling = false;
                    _log.Log(LogHub.CoreSource, CoreLevel.Info, line);
                });
            }
            catch (Exception e)
            {
                var problem = $"{e.GetType().Name}: {e.Message}";
                main.Enqueue(() =>
                {
                    _compiling = false;
                    _precompileProblem = "compiling ahead stopped: " + problem;
                    _log.Log(LogHub.CoreSource, CoreLevel.Warning, _precompileProblem);
                });
            }
        })
        { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "ProLeak precompile" };
        thread.Start();
    }

    private void StartDistribution(GamePaths paths)
    {
        var runtime = Runtime!;
        var distributor = new Distributor(DistributionOptions(paths, runtime.Config),
            new Distribution.HttpFetch(runtime.MainQueue, $"ProLeak/{CoreVersion}"), runtime.Plugins,
            new Distribution.ThreadPoolWorker(runtime.MainQueue));
        runtime.AttachDistribution(distributor);
        _distributor = distributor;
        // One card per applied update, queued until the menu's UI is ready.
        distributor.Updated += notice => runtime.Ui.Send(LogHub.CoreSource, notice.ToastJson());
        // Who gave to ProLeak: their name cards on a loading screen wear their animation.
        distributor.DonorsRead += donors => runtime.Ui.Send(LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            ["op"] = "stickers.donors", ["id"] = "core/stickers",
            ["donors"] = donors.Select<Donor, object?>(d => new Dictionary<string, object?> { ["name"] = d.Name, ["animation"] = d.Animation }).ToList(),
        }));
        distributor.Start();
    }

    private DistributorOptions DistributionOptions(GamePaths paths, ProLeak.Core.Config.CoreConfig config) => new()
    {
        GameRoot = paths.GameRoot,
        CoreVersion = CoreVersion,
        CoreRepo = Repo,
        AuthorityUrl = config.AuthorityOverride ?? Authority.RawUrl(AuthorityRepo, Authority.Path),
        AllowFile = config.Dev,
        Dev = () => config.Dev,
        ReleasesOverride = config.ReleasesOverride,
        TrustedKeys = ReleaseKeys.Trusted(config.ReleaseKeyOverride, w => _log.Log(LogHub.CoreSource, CoreLevel.Warning, w)),
        Log = m => _log.Log(LogHub.CoreSource, CoreLevel.Info, m),
    };

    /// <summary>What may run on the running game; everything when it is the game ProLeak was built for.</summary>
    internal static ProLeak.Core.Drift.FeatureStates Features { get; private set; } =
        new(new ProLeak.Core.Drift.DriftReport("", "", false, Array.Empty<ProLeak.Core.Drift.DriftItem>()), id => new[] { id });

    private IReadOnlyList<MessageInfo> _messages = Array.Empty<MessageInfo>();
    private IReadOnlyCollection<HookTarget> _unresolved = Array.Empty<HookTarget>();
    private readonly HashSet<string> _installed = new(StringComparer.Ordinal);

    // Each message type's format on this game, worked out once per type and kept in recordings.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, ProLeak.Core.Drift.MessageFormat> Formats = new();
    private static string? _wire;

    private static ProLeak.Core.Drift.MessageFormat FormatOf(aag.Natives.Lib.Networking.Common.GenericMessage m) => Formats.GetOrAdd(m.GetType(), t =>
        ProLeak.Core.Drift.MessageFormat.Of(t, m.Tag, m.Subject, _wire ??= ProLeak.Core.Drift.MessageFormat.Wire(t.Assembly)));

    // A feature off on this game version says why once per session.
    private readonly HashSet<string> _toldOff = new(StringComparer.Ordinal);

    private bool Allowed(string feature)
    {
        if (Features.Allowed(feature)) { return true; }
        if (_toldOff.Add(feature)) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"{feature} is off on this game version: {Features.Reason(feature)}"); }
        return false;
    }

    // Hooks not to patch: missing in this game version, or changed and not run anyway.
    private IReadOnlyCollection<HookTarget> Skipped(IReadOnlyCollection<HookTarget> unresolved) =>
        unresolved.Concat(HookTable.All.Where(t => !Features.Allowed("hook." + t.Id))).Distinct().ToList();

    // The restart button on the card of an installed ProLeak update. ProLeak's Python waits for
    // this process to end, then starts the game again with its arguments; the game quits its own way.
    private void RestartGame(GamePaths paths)
    {
        if (_distributor?.RestartPending != true)
        {
            _log.Log(LogHub.CoreSource, CoreLevel.Warning, "restart refused: no ProLeak update waits for it");
            return;
        }
        try
        {
            var helper = Path.Combine(new[] { paths.Lib }.Concat(GameRestart.Helper).ToArray());
            var args = Environment.GetCommandLineArgs().Skip(1);
            var pid = System.Diagnostics.Process.GetCurrentProcess().Id;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.Combine(paths.PythonDir, "pythonw.exe"),
                GameRestart.Arguments(helper, pid, Path.Combine(paths.GameRoot, GameExe), args))
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = paths.GameRoot,
            });
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, CoreLevel.Error, "restart: " + e);
            UiHost?.Send(ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
            {
                ["op"] = "toast", ["header"] = "The game could not restart", ["text"] = Reason(e) + ". Quit and start it again.",
                ["seconds"] = 15, ["until_closed"] = true, ["tone"] = "error",
            }));
            return;
        }
        _log.Log(LogHub.CoreSource, CoreLevel.Info, "restarting the game for the ProLeak update");
        ClientApi.QuitApplication();
    }

    // The game opens the last end screen only with a saved game id; after a ProLeak game it is
    // blank, so ProLeak opens the end screen the client still holds.
    private void ReopenEndScreen()
    {
        try
        {
            if (LocalServer.LocalHost.GameIds.ReopensEndScreen(ConfigApi.GameId, Assets.Features.Lobby.PostGameStats.HasPostGameStats, HudApi.CurrentView == "game"))
            {
                HudApi.LoadView("postgame");
            }
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, CoreLevel.Warning, "last end screen: " + e.Message);
        }
    }

    private ProLeak.Core.Drift.RunAnywayList? _runAnyway;

    // The features the player runs anyway (run-anyway.json): still changed, they run anyway and the
    // player is reminded; no longer changed, or gone, they leave the list. After a start that did
    // not close cleanly they stay off. A feature run anyway or failed from now on updates the list.
    private void RunAnyway(GamePaths paths)
    {
        var list = ProLeak.Core.Drift.RunAnywayList.Load(Path.Combine(paths.Root, "config", "run-anyway.json"));
        _runAnyway = list;
        var start = list.Start(Features!.State);
        var notes = new List<string>();
        foreach (var f in start.Force)
        {
            var refused = Features.Force(f);
            _log.Log(LogHub.CoreSource, CoreLevel.Warning, refused ?? $"running {f} anyway: {Features.Reason(f)}");
        }
        if (start.Force.Count > 0) { notes.Add($"Running anyway: {string.Join(", ", start.Force)}. The game changed what they use; Mods > About > Game version says what"); }
        foreach (var f in start.NoLongerNeeded) { _log.Log(LogHub.CoreSource, CoreLevel.Info, $"{f} runs on this game version as it is: no longer run anyway"); }
        foreach (var f in start.CannotRun) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"{f} can no longer run on this game version: no longer run anyway"); }
        if (start.CannotRun.Count > 0) { notes.Add($"{string.Join(", ", start.CannotRun)} can no longer run on this game version, so ProLeak stopped running them anyway"); }
        if (start.Suspended.Count > 0)
        {
            _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"the game did not close cleanly while {string.Join(", ", start.Suspended)} ran anyway: they stay off");
            notes.Add($"The game did not close cleanly while {string.Join(", ", start.Suspended)} ran anyway, so they are off. Mods > About > Game version runs them anyway again");
        }
        if (notes.Count > 0)
        {
            Runtime!.Ui.Send(LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
            {
                ["op"] = "toast", ["header"] = "Game version", ["seconds"] = 12, ["text"] = string.Join(". ", notes) + ".",
            }));
        }
        Features.Changed += id =>
        {
            var state = Features.State(id);
            if (state == ProLeak.Core.Drift.FeatureState.Forced) { list.Add(id); }
            else if (state == ProLeak.Core.Drift.FeatureState.Failed) { list.Remove(id); }
        };
    }

    // A hook run anyway after startup is patched now; the late ones wait for the game UI as usual.
    private void OnFeatureChanged(string id)
    {
        try
        {
            if (Runtime == null || Tracker == null || !id.StartsWith("hook.", StringComparison.Ordinal) || !Features.Allowed(id)) { return; }
            var target = HookTable.All.FirstOrDefault(t => "hook." + t.Id == id);
            if (target == null || _installed.Contains(target.Id) || _unresolved.Contains(target)) { return; }
            if (target.Id.StartsWith("net.", StringComparison.Ordinal))
            {
                Net.NetTaps.Install(_harmony, Runtime, _messages, Tracker, HookTable.All.Where(t => t != target).ToList());
                _installed.Add(target.Id);
                return;
            }
            if (target.AfterGameStart && !_uiBound) { return; }
            InstallHooks(new[] { target }, Array.Empty<HookTarget>());
        }
        catch (Exception e) { _log.Log(LogHub.CoreSource, CoreLevel.Error, $"running {id} anyway: {e}"); }
    }

    private int InstallHooks(IEnumerable<HookTarget> targets, IReadOnlyCollection<HookTarget> unresolved)
    {
        if (Runtime == null) { return 0; }
        // A hook is patched once: a late install or a later run-anyway skips what is in.
        var done = HookInstaller.InstallEach(targets.Where(t => !_installed.Contains(t.Id)).ToList(), unresolved, t =>
        {
            if (t.Id.StartsWith("input.", StringComparison.Ordinal)) { Hooks.InputHooks.Patch(_harmony, t); }
            else { Hooks.UnitHooks.Patch(_harmony, t); }
        }, Runtime.Registry, w => _log.Log(LogHub.CoreSource, CoreLevel.Warning, w));
        foreach (var t in done) { _installed.Add(t.Id); }
        return done.Count;
    }

    private CaptureSession? _capture;

    // In developer mode, unless capture: false (the Mods menu's Record debug games), each game is
    // written to ProLeak/captures as one file (capture format 2): what the server sends and what
    // the client sends, from the welcome to the disconnect. The setting is read as each game starts.
    private void StartCapture(GamePaths paths)
    {
        if (Runtime == null || Tracker == null) { return; }
        var folder = Path.Combine(paths.Root, "captures");
        var session = new CaptureSession();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var runtime = Runtime;
        _capture = session;
        Runtime.Debug.CurrentFile = () => session.FilePath;
        Tracker.Disconnected += session.End;
        Net.NetTaps.Capture = (m, from) =>
        {
            try
            {
                if (from == CaptureSide.Server)
                {
                    switch (m)
                    {
                        case GameServerWelcomeMessage w:
                            if (!runtime.Config.CaptureEnabled || !Allowed("capture")) { return; }
                            clock.Restart();
                            var file = Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + "-" + w.hexGameId + ".jsonl");
                            var ids = w.slotIds ?? Array.Empty<string>();
                            session.Welcome(file, new CaptureHeader
                            {
                                GameVersion = _gameRunning, Queue = w.matchInfo?.QueueType.ToString() ?? "", SlotIds = ids,
                                Slot = Array.IndexOf(ids, ConfigApi.PlayFabId), ProLeakVersion = CoreVersion.ToString(),
                                Local = LocalServer.LocalHost.ServesTheClient(),
                                BuilderTypes = aag.Natives.Constants.Builder_Types.ToList(),
                            });
                            _log.Log(LogHub.CoreSource, CoreLevel.Info, "capturing this game to " + file);
                            break;
                        case MapMessage map:
                            session.Map(map.mapName ?? "");
                            break;
                        case SetWaveNumberMessage wave:
                            session.Wave(wave.waveNumber);
                            break;
                        case PostGameStatsMessage stats:
                            session.Result(stats.gameResult.ToString());
                            break;
                    }
                }
                if (session.FilePath == null) { return; }                // outside a game
                session.Add(m.GetType().Name, CaptureFormat.Message(clock.ElapsedMilliseconds, runtime.Frame, aag.Natives.Snapshot.CurrentTime,
                    from, Convert.ToInt32(m.Tag), Convert.ToInt32(m.Subject), m));
            }
            catch (Exception e)
            {
                _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"capture {m.GetType().Name}: {e.Message}");
            }
        };
        if (runtime.Config.CaptureEnabled) { _log.Log(LogHub.CoreSource, CoreLevel.Info, "capturing games to " + folder); }
    }

    private ProLeak.Core.Recording.RecordingSession? _recording;

    // Record games: each game whose welcome comes while the setting is on is written to
    // ProLeak/recordings as one .ltd2demo file, the messages as the game encodes them.
    private void StartRecording(GamePaths paths)
    {
        var unsafeRecorder = ProLeak.Core.Drift.RecorderSecurity.Check(ProLeak.Core.Drift.RecorderSecurity.TicketIn(DriftCheck.Loaded("Natives")));
        if (unsafeRecorder != null)
        {
            // Refused for the session, and the recorder is never installed.
            Features.Refuse("recorder", unsafeRecorder);
            _log.Log(LogHub.CoreSource, CoreLevel.Warning, "recording games is off: " + unsafeRecorder);
            return;
        }
        if (Runtime == null || Tracker == null) { return; }
        var runtime = Runtime;
        var control = runtime.Record;
        Recording.HistoryWatch.Install(_harmony, () => control?.Folder, json => runtime.MainQueue.Enqueue(() => runtime.Ui.Send(LogHub.CoreSource, json)));
        var dev = runtime.Config.Dev;
        var session = new ProLeak.Core.Recording.RecordingSession(dev, warn: m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var failed = new HashSet<string>(StringComparer.Ordinal);
        _recording = session;
        session.Broken = () => Net.NetTaps.Unknown.Broken;
        session.Tables = map => MapTables(paths, map);
        // The player hears once the game is saved whole, or why it is not (shown on the main thread).
        session.Saved += saved => runtime.MainQueue.Enqueue(() => runtime.Ui.Send(LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            ["op"] = "toast", ["header"] = "Record games", ["seconds"] = 6,
            ["text"] = saved.Error == null
                ? $"Game saved: {saved.Waves} wave{(saved.Waves == 1 ? "" : "s")}, {Path.GetFileName(saved.Path)}."
                : $"The game could not be saved whole: {saved.Error}.",
        })));
        control.CurrentFile = () => session.FilePath;
        control.LastError = () => session.LastError;
        // A lost connection leaves the file open: joining the same game again continues it, and
        // the return to the login server, a quit or another game ends it.
        Net.NetTaps.Record = (m, from, received) =>
        {
            var name = m.GetType().Name;
            try
            {
                if (from == CaptureSide.Server)
                {
                    switch (m)
                    {
                        case GameServerWelcomeMessage w:
                            // The setting is read once per game: a welcome repeated for the same
                            // game (a reconnect) keeps that game's decision and continues its file.
                            var id = w.hexGameId ?? "";
                            // A recording played back is never recorded again.
                            // A local game records only for a mode that asks to (ProLeak's copy of
                            // the game does).
                            // A lobby member's game records as its leader's does.
                            var friends = _lobby?.Relay.InLeadersGame == true;
                            var notRecorded = (LocalServer.LocalHost.ServesTheClient() && Runtime?.Bridge.ModeRecords(LocalServer.LocalHost.Active?.Mode) != true)
                                || (friends && _lobby?.Relay.Records != true);
                            if (LocalServer.LocalHost.Active?.IsWatching == true || notRecorded || !control.Arm(id) || !Allowed("recorder"))
                            {
                                session.End();
                                return;
                            }
                            if (session.GameId != id) { clock.Restart(); }
                            var ids = w.slotIds ?? Array.Empty<string>();
                            var local = LocalServer.LocalHost.ServesTheClient() || friends;
                            var file = Path.Combine(control.Folder, ProLeak.Core.Recording.RecordingSession.FileName(DateTime.Now, id));
                            session.Welcome(id, file, new ProLeak.Core.Recording.DemoHeader
                            {
                                GameVersion = _gameRunning, ProLeakVersion = CoreVersion.ToString(), Queue = w.matchInfo?.QueueType.ToString() ?? "",
                                SlotIds = ids, Slot = Array.IndexOf(ids, ConfigApi.PlayFabId), Local = local,
                                BuilderTypes = aag.Natives.Constants.Builder_Types.ToList(),
                                Seed = local ? LocalServer.LocalHost.Active?.Seed : null,
                                GameFiles = DriftCheck.RunningFiles,
                                Mode = friends ? _lobby!.Relay.Mode : local ? LocalServer.LocalHost.Active?.Mode ?? "" : "",
                                ModeVersion = friends ? ModeVersion(_lobby!.Relay.Mode) : local ? ModeVersion(LocalServer.LocalHost.Active?.Mode) : "",
                            });
                            _log.Log(LogHub.CoreSource, CoreLevel.Info, "recording this game to " + file);
                            break;
                        case MapMessage map:
                            session.Map(map.mapName ?? "");
                            break;
                        case SetWaveNumberMessage wave:
                            session.Wave(wave.waveNumber);
                            break;
                        case PostGameStatsMessage stats:
                            session.Result(stats.gameResult.ToString());
                            try
                            {
                                if (Recording.RecordingCards.Of(stats) is { } card) { session.Card(card); }
                            }
                            catch (Exception e) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, "recording card: " + e.Message); }
                            try { session.Ranks(Recording.RecordingRanks.Collect()); }
                            catch (Exception e) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, "recording ranks: " + e.Message); }
                            break;
                    }
                }
                if (session.FilePath == null) { return; }                // outside a recorded game
                var tag = Convert.ToInt32(m.Tag);
                var subject = Convert.ToInt32(m.Subject);
                var tick = aag.Natives.Snapshot.CurrentTime;
                var payload = Recording.ReceivedBytes.ForRecording(from, name, received, () => Recording.WireBytes.Encode(m));
                if (payload == null)
                {
                    session.Skip();
                    if (failed.Add(name)) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"recording {name}: the server's bytes could not be read; this message is left out"); }
                    return;
                }
                var full = m.GetType().FullName ?? name;
                if (!session.HasFormat(full)) { session.Format(full, FormatOf(m)); }
                var record = new ProLeak.Core.Recording.DemoRecord
                {
                    Kind = from == CaptureSide.Server ? ProLeak.Core.Recording.DemoKind.Server : ProLeak.Core.Recording.DemoKind.Client,
                    Tick = tick, Tag = m.Tag, Subject = m.Subject, Payload = payload,
                };
                session.Add(name, record, () => CaptureFormat.Message(clock.ElapsedMilliseconds, runtime.Frame, tick, from, tag, subject, m));
            }
            catch (Exception e)
            {
                session.Skip();
                if (failed.Add(name)) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"recording {name}: {e.GetBaseException().Message}; this message is left out"); }
            }
        };
    }

    // The game data a recording carries for readers without the game (any thread). A map that cannot
    // be read leaves the recording without it.
    private string MapTables(GamePaths paths, string map)
    {
        try { return ProLeak.Core.Recording.GameTables.ReadPacked(paths.Maps, map, _gameRunning); }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"the recording has no game data of the map '{map}': {e.Message}");
            return "";
        }
    }

    private void CheckGameVersion(GamePaths paths)
    {
        using var s = typeof(ProLeakPlugin).Assembly.GetManifestResourceStream("ProLeak.Game.refs.VERSION");
        var built = s == null ? "" : new StreamReader(s).ReadToEnd().Trim();
        var running = File.Exists(paths.GameVersionFile) ? File.ReadAllText(paths.GameVersionFile).Trim() : "";
        _gameBuilt = built;
        _gameRunning = running;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        try { Drift = DriftCheck.Run(paths.Managed, running, DriftCheck.Loaded); }
        catch (Exception e)
        {
            Drift = ProLeak.Core.Drift.DriftReport.Failed(built, running, e.GetBaseException().Message);
            _log.Log(LogHub.CoreSource, CoreLevel.Error, "the game could not be compared with the build: " + e);
        }
        var lines = Drift.LogLines();
        _log.Log(LogHub.CoreSource, Drift.Same ? CoreLevel.Info : CoreLevel.Warning, $"{lines[0]} (checked in {clock.ElapsedMilliseconds} ms)");
        foreach (var line in lines.Skip(1).Take(MostDriftLines)) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, line); }
        if (lines.Count - 1 > MostDriftLines) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"and {lines.Count - 1 - MostDriftLines} more"); }
    }

    private const int MostDriftLines = 40;

    // drift_dump: true in dev mode: every recorded member and message fingerprinted again in this
    // runtime, whatever the file hashes say, and the differing ones written with their lines.
    private void WriteDriftDump(GamePaths paths)
    {
        var path = Path.Combine(paths.Logs, "drift-dump.txt");
        try
        {
            var recorded = ProLeak.Core.Drift.SurfaceFile.Embedded("fingerprints.json") ?? new ProLeak.Core.Drift.SurfaceFile(_gameBuilt);
            var dump = ProLeak.Core.Drift.DriftDump.Write(recorded, DriftCheck.Loaded, onlyDiffering: true);
            File.WriteAllText(path, dump);
            _log.Log(LogHub.CoreSource, CoreLevel.Info, $"drift dump: {dump.Substring(0, dump.IndexOf('\n'))}, written to {path}");
        }
        catch (Exception e) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, "drift dump: " + e.GetBaseException().Message); }
    }

    /// <summary>The running game against the one ProLeak was built for, from startup.</summary>
    internal static ProLeak.Core.Drift.DriftReport? Drift { get; private set; }

    // The game does not keep BepInEx's manager object updating, so ProLeak drives its frame
    // from its own hidden object that survives scene loads.
    private bool _pumpStarted;

    private void StartPump()
    {
        if (_pumpStarted) { return; }
        _pumpStarted = true;
        var go = new GameObject("ProLeak.Pump") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(go);
        go.AddComponent<FramePump>().Owner = this;
    }

    // The version of the plugin a mode id (plugin:name) belongs to.
    private string ModeVersion(string? mode)
    {
        if (string.IsNullOrEmpty(mode) || mode!.IndexOf(':') is var colon && colon < 0) { return ""; }
        return Runtime?.Plugins.Find(mode.Substring(0, colon))?.Manifest?.Version.ToString() ?? "";
    }

    internal void Tick()
    {
        if (Runtime == null)
        {
            if (_failed)
            {
                _rescueQueue?.Drain(e => _log.Log(LogHub.CoreSource, CoreLevel.Error, "update check: " + e));
                UiHost?.Flush();
            }
            return;
        }
        try
        {
            if (!_pumpSeen)
            {
                _pumpSeen = true;
                _log.Log(LogHub.CoreSource, CoreLevel.Info, "frame pump running");
            }
            Runtime.Tick(Time.frameCount);
            UiHost?.Flush();
            _plates?.Face();
            WarmData();
            TickWorld();
            Hooks.InputHooks.Poll();
            _services?.Store?.Tick();
            TickLoading();
            TickUpdateChecks();
            _services?.Scene?.Tick();
            _services?.TickChat();
            Ui.ScreenPanes.Shared.Tick();
            Ui.SpectatorOverview.Tick();
            Ui.PluginCamera.Tick(_uiBound);
            Ui.PaneSavings.Tick();
            Ui.WatchHud.Tick(_uiBound);
            _local?.Tick();
            _lobby?.Tick();
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, CoreLevel.Error, "frame: " + e);
        }
    }

    private Net.LobbyHub? _lobby;

    // What this player is doing, as the lobby shows it: in the lobby's game, in another game, or in the menus.
    private ProLeak.Core.Lobby.MemberState LobbyState()
    {
        var view = _lobby?.Session.View;
        if (_lobby?.Relay.InLeadersGame == true || (view?.Role == ProLeak.Core.Lobby.LobbyRole.Leader && view.GameRunning && LocalServer.LocalHost.Active != null))
        {
            return ProLeak.Core.Lobby.MemberState.Game;
        }
        return LocalServer.LocalHost.Active != null || Tracker?.Machine.Current.InGameServer == true
            ? ProLeak.Core.Lobby.MemberState.Busy
            : ProLeak.Core.Lobby.MemberState.Menu;
    }

    // The plugins this player runs, as the lobby compares them: id, version, and whether each is a developer copy.
    private IReadOnlyList<ProLeak.Core.Lobby.PluginHeld> PluginsHeld(ProLeak.Python.ProLeakRuntime runtime) =>
        runtime.Plugins.Plugins.Where(p => p.Manifest != null && runtime.Plugins.IsRunning(p.Id))
            .Select(p => new ProLeak.Core.Lobby.PluginHeld(p.Id, p.Manifest!.Version.ToString(), _distributor?.DevCopy(p.Id) == true)).ToList();

    // The plugin a mode belongs to, as this player holds it, for the mode's card.
    private ProLeak.Core.Lobby.ModePlugin? PluginOf(ProLeak.Python.ProLeakRuntime runtime, string id) =>
        runtime.Plugins.Find(id)?.Manifest is { } m
            ? new ProLeak.Core.Lobby.ModePlugin(id, m.Name, m.Version.ToString(), _distributor?.DevCopy(id) == true, _distributor?.ApprovedVersion(id))
            : null;

    // Lobby members play local games together over Steam, once the game (and its Steam) runs.
    private void StartLobby()
    {
        if (_local == null || Runtime == null) { return; }
        var runtime = Runtime;
        // The mode's server told this player: their plugins hear it as mode.told, at the host as at a friend's.
        // ProLeak's own messages (core/, such as the player's cooldowns) go to the game's page instead.
        void ToHud(string op, string id, string data)
        {
            var refused = runtime.Ui.Send(LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new Dictionary<string, object?> { ["op"] = op, ["id"] = id, ["data"] = data }));
            if (refused != null) { _log.Log(LogHub.CoreSource, CoreLevel.Error, "HUD message refused: " + refused); }
        }
        void Told(string message, string data)
        {
            if (message.StartsWith("core/", StringComparison.Ordinal))
            {
                if (message == "core/cooldowns") { ToHud("hud.cooldowns", message, data); }
                else if (message == "core/unit_spells") { ToHud("hud.unit_spells", message, data); }
                else if (message == "core/sell_prices") { Ui.SellPrices.Told(data); }
                else if (message == "core/legion_change") { Ui.LegionChange.Told(data); }
                else if (message == "core/pick_legion") { Ui.LegionChange.Pick(); }
                else if (message == "core/legion_picked") { Ui.LegionChange.Picked(); }
                else if (message == "core/continuous")
                {
                    Ui.ContinuousPlay.Told();
                    ToHud("hud.continuous", message, data);
                }
                return;
            }
            if (runtime.Bus.HasHandlers("mode.told", ProLeak.Core.Events.Phase.Post))
            {
                runtime.Bus.Post("mode.told", new ProLeak.Core.Events.DictionaryPayload(new Dictionary<string, object?> { ["message"] = message, ["data"] = data }), runtime.Frame);
            }
        }
        _local.ModeTold += Told;
        if (UiHost != null) { UiHost.SpellClicked += data => _local.TellServer("core/unit_spell", data); }
        _local.Stopped += runtime.Bridge.LocalGameEnded;
        _local.Stopped += Ui.SellPrices.Forget;
        try
        {
            var modes = runtime.Bridge.GameModes;
            var lobby = new Net.LobbyHub(CoreVersion.ToString(), () => ConfigApi.PlayFabId ?? "", () => PluginsHeld(runtime), LobbyState,
                new ProLeak.Core.Net.SavedLobby(Path.Combine(runtime.Paths.Cache, "friends-lobby.txt")), ProLeak.Core.Net.MessageTable.Embedded(),
                m => _log.Log(LogHub.CoreSource, CoreLevel.Info, m),
                text => runtime.Ui.Send(LogHub.CoreSource, ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
                {
                    ["op"] = "toast", ["header"] = "Multiplayer", ["seconds"] = 8, ["text"] = text,
                })),
                new ProLeak.Core.Lobby.LobbyInstaller(() => _distributor,
                    id => runtime.Plugins.Find(id)?.State == ProLeak.Python.PluginState.Disabled,
                    id => runtime.Plugins.Request(ProLeak.Python.PluginRequestKind.Enable, id, "")),
                () => ConfigApi.PartyMembers?.Count > 1,
                () =>
                {
                    // What the party bar's Leave party sends (HudParty's OnLeaveParty).
                    ConfigApi.PartyJoinTime = 0L;
                    Assets.Api.NetworkApi.SendMessage(new aag.Natives.Lib.Networking.Messages.LeavePartyMessage());
                });
            lobby.Session.PluginName = id => runtime.Plugins.Find(id)?.Manifest?.Name ?? _distributor?.ApprovedName(id) ?? id;
            lobby.ModeCard = id => modes.Catalog.Find(id, null) is { } entry ? (modes.Card(entry), modes.PluginOf(entry.Owner)) : null;
            modes.LobbyView = () => lobby.Session.View;
            modes.PluginOf = id => PluginOf(runtime, id);
            modes.MyName = () => ConfigApi.SavedUsername ?? "Player";
            lobby.Changed += runtime.Bridge.FriendsChanged;
            lobby.PeopleChanged += runtime.Bridge.PeopleChanged;
            lobby.Joined += runtime.Bridge.FriendsJoined;
            lobby.InstallAsked += runtime.Bridge.InstallAsked;
            var local = _local;
            lobby.Relay.SignIn = local.SignIn;
            local.RecordsMode = mode => runtime.Bridge.ModeRecords(mode);
            lobby.Relay.Heard = local.TellFromFriend;
            lobby.Relay.Told = Told;
            lobby.Relay.Connect = (host, port) => LocalServer.LocalHost.ConnectClient?.Invoke(host, port);
            lobby.Relay.Guarded = () =>
            {
                LocalServer.BotLookPatch.Install(_harmony);
                return LocalServer.FriendsGameGuard.Install(_harmony);
            };
            LocalServer.BotLookPatch.Guest = slot => lobby.Relay.InLeadersGame
                ? LocalServer.GuestBots.NameOf(aag.Natives.Snapshot.PlayerProperties[slot].Controller.Get(), aag.Natives.Snapshot.PlayerProperties[slot].Name.Get())
                : null;
            LocalServer.FriendsGameGuard.OwnSkins = account => lobby.Relay.InLeadersGame && account == ConfigApi.PlayFabId
                ? LocalServer.Cosmetics.PassSkins().Select(aag.Natives.Api.MapApi.SerializeItemType).ToList()
                : new List<ushort>();
            LocalServer.FriendsGameGuard.Refused = host => _log.Log(LogHub.CoreSource, CoreLevel.Warning, "lobby: kept the game from leaving for " + host);
            local.Lobby = lobby;
            _lobby = lobby;
        }
        catch (Exception e)
        {
            _lobby = null;
            _log.Log(LogHub.CoreSource, CoreLevel.Warning, "lobby: Steam is not available: " + e.Message);
        }
    }

    // After every Update of the frame: what must stay over the game's own per-frame changes.
    internal void LateTick()
    {
        if (Runtime == null) { return; }
        try
        {
            _services?.Scene?.LateTick();
            Ui.ScreenPanes.Shared.LateTick();
            _services?.Lanes.LateTick();
            Ui.TopDown.LateTick();
            Ui.ScreenPanes.Shared.Narrow();
        }
        catch (Exception e) { _log.Log(LogHub.CoreSource, CoreLevel.Error, "late frame: " + e); }
    }

    private bool _pumpSeen;
    private Distributor? _distributor;
    private string? _checkedView;

    // Each opening of the main menu (the game's "launcher" view) checks again for updates. The
    // distributor skips the check while one runs (as at startup) or within a minute of the last.
    private void TickUpdateChecks()
    {
        if (!_uiBound || _distributor == null) { return; }
        var view = HudApi.CurrentView;
        if (view == _checkedView) { return; }
        _checkedView = view;
        if (view == "launcher") { _distributor.Recheck(); }
    }
    private readonly ProLeak.Core.GameAssets.LoadingPhase _phase = new();
    private bool _compiling;
    private (bool Shown, int Done, int Total) _screen;
    private string _loadingSent = "";

    // Each startup task's time limit: generous beside what each takes on a slow machine.
    private static readonly TimeSpan PrecompileLimit = TimeSpan.FromSeconds(120);
    private static readonly TimeSpan DataLimit = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan UpdatesLimit = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan FilesLimit = TimeSpan.FromSeconds(120);
    private static readonly TimeSpan PluginAssetsLimit = TimeSpan.FromSeconds(60);

    private readonly StartupTasks _startup = new();
    private bool _startupBegun;
    private string? _precompileProblem;
    private string? _dataProblem;
    // The game paths each plugin registered, while they load at the start.
    private readonly Dictionary<string, IReadOnlyCollection<string>> _pluginPaths = new(StringComparer.Ordinal);

    // From the UI bind, the game's start waits for every startup task: the code compiled ahead,
    // the game's data read, the checks for updates, the plugins' files and registered assets. A
    // task that fails or runs past its limit takes down what it belongs to, and a card says so.
    private void TickLoading()
    {
        if (!_uiBound || _services?.Store is not { } store || Runtime is not { } runtime) { return; }
        var now = Time.realtimeSinceStartupAsDouble;
        if (!_startupBegun) { BeginStartup(runtime, now); }
        TickStartup(store);
        foreach (var failure in _startup.Update(now)) { StartupFailed(failure); }
        var was = _phase.Loading;
        var asked = _phase.Update(_startup.Busy);
        if (_phase.Loading != was || asked != null) { SendLoading(); }
        if (asked == true) { StartupLogin.Release(m => _log.Log(LogHub.CoreSource, CoreLevel.Warning, m)); }
    }

    private void BeginStartup(ProLeakRuntime runtime, double now)
    {
        _startupBegun = true;
        if (_compiling) { _startup.Begin("precompile", "code compiled ahead", StartupSeverity.Feature, PrecompileLimit, now); }
        _startup.Begin("data", "game data", StartupSeverity.Feature, DataLimit, now);
        if (_distributor != null) { _startup.Begin("updates", "ProLeak", StartupSeverity.Update, UpdatesLimit, now); }
        _startup.Begin("files", "plugin files", StartupSeverity.Feature, FilesLimit, now);
        foreach (var plugin in runtime.Plugins.Plugins)
        {
            var id = "plugin:" + plugin.Id;
            var label = plugin.Manifest?.Name ?? plugin.Id;
            if (plugin.State is PluginState.Faulted or PluginState.Refused or PluginState.Unavailable)
            {
                _startup.Begin(id, label, StartupSeverity.Plugin, PluginAssetsLimit, now);
                _startup.Fail(id, plugin.Reason.TrimEnd('.'));
                continue;
            }
            var paths = runtime.Bridge.RegisteredPaths(plugin.Id);
            if (plugin.State != PluginState.Loaded || paths.Count == 0) { continue; }
            _startup.Begin(id, label, StartupSeverity.Plugin, PluginAssetsLimit, now);
            _pluginPaths[plugin.Id] = paths;
        }
    }

    private void TickStartup(GameAssets.AssetStore store)
    {
        if (!_compiling)
        {
            if (_precompileProblem != null) { _startup.Fail("precompile", _precompileProblem); }
            else { _startup.Done("precompile"); }
        }
        if (_dataWarm)
        {
            if (_dataProblem != null) { _startup.Fail("data", _dataProblem); }
            else { _startup.Done("data"); }
        }
        if (_distributor is { Checking: false } distributor)
        {
            var failures = distributor.CheckFailures;
            if (failures.Count > 0) { _startup.Fail("updates", string.Join("; ", failures)); }
            else { _startup.Done("updates"); }
        }
        if (!store.Loading) { _startup.Done("files"); }
        foreach (var kv in _pluginPaths)
        {
            if (!kv.Value.Any(store.Precaching)) { _startup.Done("plugin:" + kv.Key); }
        }
    }

    // A plugin's registered asset failed to load: the plugin is off. At the start it fails its
    // startup task; later the card comes at once.
    private void PluginFailed(string owner, string reason)
    {
        if (Runtime == null) { return; }
        var task = "plugin:" + owner;
        if (_startup.Has(task) && _startup.Busy)
        {
            _startup.Fail(task, reason);
            return;
        }
        var label = Runtime.Plugins.Find(owner)?.Manifest?.Name ?? owner;
        StartupFailed(new StartupFailure(task, label, StartupSeverity.Plugin, reason));
    }

    // What a failed task takes down, then its card.
    private void StartupFailed(StartupFailure failure)
    {
        if (Runtime == null) { return; }
        _log.Log(LogHub.CoreSource, CoreLevel.Warning, $"{failure.Label} ({failure.Id}): {failure.Reason}");
        switch (failure.Severity)
        {
            case StartupSeverity.Feature when failure.Id == "data":
                Features.Fail("world", "the game's data could not be read: " + failure.Reason);
                break;
            case StartupSeverity.Plugin:
                var id = failure.Id.Substring("plugin:".Length);
                if (Runtime.Plugins.Find(id)?.State == PluginState.Loaded) { Runtime.Plugins.Request(PluginRequestKind.Fault, id, failure.Reason); }
                break;
        }
        Runtime.Ui.Send(LogHub.CoreSource, CardJson(failure));
    }

    // The loading popup: at the game's start, then while registered assets load.
    private void SendLoading()
    {
        if (Runtime == null) { return; }
        var startup = _phase.Loading;
        var json = ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            ["op"] = "loading", ["id"] = LogHub.CoreSource + "/loading", ["show"] = startup || _screen.Shown, ["startup"] = startup,
        });
        if (json == _loadingSent) { return; }
        _loadingSent = json;
        Runtime.Ui.Send(LogHub.CoreSource, json);
    }
    private LocalServer.LocalHost? _local;
    private GameServices? _services;
    private bool _uiBound;

    /// <summary>Whether the game has bound its UI: its statics are safe to read from then on.</summary>
    internal bool UiBound => _uiBound;
    private bool _dataWarm;

    // The game's data tables load early in the main menu. Reading them is ProLeak's cost, so it
    // happens here, at a frame boundary, before any plugin handler asks.
    private void WarmData()
    {
        if (_dataWarm || !_uiBound || _services == null || Runtime == null || !aag.GameData.Reader.ReaderApi.Loaded) { return; }
        _dataWarm = true;
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        foreach (var module in new[] { "units", "legions", "waves", "powerups", "masterminds", "researches", "items", "effects", "projectiles" })
        {
            _services.Data.ModuleJson(module);
        }
        Runtime.WarmAssets();
        Runtime.Host.Run(() =>
        {
            try { Runtime.Host.Runtime.InvokeMethod("warm_data").Dispose(); }
            catch (global::Python.Runtime.PythonException e)
            {
                _dataProblem = "the game's data could not be read: " + e.Message;
                _log.Log(LogHub.CoreSource, CoreLevel.Error, "game data: " + e.Format());
            }
        });
        var ms = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        _log.Log(LogHub.CoreSource, CoreLevel.Info, $"game data loaded in {ms:F0} ms");
    }
    private ProLeak.Core.World.WorldPump? _world;
    private World.SnapshotReader? _reader;
    private object? _worldConnection;
    private int _worldFaults;
    private bool _worldRead;

    // A new game or a reconnect makes the next frame a baseline for the frame-diff events and
    // starts every unit afresh. A fault here stays out of the rest of the frame.
    private static readonly System.Diagnostics.Stopwatch StreamClock = System.Diagnostics.Stopwatch.StartNew();

    private void TickWorld()
    {
        if (_world == null || _reader == null || Tracker == null) { return; }
        try
        {
            var connection = Tracker.Machine.Current;
            if (!ReferenceEquals(connection, _worldConnection))
            {
                _worldConnection = connection;
                _world.Reset();
                _reader.Reset();
                Runtime?.Stream.ResetWorld();
                Net.ServerViewTap.Reset();
                World.StandIns.Reset();
            }
            if (connection is { InGameServer: true, Welcomed: true })
            {
                Net.ServerViewTap.Tick(Runtime?.Stream.WatchesWorld == true, () => World.Regions.All(true));
                World.StandIns.Tick();
            }
            _reader.Track();
            _world.Tick();
            var world = _world;
            Runtime?.Stream.Tick(world.Read, () => World.Regions.All(true), StreamClock.ElapsedMilliseconds);
            // A game's first world read costs most; it happens here rather than in a plugin's handler.
            if (!_worldRead && _world.Json() != null) { _worldRead = true; }
            _worldFaults = 0;
        }
        catch (Exception e)
        {
            // Logged on the first fault and every 600th after it, so a broken read cannot flood the log.
            if (_worldFaults++ % 600 == 0) { _log.Log(LogHub.CoreSource, CoreLevel.Error, "world: " + e); }
        }
    }
    private Ui.Nameplates? _plates;
    private string _gameBuilt = "";
    private string _gameRunning = "";

    // The game is quitting: plugins unload (their on_unload runs), then the process ends. Patches
    // stay, and the Python engine's own shutdown is skipped, since both only slow the exit down.
    internal void Stop()
    {
        if (Runtime == null) { return; }
        _runAnyway?.Stopped();
        _local?.Stop();
        Net.NetTaps.Capture = null;
        _capture?.End();
        Net.NetTaps.Record = null;
        _recording?.End();
        // The writer thread finishes the file; the quit waits for it a little, never for long.
        _recording?.Wait(TimeSpan.FromSeconds(2));
        var started = System.Diagnostics.Stopwatch.StartNew();
        try { Runtime.Shutdown(); }
        catch (Exception e) { _log.Log(LogHub.CoreSource, CoreLevel.Error, "shutdown: " + e); }
        Runtime = null;
        var plugins = started.ElapsedMilliseconds;
        var skipped = false;
        try { skipped = PythonHost.SkipShutdownAtExit(); }
        catch (Exception e) { _log.Log(LogHub.CoreSource, CoreLevel.Warning, "Python exit: " + e); }
        _log.Log(LogHub.CoreSource, CoreLevel.Info,
            $"ProLeak stopped in {started.ElapsedMilliseconds} ms (plugins {plugins} ms; Python exit shutdown {(skipped ? "skipped" : "left in place")})");
    }
}

internal sealed class FramePump : MonoBehaviour
{
    internal ProLeakPlugin? Owner { get; set; }

    private void Update() => Owner?.Tick();

    private void LateUpdate() => Owner?.LateTick();

    private void OnApplicationQuit()
    {
        Ui.PaneSavings.Stop();
        Owner?.Stop();
    }
}
