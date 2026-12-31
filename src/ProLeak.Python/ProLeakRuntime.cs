using System.Collections.Generic;
using System.Linq;
using System;
using ProLeak.Core.Config;
using ProLeak.Core.Distribution;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Logging;
using ProLeak.Core.Ownership;
using ProLeak.Core.Runtime;
using ProLeak.Core.Versioning;
using Python.Runtime;

namespace ProLeak.Python;

public sealed class RuntimeOptions
{
    public string Root { get; set; } = "";
    public PythonOptions Python { get; set; } = new();
    public IConnectionSource Connection { get; set; } = null!;
    public IGameServices Game { get; set; } = new NullGameServices();
    public LogHub Log { get; set; } = new();
    public IClock Clock { get; set; } = new SystemClock();
    public SemVer CoreVersion { get; set; }
    public Action<EventRegistry>? RegisterEvents { get; set; }
    public MemoryRingSink? Ring { get; set; }
    public Func<string> Status { get; set; } = () => "{\"version\":\"\",\"game_built\":\"\",\"game_running\":\"\"}";
}

/// <summary>Builds the core in startup order and drives it once per frame.</summary>
public sealed class ProLeakRuntime
{
    private ProLeakRuntime(PluginPaths paths, CoreConfig config, EventRegistry registry, Gate gate,
        OwnershipRegistry owners, LogHub log, PythonHost host, PluginManager plugins, EventBus bus, Bridge bridge,
        CoreServices services)
    {
        Paths = paths; Config = config; Registry = registry; Gate = gate; Owners = owners; Log = log;
        Host = host; Plugins = plugins; Bus = bus; Bridge = bridge; _services = services;
        plugins.StateChanged += _ => _pluginsChanged = true;
    }

    private bool _pluginsChanged;
    private readonly CoreServices _services;

    /// <summary>Decides which right-clicks open the unit menu.</summary>
    public ProLeak.Core.Ui.UnitMenuGate UnitMenu => _services.UnitMenu;

    /// <summary>
    /// Main thread. A right-click (with Alt when <paramref name="alt"/>) opened the unit menu on
    /// <paramref name="unit"/>, at (<paramref name="x"/>, <paramref name="y"/>) as fractions of the
    /// screen from its bottom left.
    /// </summary>
    public void OpenUnitMenu(short unit, float x, float y, bool alt)
    {
        Host.Run(() =>
        {
            try { Host.Runtime.InvokeMethod("unit_menu_open", unit.ToPython(), x.ToPython(), y.ToPython(), alt.ToPython()).Dispose(); }
            catch (PythonException e) { Log.Log(LogHub.CoreSource, LogLevel.Error, "unit menu: " + e.Format()); }
            catch (Exception e) { Log.Log(LogHub.CoreSource, LogLevel.Error, "unit menu: " + e); }
        });
    }

    public PluginPaths Paths { get; }
    public CoreConfig Config { get; }
    public EventRegistry Registry { get; }
    public Gate Gate { get; }
    public OwnershipRegistry Owners { get; }
    public LogHub Log { get; }
    public PythonHost Host { get; }
    public PluginManager Plugins { get; }
    public EventBus Bus { get; }
    public Bridge Bridge { get; }
    public StreamControl Stream { get; private set; } = null!;
    public RecordControl Record { get; private set; } = null!;
    /// <summary>Record debug games, and the report and zip made of them.</summary>
    public DebugControl Debug { get; private set; } = null!;
    public UiChannel Ui { get; private set; } = null!;
    public MainThreadQueue MainQueue { get; } = new();
    private Debouncer? _devDebouncer;
    private DevWatcher? _devWatcher;
    public long Frame { get; private set; }

    /// <summary>Main thread. Everything except plugins: config, events, gate, Python, bridge.</summary>
    public static ProLeakRuntime Create(RuntimeOptions o)
    {
        var paths = new PluginPaths(o.Root);
        paths.EnsureCreated();
        var config = CoreConfig.Load(paths.CoreConfigPath);
        o.Log.Least = LogHub.LeastFor(config.Dev);
        foreach (var w in config.Warnings) { o.Log.Log(LogHub.CoreSource, LogLevel.Warning, "proleak.yml: " + w); }
        var registry = new EventRegistry();
        o.RegisterEvents?.Invoke(registry);
        var gate = Gate.From(o.Connection);
        var owners = new OwnershipRegistry();
        var host = PythonHost.Start(o.Python);
        var plugins = new PluginManager(host, paths, config, owners, o.Log, new FaultTracker(o.Clock), o.CoreVersion);
        var bus = new EventBus(registry, gate, plugins, plugins.LoadRank);
        plugins.Features = () => o.Game.Features;
        plugins.KnownRequirement = name => registry.TryGet(name, out _) || ProLeak.Core.Drift.FeatureMap.AllFeatures.Contains(name)
            || ProLeak.Core.Drift.FeatureMap.Actions.Contains(name);
        var services = new CoreServices(registry, bus, gate, owners, o.Log, config, paths.Data, o.Game,
            plugins.SettingSpecs, plugins.SettingValues, plugins.SaveSettings,
            (owner, target) => plugins.Request(PluginRequestKind.Reload, target, $"requested by {owner}"),
            plugins.ReportError, plugins.IsActive, o.CoreVersion.ToString());
        services.CallTook = plugins.CallTook;
        services.PluginList = plugins.PluginList;
        services.PluginDir = id => plugins.Find(id)?.Dir;
        services.PluginCard = id => plugins.Find(id)?.Manifest?.Card;
        services.ModeOptionsPath = paths.ModeOptionsPath;
        services.IsLoading = plugins.IsLoading;
        services.DefineSetting = plugins.DefineSetting;
        services.RequestPlugin = (kind, id) =>
            plugins.Request(Enum.TryParse(kind, out PluginRequestKind parsed) ? parsed : throw new ArgumentException($"unknown plugin request {kind}"),
                id, "from the Mods menu");
        services.Ring = o.Ring;
        services.Status = o.Status;
        var bridge = new Bridge(services, host);
        var ui = new UiChannel(host, o.Game, o.Log,
            owner => owner == LogHub.CoreSource || plugins.IsRunning(owner), plugins.ReportError);
        bridge.Ui = ui;
        host.Install(bridge);
        var runtime = new ProLeakRuntime(paths, config, registry, gate, owners, o.Log, host, plugins, bus, bridge, services) { Ui = ui };
        services.SetDev = runtime.SetDev;
        services.SetRenderSavings = runtime.SetRenderSavings;
        services.SetCountCaveSends = runtime.SetCountCaveSends;
        services.SetDebugControls = runtime.SetDebugControls;
        services.SetSandboxRefunds = runtime.SetSandboxRefunds;
        services.SetDetailedTooltips = runtime.SetDetailedTooltips;
        services.SetWaveBar = runtime.SetWaveBar;
        services.SetGameMenuOpacity = runtime.SetGameMenuOpacity;
        services.SetLocalChoice = runtime.SetLocalChoice;
        services.SetPluginHandlerMs = runtime.SetPluginHandlerMs;
        // Held until the game's page is ready, as every message to it.
        ui.Send(LogHub.CoreSource, ProLeak.Core.Ui.GameMenuBackdrop.Message(config.GameMenuOpacity));
        ui.Send(LogHub.CoreSource, ProLeak.Core.Ui.DetailedTooltips.Message(config.DetailedTooltips));
        services.SetReplayCatchUp = runtime.SetReplayCatchUp;
        services.SetModifierKey = runtime.SetModifierKey;
        services.SetReplayView = runtime.SetReplayView;
        runtime.Stream = new StreamControl(config, paths.CoreConfigPath, paths.Data, registry, bus, o.Log, () => runtime.Frame,
            o.CoreVersion.ToString());
        services.Stream = runtime.Stream;
        runtime.Record = new RecordControl(config, paths.CoreConfigPath, System.IO.Path.Combine(paths.Root, "recordings"));
        services.Record = runtime.Record;
        runtime.Debug = new DebugControl(config, paths.CoreConfigPath, System.IO.Path.Combine(paths.Root, "captures"));
        services.Debug = runtime.Debug;
        // The Mods page lists recordings within a handler's budget: their summaries are read ahead.
        var log = o.Log;
        ProLeak.Core.Recording.RecordingList.ReadAhead(runtime.Record.Folder, Bridge.RecordingsPage,
            m => log.Log(LogHub.CoreSource, LogLevel.Warning, m));
        return runtime;
    }

    // Developer mode measures how long each plugin's code runs (the Mods menu shows it); off, nothing is measured.
    // A Mods menu hook in proleak._runtime, called as the core so it may read what only the Mods menu reads.
    private void CallMods(string hook) => Host.Run(() =>
    {
        using var caller = Host.Caller.Enter(LogHub.CoreSource);
        try { Host.Runtime.InvokeMethod(hook).Dispose(); }
        catch (PythonException e) { Log.Log(LogHub.CoreSource, LogLevel.Error, "Mods menu: " + e.Format()); }
        catch (Exception e) { Log.Log(LogHub.CoreSource, LogLevel.Error, "Mods menu: " + e); }
    });

    private void MeasurePlugins(bool on) => Host.Run(() => Host.Runtime.InvokeMethod("set_timing", on.ToPython()).Dispose());

    public void LoadPlugins()
    {
        // With developer mode off, the plugins imported in it stay disabled.
        if (ProLeak.Core.Distribution.DevPlugins.DisableWhenOff(Config, Paths.Plugins)) { Config.Save(Paths.CoreConfigPath); }
        MeasurePlugins(Config.Dev);
        Plugins.DiscoverAndLoad();
        // The Mods menu is ProLeak's own: without it ProLeak cannot be run, so its failure stops ProLeak.
        Exception? failed = null;
        Host.Run(() =>
        {
            // The Mods menu reads what only it may read (the lobby, for the party bar) as it installs.
            using var caller = Host.Caller.Enter(LogHub.CoreSource);
            try { Host.Runtime.InvokeMethod("install_mods_menu").Dispose(); }
            catch (PythonException e) { failed = new InvalidOperationException("the Mods menu could not be installed: " + e.Format()); }
            catch (Exception e) { failed = new InvalidOperationException("the Mods menu could not be installed: " + e.Message, e); }
        });
        if (failed != null) { throw failed; }
        if (Config.Dev) { WatchPlugins(); }
    }

    private void WatchPlugins()
    {
        if (_devWatcher != null) { return; }
        _devDebouncer = new Debouncer(new SystemClock(), TimeSpan.FromMilliseconds(300));
        _devWatcher = new DevWatcher(Paths.Plugins, _devDebouncer);
        _devWatcher.Start();
        Log.Log(LogHub.CoreSource, LogLevel.Info, "dev mode: plugins reload when their files change");
    }

    /// <summary>
    /// Main thread. Turns developer mode on or off and saves it. On, plugins reload when their
    /// files change; off, they stop doing so and every plugin imported in developer mode is
    /// disabled (its files stay). Null, or why not.
    /// </summary>
    public string? SetDev(bool on)
    {
        if (Config.Dev == on) { return null; }
        Config.Dev = on;
        Config.Save(Paths.CoreConfigPath);
        MeasurePlugins(on);
        Log.Least = LogHub.LeastFor(on);
        if (on)
        {
            WatchPlugins();
            return null;
        }
        _devWatcher?.Dispose();
        _devWatcher = null;
        _devDebouncer = null;
        foreach (var id in ProLeak.Core.Distribution.DevPlugins.Ids(Paths.Plugins)) { Plugins.Request(PluginRequestKind.Disable, id, "developer mode is off"); }
        Log.Log(LogHub.CoreSource, LogLevel.Info, "dev mode off: the plugins imported in it are disabled");
        return null;
    }

    /// <summary>Main thread. Turns the counted cave sends on or off and saves it; the next game shows it.</summary>
    public void SetCountCaveSends(bool on)
    {
        if (Config.CountCaveSends == on) { return; }
        Config.CountCaveSends = on;
        Config.Save(Paths.CoreConfigPath);
    }

    /// <summary>Main thread. Turns ProLeak's debug controls on or off and saves it; the game's HUD follows on its next frame.</summary>
    public void SetDebugControls(bool on)
    {
        if (Config.DebugControls == on) { return; }
        Config.DebugControls = on;
        Config.Save(Paths.CoreConfigPath);
    }

    /// <summary>Main thread. Turns the sandbox's free purchases on or off and saves it. The next purchase follows it.</summary>
    public void SetSandboxRefunds(bool on)
    {
        if (Config.SandboxRefunds == on) { return; }
        Config.SandboxRefunds = on;
        Config.Save(Paths.CoreConfigPath);
    }

    /// <summary>Main thread. Makes the HUD's tooltips show their extended text without Ctrl or with it, and saves it.</summary>
    public void SetDetailedTooltips(bool on)
    {
        if (Config.DetailedTooltips == on) { return; }
        Config.DetailedTooltips = on;
        Config.Save(Paths.CoreConfigPath);
        Ui.Send(LogHub.CoreSource, ProLeak.Core.Ui.DetailedTooltips.Message(on));
    }

    /// <summary>
    /// Main thread. Turns a setting of the top bar's waves (<see cref="ProLeak.Core.Ui.WaveBarSettings"/>)
    /// on or off and saves it; the game's HUD follows on its next frame. Null, or why not.
    /// </summary>
    public string? SetWaveBar(string key, bool on)
    {
        if (ProLeak.Core.Ui.WaveBarSettings.Keys.Contains(key) && ProLeak.Core.Ui.WaveBarSettings.On(Config, key) == on) { return null; }
        if (ProLeak.Core.Ui.WaveBarSettings.Set(Config, key, on ? "true" : "false") is { } wrong) { return wrong; }
        Config.Save(Paths.CoreConfigPath);
        return null;
    }

    /// <summary>
    /// Main thread. Sets the game menu background's opacity in percent (0 to 100), saves it and
    /// gives it to the game's page, so the menu's next showing uses it.
    /// </summary>
    public void SetPluginHandlerMs(int ms)
    {
        if (ms < CoreConfig.LeastHandlerMs || ms > CoreConfig.MostHandlerMs)
        {
            throw new ArgumentOutOfRangeException(nameof(ms), ms, $"a plugin's slow call limit is {CoreConfig.LeastHandlerMs} to {CoreConfig.MostHandlerMs} ms");
        }
        if (Config.PluginHandlerMs == ms) { return; }
        Config.PluginHandlerMs = ms;
        Config.Save(Paths.CoreConfigPath);
    }

    public void SetLocalChoice(LocalChoice choice)
    {
        choice.ApplyTo(Config);
        Config.Save(Paths.CoreConfigPath);
    }

    public void SetGameMenuOpacity(int percent)
    {
        if (percent < 0 || percent > 100) { throw new ArgumentOutOfRangeException(nameof(percent), percent, "the game menu's opacity is a percent from 0 to 100"); }
        if (Config.GameMenuOpacity == percent) { return; }
        Config.GameMenuOpacity = percent;
        Config.Save(Paths.CoreConfigPath);
        Ui.Send(LogHub.CoreSource, ProLeak.Core.Ui.GameMenuBackdrop.Message(percent));
    }

    /// <summary>Called with the keys acting as modifiers each time they change (the game applies them).</summary>
    public Action<IDictionary<string, string>> ModifierKeysChanged { get; set; } = _ => { };

    /// <summary>
    /// Main thread. Sets the key acting as <paramref name="modifier"/>, or clears it with none, saves
    /// it and applies it at once. Null, or why not (ModifierBinds.Refusal; the key's name is Unity's).
    /// </summary>
    public string? SetModifierKey(string modifier, string? key)
    {
        if (ProLeak.Core.Config.ModifierBinds.Refusal(modifier, key, k => k != "None" && _services.Game.KeyHeld(k) != null) is { } refused) { return refused; }
        if (string.IsNullOrEmpty(key)) { Config.ModifierKeys.Remove(modifier); }
        else { Config.ModifierKeys[modifier] = key!; }
        Config.Save(Paths.CoreConfigPath);
        ModifierKeysChanged(Config.ModifierKeys);
        return null;
    }

    /// <summary>Main thread. Sets how hard a replay jump catches up and saves it; the next jump catches up so.</summary>
    public void SetReplayCatchUp(ProLeak.Core.Recording.CatchUp catchUp)
    {
        if (Config.ReplayCatchUp == catchUp) { return; }
        Config.ReplayCatchUp = catchUp;
        Config.Save(Paths.CoreConfigPath);
    }

    /// <summary>
    /// Main thread. Sets a replay setting (<see cref="ProLeak.Core.Recording.ReplayViews"/>) and saves
    /// it; autotab, its icons and the 2v2 overview change at once, the others at the next replay. Null, or why not.
    /// </summary>
    public string? SetReplayView(string key, string value)
    {
        var was = ProLeak.Core.Recording.ReplayViews.Keys.Contains(key) ? ProLeak.Core.Recording.ReplayViews.Get(Config, key) : null;
        if (ProLeak.Core.Recording.ReplayViews.Set(Config, key, value) is { } wrong) { return wrong; }
        if (was != value) { Config.Save(Paths.CoreConfigPath); }
        return null;
    }

    /// <summary>Main thread. Turns the rendering savings on or off and saves it; the next frame draws with it.</summary>
    public void SetRenderSavings(bool on)
    {
        if (Config.RenderSavings == on) { return; }
        Config.RenderSavings = on;
        Config.Save(Paths.CoreConfigPath);
    }

    /// <summary>Main thread. Gives the Mods menu the distributor; its changes refresh the menu at the next frame.</summary>
    public void AttachDistribution(Distributor distribution)
    {
        _services.Distribution = distribution;
        distribution.Changed += () => _pluginsChanged = true;
    }

    /// <summary>Main thread, once the game's data has loaded: what the asset calls read, read before any plugin asks.</summary>
    public void WarmAssets() => Bridge.WarmAssets();

    /// <summary>Main thread, once per frame, outside any dispatch.</summary>
    public void Tick(long frame)
    {
        Frame = frame;
        if (_devDebouncer != null)
        {
            Plugins.ReloadChanged(_devDebouncer.Due());
        }
        MainQueue.Drain(e => Log.Log(LogHub.CoreSource, LogLevel.Error, "queued action: " + e));
        try { Bridge.AssetsTick(); }
        catch (Exception e) { Log.Log(LogHub.CoreSource, LogLevel.Error, "assets: " + e); }
        Plugins.ProcessRequests();
        // A recording the Mods menu waits for has been read: the menu goes on with it.
        if (Bridge.WatchReadNow()) { _pluginsChanged = true; }
        // A listed recording of another game has been checked: the Recordings tab marks it.
        if (Bridge.RecordingStatesNow()) { _pluginsChanged = true; }
        // A recording has been imported: the Recordings tab lists it.
        if (Bridge.ImportedNow()) { _pluginsChanged = true; }
        // A debug report moved on or ended: the Advanced tab shows it.
        if (Bridge.DebugChangedNow()) { _pluginsChanged = true; }
        // The lobby changed: the Multiplayer tab shows it, and the mode cards follow it.
        if (Bridge.FriendsChangedNow())
        {
            _pluginsChanged = true;
            CallMods("lobby_changed");
        }
        // The lobby's leader asked this player to install a plugin: the Mods menu asks them.
        if (Bridge.InstallAskedNow()) { CallMods("install_asked"); }
        // This player joined a friend's lobby: the Mods menu opens on the Multiplayer tab.
        if (Bridge.FriendsJoinedNow()) { CallMods("friends_joined"); }
        // A Steam friend's name or state changed: the open invite list shows it.
        if (Bridge.PeopleChangedNow()) { CallMods("people_changed"); }
        if (_pluginsChanged)
        {
            // Told once per frame, after every request has landed.
            _pluginsChanged = false;
            Host.Run(() =>
            {
                // It is the Mods menu's own rebuild: it may call what only the Mods menu may.
                using var caller = Host.Caller.Enter(LogHub.CoreSource);
                try { Host.Runtime.InvokeMethod("mods_changed").Dispose(); }
                catch (PythonException e) { Log.Log(LogHub.CoreSource, LogLevel.Error, "Mods menu: " + e.Format()); }
                catch (Exception e) { Log.Log(LogHub.CoreSource, LogLevel.Error, "Mods menu: " + e); }
            });
        }
        if (!Bridge.NeedsTick) { return; }
        Host.Run(() =>
        {
            try { Host.Runtime.InvokeMethod("tick", frame.ToPython()).Dispose(); }
            catch (PythonException e) { Log.Log(LogHub.CoreSource, LogLevel.Error, "tick: " + e.Format()); }
            catch (Exception e) { Log.Log(LogHub.CoreSource, LogLevel.Error, "tick: " + e); }
        });
    }

    public void Shutdown()
    {
        Stream.Stop();
        _devWatcher?.Dispose();
        _devWatcher = null;
        Plugins.UnloadAll();
    }
}
