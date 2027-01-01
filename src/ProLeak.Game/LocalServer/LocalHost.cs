using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using Assets.Api;
using HarmonyLib;
using ProLeak.Core.Drift;
using ProLeak.Core.Logging;
using ProLeak.Core.Runtime;
using ProLeak.Server;
using ProLeak.Server.Data;
using aag.GameData.Reader;
using aag.Natives;
using aag.Natives.Lib.Primitives;
using aag.Natives.Api;
using aag.Natives.Lib.Matchmaking.Common;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;
using aag.Natives.Lib.Networking.Wrappers;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// Hosts a <see cref="LocalMatch"/> in the game process on the client's own DarkRift 1 server
/// wrapper, bound to a free loopback port. Network callbacks arrive on DarkRift's threads and are
/// handed to the main thread; the match only ever runs there.
/// </summary>
internal sealed partial class LocalHost
{
    private readonly LogHub _log;
    private readonly MainThreadQueue _main;
    private readonly string _version;
    private readonly Harmony _harmony;
    // DarkRift 1's server boots once per process and cannot boot again, even after it closes:
    // the first local game opens it and every later one reuses it.
    private DarkRift1NetworkServer? _listener;
    // The server while a local game runs.
    private DarkRift1NetworkServer? _server;
    private LocalMatch? _match;
    private MapData? _map;
    private Stopwatch _clock = new();
    // The match's time: real time at the rate the match plays.
    private MatchClock _matchClock = new();

    public LocalHost(LogHub log, MainThreadQueue main, string version, Harmony harmony)
    {
        _log = log;
        _main = main;
        _version = version;
        _harmony = harmony;
        Ui.SpectatorOverview.Failed += problem => _log.Log(LogHub.CoreSource, LogLevel.Warning, $"the overview turned off: {problem}");
    }

    /// <summary>A local game could not start; the text says why.</summary>
    public event Action<string>? Failed;

    /// <summary>A local game is loading (true), or has started or stopped (false).</summary>
    public event Action<bool>? Loading;

    /// <summary>Main thread. A wave of the local game ended: its number and the server's canonical state then.</summary>
    public event Action<int, byte[]>? WaveSettled;

    /// <summary>The running host, if any.</summary>
    public static LocalHost? Active { get; private set; }

    /// <summary>The game ids this computer's local server and playback gave the client.</summary>
    internal static readonly ProLeak.Core.Net.LocalGameIds GameIds = new();

    /// <summary>
    /// The name of one of ProLeak's bots: in the local game running, or in the recording of a local
    /// game playing (an official game's bots keep the game's look); null for any other seat.
    /// </summary>
    internal static string? BotNameOf(int slot) => Active switch
    {
        { _watching: { } w } => ProLeak.Core.Recording.RecordedBots.IsProLeakBot(w.Header, slot) ? ProLeak.Server.MatchOptions.DefaultBotName : null,
        { _match: { } match } => match.BotNameOf(slot),
        _ => null,
    };

    /// <summary>The local game running sent maphack, and its settings keep the enemy king in view under it.</summary>
    internal static bool EnemyKingShown => Active is { _watching: null, _match: not null, _kingShown: true };

    // local_maphack_shows_king for the game running, and whether its maphack is on.
    private bool _maphackShowsKing;
    private bool _kingShown;

    /// <summary>The local game running hides the map's seasonal decorations (no <c>local_seasonal</c>).</summary>
    internal static bool SeasonalHidden => Active is { _watching: null, _match: not null, _seasonal: false };

    private bool _seasonal;

    // The local game played is a sandbox game.
    private bool _sandbox;

    /// <summary>The names the client gives the lanes no one plays in the local game running; null outside one.</summary>
    internal static ISet<string>? OpenLaneNames()
    {
        if (Active is not { _watching: null, _match: { } match }) { return null; }
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (var slot = 1; slot <= 8; slot++)
        {
            if (!match.LaneHeld(slot)) { names.Add($"{aag.Natives.Snapshot.PlayerProperties[slot].Name}"); }
        }
        return names;
    }

    public ushort Port { get; private set; }

    public bool Running => _server != null;

    // The default local game's mode: the game as the official server plays it.
    private const string DefaultMode = "proleak";

    /// <summary>The game mode the game being served plays (<c>plugin:name</c>), or null for the official game.</summary>
    public string? Mode { get; private set; }

    /// <summary>A plugin's mode is played on this computer.</summary>
    internal static bool PluginMode => Active is { _watching: null, _match: not null, Mode: not null };

    /// <summary>The ProLeak lobby, whose members play at their own clients over Steam; null where Steam is not running.</summary>
    public Net.LobbyHub? Lobby { get; set; }

    /// <summary>Sends this client to a game server (a friend's game, through its proxy).</summary>
    public static Action<string, ushort>? ConnectClient => Client.Connect;

    /// <summary>Whether a game of this mode (<c>plugin:name</c>, or null for the plain game) is recorded.</summary>
    public Func<string?, bool>? RecordsMode { get; set; }

    /// <summary>Main thread. The mode's server told the player at this computer's client (raised as mode.told).</summary>
    public event Action<string, string>? ModeTold;

    /// <summary>Main thread. The local game ended: the server let its client go.</summary>
    public event Action? Stopped;

    /// <summary>Main thread. A friend's mode client told the mode's server.</summary>
    public void TellFromFriend(int slot, string message, string data) => _match?.TellFromClient(slot, message, data);

    /// <summary>Main thread. One of ProLeak's own messages (core/) from this computer's player to the mode's server, here or at the lobby's leader.</summary>
    public void TellServer(string message, string data)
    {
        if (_match != null) { _match.TellFromClient(_match.HostSlot, message, data); }
        else { Lobby?.Relay.TellLeaderCore(message, data); }
    }

    /// <summary>Main thread. A friend's seat signs in: their connection, relayed, and their account.</summary>
    public void SignIn(ushort connection, string playFabId) => Apply(_match?.Authenticate(connection, playFabId, false));

    /// <summary>The random seed of the game being served, or null before one starts.</summary>
    public int? Seed { get; private set; }

    /// <summary>True when the client's game server is this host.</summary>
    public bool Serves(string? hostname) => Running && hostname == "127.0.0.1";

    /// <summary>
    /// Starts a local game: the game is prepared away from the frame and the client sent to it;
    /// the logo shows once the client opens its loading screen. Null, or why it cannot start.
    /// </summary>
    public string? Play(ProLeak.Core.Config.LocalSettings settings) => Play(settings, DefaultMode, null);

    /// <summary>As <see cref="Play(ProLeak.Core.Config.LocalSettings)"/>, playing a game mode its <paramref name="prepare"/> sets up.</summary>
    public string? Play(ProLeak.Core.Config.LocalSettings settings, string mode, Func<MatchOptions, string?>? prepare)
    {
        if (Running || Active != null || _starting) { return "a local game is already running"; }
        var playFabId = ConfigApi.PlayFabId;
        if (string.IsNullOrEmpty(playFabId)) { return "log in to Legion TD 2 first"; }
        var connect = Client.Connect;
        if (connect == null) { return "this game version does not expose the game server connection ProLeak needs"; }
        _starting = true;
        _main.Enqueue(ShowBand);
        _maphackShowsKing = settings.MaphackShowsKing;
        _kingShown = false;
        _seasonal = settings.Seasonal;
        // Unnamed, the map is the one the lanes call for. A mode seats its lanes as it is set up,
        // so it is set up on the classic map, and again on the 2v2 map when its lanes fit there.
        var maps = settings.Map is { } named ? new[] { named }
            : prepare == null ? new[] { MatchOptions.MapFor(TableOf(settings)) }
            : new[] { LocalMatch.DefaultMap, MatchOptions.TwoVersusTwoMap };
        var files = maps.Select(m => (Name: m, File: MapPath(m))).ToList();
        AwayFromFrame("start", () => files.Select(f => Prepare(settings, f.Name, f.File)).ToList(), setups => Start(playFabId, setups, mode, prepare, connect));
        return null;
    }

    private bool _starting;

    // The band shown while a local game is prepared (StartBand), on its own clock.
    private readonly ProLeak.Core.Ui.StartBand _band = new();
    private static readonly Stopwatch BandClock = Stopwatch.StartNew();

    private void ShowBand()
    {
        if (!_band.Show(BandClock.Elapsed.TotalSeconds)) { return; }
        try { HudApi.LoadUnclickablePopup(ProLeak.Core.Ui.StartBand.Text, ""); }
        catch (Exception e) { _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL could not show the start band: " + e.Message); }
    }

    private void HideBand()
    {
        if (_band.Hide()) { HidePopup(); }
    }

    private void HidePopup()
    {
        try { HudApi.TriggerHudEvent("hidePopup", arg: true); }
        catch (Exception e) { _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL could not hide the start band: " + e.Message); }
    }

    // The ports of game helpers are checked against the game at the session's first local game.
    private bool _nativeChecked;

    // Runs work away from the frame, then start on the frame with what work gave. Start gives
    // null, or why the game did not start; on a problem the player is told.
    private void AwayFromFrame<T>(string what, Func<T> work, Func<T, string?> start)
    {
        System.Threading.Tasks.Task.Run(() =>
        {
            T result;
            try { result = work(); }
            catch (Exception e)
            {
                var problem = $"{e.GetType().Name}: {e.Message}";
                _main.Enqueue(() => NotStarted(what, problem));
                return;
            }
            _main.Enqueue(() =>
            {
                _starting = false;
                string? problem;
                try { problem = start(result); }
                catch (Exception e) { problem = $"{e.GetType().Name}: {e.Message}"; }
                if (problem != null) { NotStarted(what, problem); }
            });
        });
    }

    private void NotStarted(string what, string problem)
    {
        _starting = false;
        HideBand();
        _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not {what}: {problem}");
        Failed?.Invoke(problem);
    }

    // The client's Gold Rush (from the live event), which its tooltips and its gather rate read
    // as a map loads (HudGoldRush): a local game's own while it runs.
    private readonly ClientFlag _goldRush = new(() => ConfigApi.GoldRushEnabled, v => ConfigApi.GoldRushEnabled = v);

    // HudGoldRush shows the Gold Rush incomes in the tooltips on the classic map only. A local game
    // plays Gold Rush on the 2v2 map too, and sets the same incomes once that map has loaded.
    private bool _rushTooltipsDue;
    private bool _sceneHooked;

    private void RushTooltips(string map, bool goldRush)
    {
        _rushTooltipsDue = goldRush && map == MatchOptions.TwoVersusTwoMap;
        if (!_rushTooltipsDue || _sceneHooked) { return; }
        _sceneHooked = true;
        // Added after HudGoldRush's own handler, so it runs after it.
        Assets.Features.Core.MapData.OnPostSceneLoaded += SceneLoaded;
    }

    private void SceneLoaded()
    {
        if (!_rushTooltipsDue || _match == null) { return; }
        _rushTooltipsDue = false;
        try
        {
            ConfigApi.GoldRushEnabledAnd4v4 = true;
            foreach (var unit in ReaderApi.GetModuleEntities("units"))
            {
                string legion = MapApi.Get("units", unit, "legion");
                if (legion == MercenaryLegion)
                {
                    MapApi.SetPlayerOverrideInt(0, "units", unit, "incomebonus", aag.Natives.Extensions.GetGoldRushAdjustedIncome(unit));
                }
            }
            foreach (var research in new[] { "king_attack_research_id", "king_regen_research_id", "king_spell_research_id" })
            {
                MapApi.SetPlayerOverrideInt(0, "researches", research, "incomebonus", GoldRushKingIncome);
            }
            HudApi.ForceRefreshFullUnitTooltipCache();
            HudApi.RefreshHudSource(HudSection.Windshield);
            HudApi.RefreshHudSource(HudSection.Leftbox);
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL Gold Rush tooltips: " + e.Message);
        }
    }

    // The mercenaries' legion, and a king upgrade's income in a Gold Rush (ArcadeInitialization).
    private const string MercenaryLegion = "nether_legion_id";
    private const int GoldRushKingIncome = 5;

    // The Mastermind draw's tables, read from the game's code once for the session; a table
    // that cannot be read is left even, with a warning in warnings.
    private RollTables RollTables(List<string> warnings) => _rollTables ??= ReadRollTables(warnings);

    private RollTables? _rollTables;

    private static RollTables ReadRollTables(List<string> warnings)
    {
        var problems = new List<string>();
        var tables = GameRollTables.Read(typeof(aag.Natives.Lib.Misc.MastermindBuilderV2), i => Enum.GetName(typeof(MastermindVariant), i), problems);
        warnings.AddRange(problems.Select(p => "LOCAL Mastermind draw: " + p + "; that table stays even"));
        return tables;
    }

    // What a local game needs from files and the game's code, read away from the frame: the map,
    // the options it gives and the Mastermind draw's tables. Its log lines wait for the frame.
    private sealed class Setup
    {
        public string Name = "";
        public MapData? Map;
        public MatchOptions? Options;
        public string? Problem;
        public readonly List<string> Warnings = new();
        public string? Timing;
    }

    // Who plays which lane. No team size is the player alone.
    private static IReadOnlyList<SlotOption> TableOf(ProLeak.Core.Config.LocalSettings settings) => settings.Teams is not { } perSide
        ? Array.Empty<SlotOption>()
        : MatchOptions.Teams(perSide, !settings.Experimental.Contains(ProLeak.Core.Config.CoreConfig.NoEnemyTeam),
            settings.Experimental.Contains(ProLeak.Core.Config.CoreConfig.EveryLane));

    private Setup Prepare(ProLeak.Core.Config.LocalSettings settings, string mapName, string mapFile)
    {
        var setup = new Setup { Name = mapName };
        MapData map;
        MatchOptions o;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        long mapMs, optionsMs, tablesMs;
        try
        {
            if (!File.Exists(mapFile)) { setup.Problem = $"there is no map {mapName} in the game's Maps folder";
                return setup; }
            map = MapData.Load(mapFile);
            mapMs = clock.ElapsedMilliseconds;
            o = MatchOptions.FromMap(map, mapName).WithBuilders(map, Constants.Builder_Types);
            setup.Warnings.AddRange(ShippedTuning.Apply(o, ShippedTuning.FromMap(mapFile, out var noRules), noRules));
            optionsMs = clock.ElapsedMilliseconds - mapMs;
            o.Radius = size => aag.Natives.Lib.Primitives.Size.GetSize(size).Radius;
            // The client's playstyles in its own order: a playstyle's index names its icon.
            o.MastermindVariants = Enum.GetNames(typeof(MastermindVariant));
            o.GameElo = settings.GameElo;
            o.Sandbox = settings.Sandbox;
            o.GoldRush = settings.GoldRush;
            o.IncomeAndChill = settings.IncomeAndChill;
            o.RandomSpawns = settings.Experimental.Contains(ProLeak.Core.Config.CoreConfig.RandomSpawns);
            o.SharedLuck = settings.Experimental.Contains(ProLeak.Core.Config.CoreConfig.SharedLuck);
            o.RandomSeed = settings.Seed;
            o.ShowAllReady = settings.ShowAllReady;
            o.SpecialMode = OfficialModes.SpecialMode(settings.SpecialMode);
            o.ArcadeModes = OfficialModes.ArcadeModesOf(settings.ArcadeModes);
            o.RedrawGold = aag.Natives.Lib.Properties.ResearchProperties.GetRedrawRerollGoldCost;
            o.IsPowerfulMercenary = Extensions.IsPowerfulMercenary;
            if (settings.AutoPick != null)
            {
                o.AutoPick = AutoPick.Parse(settings.AutoPick, o.BuilderTypes, o.MastermindVariants, out var pickProblem);
                if (o.AutoPick == null)
                {
                    setup.Problem = pickProblem;
                    return setup;
                }
                o.AutoPickSeconds = settings.AutoPickSeconds;
            }
            if (settings.BotAutoPick != null)
            {
                o.BotPick = AutoPick.Parse(settings.BotAutoPick, o.BuilderTypes, o.MastermindVariants, out var botPickProblem);
                if (o.BotPick == null)
                {
                    setup.Problem = "bots: " + botPickProblem;
                    return setup;
                }
            }
            var before = clock.ElapsedMilliseconds;
            o.RollTables = RollTables(setup.Warnings);
            tablesMs = clock.ElapsedMilliseconds - before;
            o.Slots = TableOf(settings);
            o.EveryLane = o.Slots.Any(s => s.HeldBy > 0);
        }
        catch (MapDataException e)
        {
            setup.Problem = e.Message;
            return setup;
        }
        setup.Map = map;
        setup.Options = o;
        setup.Timing = $"LOCAL prepared in {clock.ElapsedMilliseconds} ms: map {mapMs}, options {optionsMs}, draw tables {tablesMs}";
        return setup;
    }

    private string? Start(string playFabId, IReadOnlyList<Setup> setups, string mode, Func<MatchOptions, string?>? prepare, Action<string, ushort> connect)
    {
        foreach (var w in setups.SelectMany(s => s.Warnings)) { _log.Log(LogHub.CoreSource, LogLevel.Warning, w); }
        var setup = setups[0];
        if (setup.Problem != null) { return setup.Problem; }
        Info(setup.Timing!);
        var (map, o) = (setup.Map!, setup.Options!);
        if (Running || Active != null) { return "a local game is already running"; }
        // A mode sets its own lanes, systems and rules.
        if (prepare?.Invoke(o) is { } unprepared) { return unprepared; }
        if (setups.Skip(1).FirstOrDefault(s => s.Name == MatchOptions.MapFor(o.Slots)) is { } fits)
        {
            if (fits.Problem != null) { return fits.Problem; }
            Info(fits.Timing!);
            (map, o) = (fits.Map!, fits.Options!);
            if (prepare?.Invoke(o) is { } again) { return again; }
        }
        // The leader's lobby takes the mode's seats: each member at their own client, by the team
        // of their slot, unless the mode's seat function placed everyone already.
        var lobby = Lobby?.Session.View is { Role: ProLeak.Core.Lobby.LobbyRole.Leader } led ? led : null;
        if (lobby != null && !o.LanesFixed)
        {
            var (players, host, unseated) = LobbySeats.Players(lobby, playFabId);
            if (unseated != null) { return unseated; }
            var seatSeed = MatchSeed.Of(mode, players.Select(p => p.Name).ToList(), DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            if (o.Seat(players, host, seatSeed) is { } seated) { return seated; }
        }
        if (o.Slots.Count > 0 && o.CheckTable() is { } seating) { return seating; }
        if (!_nativeChecked)
        {
            _nativeChecked = true;
            foreach (var line in NativeChecks.Run(map)) { Info(line); }
        }
        var problem = _listener == null ? Listen() : null;
        if (problem != null) { return problem; }
        var server = _listener!;
        var gameId = Guid.NewGuid().ToString("N").Substring(0, 12);
        GameIds.Remember(gameId);
        o.GameId = gameId;
        o.Version = _version;
        o.TcpPort = Port;
        o.UdpPort = Port;
        o.StartedUtc = DateTime.UtcNow;
        o.PlayFabId = playFabId;
        o.DisplayName = ConfigApi.SavedUsername ?? "Player";
        // The starting workers and income are the client's constant and ProLeak's own (no data file holds them).
        o.StartingWorkers = Constants.StartingWorkers;
        o.Income = 0;
        // Each game's own seed, from its mode, its players and its start, unless the settings give one; a recording names it.
        o.RandomSeed ??= MatchSeed.Of(mode, new[] { o.DisplayName }, new DateTimeOffset(o.StartedUtc).ToUnixTimeSeconds());
        Mode = o.Mode?.Id;
        Seed = o.RandomSeed;
        _map = map;
        _goldRush.Apply(o.GoldRush);
        RushTooltips(o.Map, o.GoldRush);
        o.EveryoneCanPause = lobby?.EveryonePauses ?? true;
        _match = new LocalMatch(o);
        _sandbox = o.Sandbox;
        _match.WaveSettled += (wave, state) => WaveSettled?.Invoke(wave, state);
        _clock = Stopwatch.StartNew();
        _matchClock = new MatchClock();
        _server = server;
        Active = this;
        Info($"LOCAL listening on 127.0.0.1:{Port} game {gameId}, seed {o.RandomSeed}");
        GameLogMarks.MarkServerLog();
        if (lobby != null)
        {
            var seats = lobby.Members.Where(m => m.Steam != lobby.Me)
                .Select(m => (m.Steam, o.Guests.First(g => g.Value.PlayFabId == m.PlayFabId).Key, m.PlayFabId)).ToList();
            Lobby!.Relay.Started(Port, seats);
            Lobby.Session.Start(mode, RecordsMode?.Invoke(Mode) == true, seats.Select(s => s.Steam).ToList());
        }
        var first = o.Waves.Count > 0 ? $"{o.Waves[0].UnitType} x{o.Waves[0].Amount} after {o.Waves[0].BuildSeconds} s" : "none";
        Info($"LOCAL {o.Waves.Count} waves, wave 1: {first}; lane {o.LaneX:0.0},{o.LaneZ:0.0} spawn z {o.SpawnZ:0.0} end z {o.EndZ:0.0}; hold {o.HoldX:0.0},{o.HoldZ:0.0}");
        _main.Enqueue(() => Join(connect, server));
        return null;
    }

    // Opens the session's server on a free loopback port, and makes sure it listens there and
    // nowhere else.
    private string? Listen()
    {
        if (!LoopbackPatch.Install(_harmony)) { return "this game version's server cannot be kept to this computer, so ProLeak does not open it"; }
        BotLookPatch.Install(_harmony);
        MaphackKingPatch.Install(_harmony, _main.Enqueue);
        SeasonalPatch.Install(_harmony, () => SeasonalHidden);
        var server = new DarkRift1NetworkServer();
        server.OnConnected += (id, ip) => _main.Enqueue(() =>
        {
            if (_watching != null) { WatchConnected(id); }
            else if (_match == null) { server.Boot(id); }              // no local game is running
            else { Apply(_match.Connected(id)); }
        });
        server.OnDisconnected += (id, ip) => _main.Enqueue(() => Left(id));
        server.Listen(Received);
        Port = FreePort();
        server.StartServer(Port);
        var bound = Listening();
        if (bound == null)
        {
            return $"the local server could not open port {Port}; restart Legion TD 2 to try again";
        }
        if (!IPAddress.IsLoopback(bound.Address))
        {
            Client.CloseServer?.Invoke();
            return $"the local server opened {bound} instead of this computer only, so ProLeak closed it";
        }
        _listener = server;
        return null;
    }

    // Where DarkRift's listener is bound, or null when it is not.
    private static IPEndPoint? Listening()
    {
        var field = GameSurface.Field("local-server.server.listener");
        return field?.GetValue(null) is TcpListener listener && listener.Server.IsBound ? listener.LocalEndpoint as IPEndPoint : null;
    }

    private void Join(Action<string, ushort> connect, DarkRift1NetworkServer server)
    {
        if (_server != server) { return; }
        try
        {
            connect("127.0.0.1", Port);
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL could not send the client to the local server: " + e.Message);
            Stop();
        }
    }

    /// <summary>Main thread, each frame: deadlines in the match.</summary>
    public void Tick()
    {
        if (_band.Expired(BandClock.Elapsed.TotalSeconds)) { HidePopup(); }
        if (_match != null)
        {
            Apply(_match.Tick(_matchClock.At(_clock.Elapsed, _match.PlaybackRate)));
            TickInspector();
        }
        if (_watching != null) { FeedPlayback(); }
        RestartIfDue();
    }

    // The steering inspector's view, which a failure turns off for the rest of the session.
    private bool _inspectorFailed;
    private Action<string>? _warnInspector;

    private Action<string> WarnInspector =>
        _warnInspector ??= message => _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL steering inspector: " + message);

    private void TickInspector()
    {
        if (_inspectorFailed) { return; }
        try { InspectorView.Tick(WarnInspector); }
        catch (Exception e)
        {
            _inspectorFailed = true;
            _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL could not draw the steering inspector: " + e);
            try { InspectorView.Close(); }
            catch (Exception closing) { _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL could not clear the steering inspector: " + closing.Message); }
        }
    }

    public void Stop()
    {
        HideBand();
        if (_server == null) { return; }
        InspectorView.Close();
        Lobby?.Relay.Ended();
        Lobby?.Session.Ended();
        var server = _server;
        _server = null;
        _match = null;
        if (_watching != null)
        {
            HideBar();
            Recording.PlaybackProfiles.Forget();
            Recording.PlaybackDaylight.On = false;
            Ui.SpectatorOverview.End();
            Recording.PlaybackAudio.Unmute();
            Recording.JumpQuiet.Set(false);
            Ui.ScreenPanes.Shared.Still = false;
            Ui.ScreenPanes.Shared.Jumping = false;
            Ui.PlannedBuilds.Clear();
        }
        _watching = null;
        Net.NetTaps.ReceiveFailed = null;
        _map = null;
        Seed = null;
        Active = null;
        _goldRush.Restore();
        _rushTooltipsDue = false;
        // The server stays open for the next local game; the game's client is let go.
        try
        {
            foreach (var id in server.GetAllConnections()) { server.Boot(id); }
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL stop: " + e.Message);
        }
        Loading?.Invoke(false);
        Stopped?.Invoke();
        Info("LOCAL stopped");
    }

    private void Left(ushort connection)
    {
        Info($"LOCAL client {connection} left");
        if (_watching?.Connection == connection)
        {
            Stop();
            return;
        }
        Apply(_match?.Disconnected(connection));
        if (_match?.State == MatchState.Closed) { Stop(); }
    }

    // A DarkRift thread. Messages are decoded here, while the reader is valid, and handled on the main thread.
    private void Received(ushort sender, byte tag, ushort subject, INetworkReader reader)
    {
        if (_watching != null)
        {
            WatchReceived(sender, tag, subject, reader);
            return;
        }
        _main.Enqueue(() => Info($"LOCAL in {NameOf(tag, subject)} from {sender}"));
        if (Is(tag, subject, Ticket))
        {
            var m = new AuthenticateSessionTicketMessage();
            m.DeserializePayload(ref reader);
            m.sessionTicket = null;                       // a PlayFab credential: never kept or logged
            var playFabId = m.playFabId ?? "";
            var spectate = m.isSpectate;
            _main.Enqueue(() =>
            {
                Apply(_match?.Authenticate(sender, playFabId, spectate));
                AskCosmetics(playFabId);
            });
        }
        else if (tag == HandshakeTag && subject == RequestWelcome)
        {
            _main.Enqueue(() => Apply(_match?.RequestWelcome(sender)));
        }
        else if (Is(tag, subject, Progress))
        {
            var m = new SendRefreshLoadingProgressMessage();
            m.DeserializePayload(ref reader);
            var progress = m.progress;
            _main.Enqueue(() => Apply(_match?.LoadingProgress(sender, progress)));
        }
        else if (Is(tag, subject, DoneLoading))
        {
            _main.Enqueue(() => Apply(_match?.DoneLoading(sender)));
        }
        else if (Is(tag, subject, FinishedLoading))
        {
            _main.Enqueue(() => Apply(_match?.FinishedLoading(sender)));
        }
        else if (Is(tag, subject, TimeSynced))
        {
            _main.Enqueue(() => Apply(_match?.TimeSynced(sender)));
        }
        else if (Is(tag, subject, GameChat))
        {
            var m = new SendGameChatMessage();
            m.DeserializePayload(ref reader);
            var (text, allChat, type) = (m.message ?? "", m.allChat, Convert.ToInt32(m.messageType));
            _main.Enqueue(() => Apply(_match?.Chat(sender, text, allChat, type)));
        }
        else if (Is(tag, subject, LoadBuild))
        {
            var m = new LoadSavedTowerBuildMessage();
            m.DeserializePayload(ref reader);
            var build = m.serializedBuild ?? "";
            _main.Enqueue(() => Apply(_match?.LoadBuild(sender, build)));
        }
        else if (Is(tag, subject, BuildRequest))
        {
            var m = new BuildMessage();
            m.DeserializePayload(ref reader);
            var (builder, type, x, z, facing) = (m.builder, m.unitType ?? "", m.point.x, m.point.z, m.facing.Degrees);
            _main.Enqueue(() => Apply(_match?.Build(sender, builder, type, x, z, facing)));
        }
        else if (Is(tag, subject, UpgradeRequest))
        {
            var m = new UpgradeBatchMessage();
            m.DeserializePayload(ref reader);
            var (type, units) = (m.unitType ?? "", (m.units ?? Array.Empty<short>()).ToList());
            _main.Enqueue(() => Apply(_match?.Upgrade(sender, type, units)));
        }
        else if (Is(tag, subject, AbilityRequest))
        {
            var m = new AbilityCommandMessage();
            m.DeserializePayload(ref reader);
            // Selling, downgrading, the Champion and repositioning have their own orders; any other goes to the tower's ability.
            var order = m.orderString.ToString();
            var units = (m.units ?? Array.Empty<short>()).ToList();
            if (order == SellOrder) { _main.Enqueue(() => Apply(_match?.Sell(sender, units))); }
            else if (order == CancelOrder) { _main.Enqueue(() => Apply(_match?.Downgrade(sender, units))); }
            else if (order == ChampionOrder) { _main.Enqueue(() => Apply(_match?.Champion(sender, units))); }
            else if (m.abilityType is { Length: > 0 } ability && order != RepositionOrder) { _main.Enqueue(() => Apply(_match?.UseAbility(sender, ability, units))); }
            else if (order == RepositionOrder && units.Count > 0)
            {
                var (x, z) = (m.point.x, m.point.z);
                _main.Enqueue(() => Apply(_match?.Reposition(sender, units[0], x, z)));
            }
        }
        else if (Is(tag, subject, TrainRequest))
        {
            var m = new TrainMessage();
            m.DeserializePayload(ref reader);
            var (trainer, type) = (m.builder, m.unitType ?? "");
            _main.Enqueue(() => Apply(_match?.Train(sender, trainer, type)));
        }
        else if (Is(tag, subject, ResearchRequest))
        {
            var m = new ResearchMessage();
            m.DeserializePayload(ref reader);
            var (type, level) = (m.researchType ?? "", m.level);
            _main.Enqueue(() => Apply(_match?.Research(sender, type, level)));
        }
        else if (Is(tag, subject, HireRequest))
        {
            var m = new HireMessage();
            m.DeserializePayload(ref reader);
            var (barracks, type) = (m.builder, m.unitType ?? "");
            _main.Enqueue(() => Apply(_match?.Hire(sender, barracks, type)));
        }
        else if (Is(tag, subject, VariantChoice))
        {
            var m = new ChooseMastermindVariantMessage();
            m.DeserializePayload(ref reader);
            var (variant, lockedIn, excluded) = (m.variant.ToString(), (m.unitTypes ?? Array.Empty<string>()).ToList(),
                (m.excludedVariants ?? Array.Empty<int>()).ToList());
            _main.Enqueue(() => Apply(_match?.ChooseVariant(sender, variant, lockedIn, excluded)));
        }
        else if (Is(tag, subject, LendRequest))
        {
            var m = new LendMoneyMessage();
            m.DeserializePayload(ref reader);
            var gold = m.expectedGold;
            _main.Enqueue(() => Apply(_match?.LendMoney(sender, gold)));
        }
        else if (Is(tag, subject, ExtraGoldChoice))
        {
            var m = new ChooseExtraGoldVariantMessage();
            m.DeserializePayload(ref reader);
            var variant = m.variantNumber;
            _main.Enqueue(() => Apply(_match?.ChooseExtraGold(sender, variant)));
        }
        else if (Is(tag, subject, QueueRequest))
        {
            var m = new QueueActionMessage();
            m.DeserializePayload(ref reader);
            var (unit, type, id, cancel) = (m.sourceUnit, m.queueActionType.ToString(), m.id ?? "", m.isCancel);
            _main.Enqueue(() => Apply(_match?.Queue(sender, unit, type, id, cancel)));
        }
        else if (Is(tag, subject, SyncRequest))
        {
            var m = new RequestSyncUnitMessage();
            m.DeserializePayload(ref reader);
            var unit = m.unit;
            _main.Enqueue(() => Apply(_match?.SyncUnit(sender, unit)));
        }
        else if (Is(tag, subject, PauseRequest))
        {
            _main.Enqueue(() => Apply(_match?.TogglePause(sender)));
        }
        else if (Is(tag, subject, SpellRequest))
        {
            var m = new ChoosePowerupMessage();
            m.DeserializePayload(ref reader);
            var (spell, sub) = (m.powerupType ?? "", m.isSubpowerup);
            _main.Enqueue(() => Apply(_match?.ChooseSpell(sender, spell, sub)));
        }
        else if (Is(tag, subject, EmoteRequest))
        {
            var m = new SendEmoteMessage();
            m.DeserializePayload(ref reader);
            var (index, animation, x, z) = (m.emoteIndex, m.animationType ?? "", m.point.x, m.point.z);
            _main.Enqueue(() => Apply(_match?.Emote(sender, index, animation, x, z)));
        }
        else if (Is(tag, subject, LaneSkinRequest))
        {
            var m = new SendLaneSkinMessage();
            m.DeserializePayload(ref reader);
            var modId = m.modId ?? "";
            _main.Enqueue(() => Apply(_match?.LaneSkin(sender, modId)));
        }
        else if (Is(tag, subject, AutosendRequest))
        {
            var m = new RefreshAutosendEnabledMessage();
            m.DeserializePayload(ref reader);
            var (enabled, decision) = (m.enabled, m.decision.ToString());
            _main.Enqueue(() => Apply(_match?.Autosend(sender, enabled, decision)));
        }
        else if (Is(tag, subject, SelectRequest))
        {
            var m = new SelectMessage();
            m.DeserializePayload(ref reader);
            var unit = m.unit;
            _main.Enqueue(() => Apply(_match?.Select(sender, unit)));
        }
        else if (Is(tag, subject, AckTime))
        {
            var m = new AckServerTimeMessage();
            m.DeserializePayload(ref reader);
            var tick = m.tick;
            _main.Enqueue(() => Apply(_match?.AckTime(sender, tick)));
        }
    }

    // The client messages the host reads, numbered by the game's own message classes.
    private static readonly GenericMessage Ticket = new AuthenticateSessionTicketMessage();
    private static readonly GenericMessage Progress = new SendRefreshLoadingProgressMessage();
    private static readonly GenericMessage DoneLoading = new DoneLoadingGameMessage();
    private static readonly GenericMessage FinishedLoading = new FinishedLoadingScreenMessage();
    private static readonly GenericMessage TimeSynced = new ClientTimeSyncedGameLoadMessage();
    private static readonly GenericMessage AckTime = new AckServerTimeMessage();
    private static readonly GenericMessage GameChat = new SendGameChatMessage();
    private static readonly GenericMessage LoadBuild = new LoadSavedTowerBuildMessage();
    private static readonly GenericMessage BuildRequest = new BuildMessage();
    private static readonly GenericMessage UpgradeRequest = new UpgradeBatchMessage();
    private static readonly GenericMessage AbilityRequest = new AbilityCommandMessage();
    private static readonly GenericMessage TrainRequest = new TrainMessage();
    private static readonly GenericMessage ResearchRequest = new ResearchMessage();
    private static readonly GenericMessage HireRequest = new HireMessage();
    private static readonly GenericMessage VariantChoice = new ChooseMastermindVariantMessage();
    private static readonly GenericMessage ExtraGoldChoice = new ChooseExtraGoldVariantMessage();
    private static readonly GenericMessage LendRequest = new LendMoneyMessage();
    private static readonly GenericMessage PauseRequest = new TryPauseGameMessage();
    private static readonly GenericMessage SyncRequest = new RequestSyncUnitMessage();
    private static readonly GenericMessage QueueRequest = new QueueActionMessage();
    private static readonly GenericMessage EmoteRequest = new SendEmoteMessage();
    private static readonly GenericMessage LaneSkinRequest = new SendLaneSkinMessage();
    private static readonly GenericMessage SelectRequest = new SelectMessage();
    private static readonly GenericMessage SpellRequest = new ChoosePowerupMessage();
    private static readonly GenericMessage AutosendRequest = new RefreshAutosendEnabledMessage();
    private const string SellOrder = "Sell";
    private const string CancelOrder = "Cancel";
    private const string ChampionOrder = "Champion";
    private const string RepositionOrder = "Reposition";
    private static readonly byte HandshakeTag = Ticket.Tag;
    private static readonly ushort RequestWelcome = Convert.ToUInt16(Handshakes.RequestGameServerWelcome);

    private static bool Is(byte tag, ushort subject, GenericMessage m) => tag == m.Tag && subject == m.Subject;

    private static string NameOf(byte tag, ushort subject)
    {
        if (tag == 0 && subject < Constants.Handshakes_Names.Length) { return "handshake " + Constants.Handshakes_Names[subject]; }
        if (tag == 1 && subject < Constants.ClientToServerMessages_Names.Length) { return Constants.ClientToServerMessages_Names[subject]; }
        return $"tag {tag} subject {subject}";
    }

    private void Apply(IReadOnlyList<object>? outputs)
    {
        if (outputs == null || _server == null) { return; }
        // Keyframes in a row go out together, in batches the size the game's own server sends.
        var keyframes = new List<(UnitKeyframeMessage Keyframe, IReadOnlyList<ushort> To)>();
        foreach (var o in outputs)
        {
            var keyframe = Keyframe(o);
            if (keyframe != null)
            {
                var to = RecipientsOf(o, keyframe.Value.Connection);
                keyframes.Add((keyframe.Value.Keyframe, to));
                if (o is UnitBuffsOut counted) { keyframes.AddRange(StackCounts(counted).Select(k => (k, to))); }
                if (o is UnitValueOut { Value: UnitValue.Scale } scaled) { _syncedScales.Keyframed(scaled.Unit); }
                continue;
            }
            SendKeyframes(keyframes);
            // With friends at their own clients, the output goes to everyone, a team or its player,
            // and a unit's to the clients whose side sees it.
            _routedTo = _match?.Recipients(o);
            switch (o)
            {
                case AuthenticatedOut a:
                    Send(new AuthenticatedMessage { authenticated = a.Authenticated }, a.Connection);
                    break;
                case WelcomeOut w:
                    Send(Welcome(w), w.Connection);
                    break;
                case ReadyOut r:
                    Send(new MatchmakingPlayerReadyMessage { readyPlayers = r.Ready, expectedPlayers = r.Expected }, r.Connection);
                    break;
                case AllReadyOut all:
                    Send(new MatchmakingPlayerAllReadyMessage { expectedPlayers = all.Expected }, all.Connection);
                    break;
                case MapOut map:
                    Send(new MapMessage { mapName = map.MapName, hash64 = "", player = Convert.ToUInt16(map.Slot) }, map.Connection);
                    // The client opens its loading screen on the map: the logo shows from then on.
                    HideBand();
                    Loading?.Invoke(true);
                    break;
                case ProgressOut p:
                    Send(new RefreshLoadingProgressMessage { player = Convert.ToUInt16(p.Slot), progress = p.Progress }, p.Connection);
                    break;
                case ServerTimeOut t:
                    Send(new SendServerTimeMessage { currentTime = t.CurrentTime }, t.Connection);
                    break;
                case AckAckOut ack:
                    Send(new AckAckServerTimeMessage { currentTime = ack.CurrentTime, rtt = ack.Rtt }, ack.Connection, quiet: true);
                    break;
                case HeartbeatOut beat:
                    Send(new SyncTimeHeartbeatMessage { currentTime = beat.CurrentTime, forced = false }, beat.Connection, quiet: true);
                    break;
                case ControllerOut c:
                    Send(new SyncPlayerControllerMessage
                    {
                        tick = c.Tick, player = Convert.ToUInt16(c.Slot), controller = c.PlayFabId, name = c.Name, muted = false,
                        customizationIds = Cosmetics.Skins(c.PlayFabId).Select(MapApi.SerializeItemType).ToList(),
                    }, c.Connection);
                    break;
                case LaneSkinOut skin:
                    Send(new UpdatePlayerLaneSkinMessage { player = Convert.ToUInt16(skin.Slot), modId = skin.ModId }, skin.Connection);
                    break;
                case PlayerStateOut ps:
                    Send(PlayerState(ps), ps.Connection);
                    break;
                case WaveNumberOut wn:
                    Send(new SetWaveNumberMessage { waveNumber = wn.Wave }, wn.Connection);
                    break;
                case UnitOut u:
                    SendUnit(u);
                    // The client reads no scale from a sync: the unit's follows as a keyframe.
                    if (_syncedScales.After(u.Unit, u.IsNew, u.ModelScale) is { } scale)
                    {
                        keyframes.Add((new UnitKeyframeMessage(u.Unit, ModelScaleKeyframe, u.Tick, scale), _routedTo ?? new[] { u.Connection }));
                    }
                    break;
                case DefenderOut df:
                    Send(new UpdatePlayerDefenderPlayerTimelineMessage { tick = df.Tick, player = Convert.ToUInt16(df.Slot), value = Convert.ToUInt16(df.Defender) }, df.Connection);
                    break;
                case AttackerOut ak:
                    Send(new UpdatePlayerAttackerPlayerTimelineMessage { tick = ak.Tick, player = Convert.ToUInt16(ak.Slot), value = Convert.ToUInt16(ak.Attacker) }, ak.Connection);
                    break;
                case LegionOut lg:
                    Send(new UpdatePlayerLegionUnitTypeMessage { tick = lg.Tick, player = Convert.ToUInt16(lg.Slot), value = lg.UnitType }, lg.Connection);
                    break;
                case HudSourceOut hs:
                    if (Enum.TryParse<HudSection>(hs.Section, out var section))
                    {
                        Send(new SetHudSourceMessage { tick = hs.Tick, section = section, unit = hs.Unit }, hs.Connection);
                    }
                    break;
                case RollsOut r:
                    Send(new UpdatePlayerRollsTimelineMessage { tick = r.Tick, player = Convert.ToUInt16(r.Slot), value = r.Fighters.ToList() }, r.Connection);
                    break;
                case ImageOut im:
                    Send(new UpdatePlayerImageTimelineMessage { tick = im.Tick, player = Convert.ToUInt16(im.Slot), value = im.Path }, im.Connection);
                    break;
                case MonumentsOut mo:
                    Send(MonumentsMessage(mo), mo.Connection);
                    break;
                case StatOut st:
                    Send(StatMessage(st), st.Connection, quiet: true);
                    break;
                case OccupyOut oc:
                    Send(new UpdateSquareOccupyTimelineMessage
                    {
                        tick = oc.Tick, player = Convert.ToUInt16(oc.Slot),
                        constructionInfo = new ConstructionInfo(oc.Unit, oc.UnitType, new Point(oc.X, oc.Z), 0f),
                    }, oc.Connection);
                    break;
                case TrainedOut tr:
                    Send(new ConfirmUnitTrainedMessage { player = Convert.ToUInt16(tr.Slot), unit = tr.Unit, unitType = tr.UnitType, canceled = false }, tr.Connection);
                    break;
                case ResearchOut rs:
                    Send(new UpdateResearchLevelMessage { researchType = rs.ResearchType, level = rs.Level }, rs.Connection);
                    break;
                case SquaresBuildableOut sb:
                    Send(new MakeSquaresBuildableMessage
                    {
                        points = sb.Points.Select(pt => new aag.Natives.Lib.Primitives.Point(pt.X, pt.Z)).ToList(), buildable = sb.Buildable, enableGrid = sb.ShowGrid,
                    }, sb.Connection);
                    break;
                case AnnouncementOut an:
                    Send(new LoudAnnouncementMessage { serializedMessage = Apex(an.ApexId, Array.Empty<string>()), tag = an.Tag }, an.Connection);
                    break;
                case DualBuildingOut db:
                    Send(new UpdatePlayerDualBuildingMessage { tick = db.Tick, player = Convert.ToUInt16(db.Slot), value = db.Value }, db.Connection);
                    break;
                case ForceSelectOut fs:
                    Send(new ForceSelectUnitMessage { unit = fs.Unit, expectCurrentSelectedUnit = fs.Expected }, fs.Connection);
                    break;
                case HiredOut hi:
                    Send(new ConfirmUnitHiredMessage { player = Convert.ToUInt16(hi.Slot), unit = hi.Unit, unitType = hi.UnitType, fromQueue = false }, hi.Connection);
                    break;
                case VariantWindowOut vw:
                    Send(new ShowMastermindVariantWindowMessage
                    {
                        mastermindPlaystyleStatuses = vw.Statuses
                            .Select(st => Enum.TryParse<MastermindPlaystyleStatus>(st, out var status) ? status : MastermindPlaystyleStatus.Unavailable).ToList(),
                        classicSpecialModeIndex = vw.SpecialMode,
                    }, vw.Connection);
                    break;
                case RerollWindowOut rw:
                    Send(new ShowRerollWindowMessage
                    {
                        unitTypes = rw.UnitTypes.ToList(), guaranteedUnitTypes = new List<string>(), mulligansRemaining = 0,
                        enableAutopick = rw.Autopick, isAristocrat = rw.IsAristocrat, isLockIn = rw.IsLockIn, isSwarm = rw.IsSwarm,
                    }, rw.Connection);
                    break;
                case ReadyPlayersOut rp:
                    Send(new UpdateReadyPlayersMessage
                    {
                        active = rp.Active, message = ApexText.Ready(rp.Waiting),
                        readyPlayers = rp.Ready, totalPlayers = rp.Total,
                    },
                        rp.Connection);
                    break;
                case InspectorShownOut ins:
                    Send(new ShowInspectorMessage { enabled = ins.Shown }, ins.Connection);
                    break;
                case InspectorOut io:
                    Send(Inspector(io), io.Connection, quiet: true);
                    break;
                case ConsoleOut co:
                    Send(new ConsoleLogMessage { output = co.Text ?? Apex(co.ApexId, co.Args) }, co.Connection);
                    break;
                case SavedBuildOut sb:
                    Send(new SavedTowerBuildMessage { serializedBuild = sb.Build }, sb.Connection);
                    break;
                case NoticeOut n:
                    Send(new DisplayGameTextMessage { header = n.Header, content = n.Text, duration = n.Seconds, image = n.Image }, n.Connection);
                    break;
                case ClassicModesOut cm:
                    Send(new RefreshClassicModeEnabledMessage { incomeAndChillEnabled = cm.IncomeAndChill, modeIndex = cm.SpecialMode }, cm.Connection);
                    break;
                case GarrisonOut g:
                    Send(new SyncUnitGarrisonMessage { unit = g.Unit, supplierTypes = g.Types.ToList(), supplierCounts = g.Counts.ToList(),
                        supplierProgresses = g.Counts.Select(_ => 0f).ToList() }, g.Connection);
                    break;
                case BarracksEnabledOut be:
                    Send(new SetBarracksEnabledMessage { barracksEnabled = be.Barracks, kingUpgradesEnabled = be.KingUpgrades, barracksDisabledDescription = be.BarracksText,
                        kingUpgradesDisabledDescription = be.KingUpgradesText }, be.Connection);
                    break;
                case ArrowTextOut at:
                    // Passing through: the HUD switch alone, no mission step.
                    Send(new CreateTutorialArrowTextMessage { id = at.Id, uiKey = "", message = at.Message, successTrigger = TutorialEvents.None, idIfSuccess = "",
                        failTrigger = TutorialEvents.None, idIfFail = "", point = Point.Zero, unit = -1, flags = ArrowTextFlags.ShowImmediately | ArrowTextFlags.PassThrough,
                        arg1 = "" }, at.Connection);
                    break;
                case ChatOut ch:
                    Send(new UpdateChatTimelineMessage { timestamp = ch.Tick, player = Convert.ToUInt16(ch.Slot), message = ch.Message, allChat = ch.AllChat,
                        messageType = Enum.ToObject(typeof(ChatMessageType), ch.MessageType) is ChatMessageType type ? type : ChatMessageType.Standard }, ch.Connection);
                    break;
                case GameTextOut gt:
                    Send(new DisplayGameTextMessage { header = gt.Header, content = gt.Content ?? Apex(gt.ApexId, gt.Args), duration = gt.Duration, image = gt.Image },
                        gt.Connection);
                    break;
                case GatherRateOut gr:
                    Send(new UpdatePlayerMythiumGatherRateMessage { tick = gr.Tick, player = Convert.ToUInt16(gr.Slot), value = gr.Rate }, gr.Connection);
                    break;
                case AutosendOut ao:
                    if (Enum.TryParse<SendDecision>(ao.Decision, out var decision))
                    {
                        Send(new RefreshAutosendStatusMessage { enabled = ao.Enabled, player = Convert.ToUInt16(ao.Slot), decision = decision }, ao.Connection);
                    }
                    break;
                case QueueStateOut qs:
                    if (Enum.TryParse<QueueActionType>(qs.Type, out var queueType))
                    {
                        Send(new SyncQueueStateMessage
                        {
                            player = Convert.ToUInt16(qs.Slot), sourceUnit = qs.Unit, queueActionType = queueType, ids = qs.Ids.ToArray(), queueAmounts = qs.Amounts.ToArray(),
                        }, qs.Connection);
                    }
                    break;
                case AutoSendPreviewOut ap:
                    Send(new RefreshAutoSendMercsMessage
                    {
                        player = Convert.ToUInt16(ap.Slot), sendDecision = LocalMatch.DecisionValue(ap.Decision), sendPreview = ap.Preview.ToArray(),
                    }, ap.Connection);
                    break;
                case PlaybackOut pb:
                    Send(new RefreshPlaybackRateMessage { playbackRate = pb.Rate }, pb.Connection);
                    break;
                case EmoteOut em:
                    Send(new ReceiveEmoteMessage
                    {
                        emoteIndex = em.Index, player = Convert.ToUInt16(em.Slot), animationType = em.Animation,
                        point = new aag.Natives.Lib.Primitives.Point(em.X, em.Z),
                    }, em.Connection);
                    break;
                case ExtraGoldCountersOut eg:
                    Send(new RefreshExtraGoldCountersMessage
                        {
                            player = Convert.ToUInt16(eg.Slot), dwarfBankerGold = eg.BankerGold, chloropixieMythium = eg.ChloropixieMythium,
                            executionerGold = eg.ExecutionerGold, hybridGold = eg.HybridGold, fiestaGold = eg.FiestaGold,
                        },
                        eg.Connection);
                    break;
                case SoundOut so:
                    Send(new PlayGlobalSoundMessage { sfxPath = so.Path, announcer = so.Announcer, ui = so.Ui }, so.Connection);
                    break;
                case UnitSoundOut us:
                    if (Enum.TryParse<UnitSoundTypes>(us.Kind, out var kind))
                    {
                        Send(new PlaySoundFromUnitMessage { unit = us.Unit, soundType = kind }, us.Connection);
                    }
                    break;
                case PickedVariantOut pv:
                    if (Enum.TryParse<MastermindVariant>(pv.Variant, out var variant))
                    {
                        Send(new SetPickedMastermind { variant = variant }, pv.Connection);
                    }
                    break;
                case EventOut ev:
                    Send(new CustomEventMessage { tick = ev.Tick, eventIndex = ev.Index }, ev.Connection);
                    break;
                case HideOut h:
                    Send(new ForceHideUnitMessage { tick = h.Tick, unit = h.Unit }, h.Connection, quiet: true);
                    break;
                case DeployStacksOut ds:
                    Send(ChallengeMessages.DeployStacks(ds), ds.Connection);
                    break;
                case ObjectivesOut ob:
                    Send(ChallengeMessages.Objectives(ob), ob.Connection);
                    break;
                case ChallengeVictoryOut cv:
                    Send(ChallengeMessages.Victory(cv), cv.Connection);
                    break;
                case ExtraGoldMenuOut em:
                    Send(new ShowExtraGoldVariantMenuMessage(), em.Connection);
                    break;
                case MoneyLentOut ml:
                    Send(new ConfirmMoneyLendMessage { lendedGold = ml.Gold, penalty = ml.Penalty }, ml.Connection);
                    break;
                case MoneylenderOut mo:
                    Send(new SyncMoneyLendMessage { enabled = mo.Enabled }, mo.Connection);
                    break;
                case ForcePickLegionOut fp:
                    Send(new ForcePickLegionMessage { legionType = fp.LegionType }, fp.Connection);
                    break;
                case MaphackOut mh:
                    Send(new MaphackEnabledMessage(), mh.Connection);
                    if (_maphackShowsKing)
                    {
                        _kingShown = true;
                        MaphackKingPatch.Reveal();
                    }
                    break;
                case MinimapOut mm:
                    Send(new SetMinimapImageMessage { minimapPath = mm.Image }, mm.Connection);
                    break;
                case RegionVisibleOut rv:
                    Send(new SetRegionVisibleMessage { tick = rv.Tick, player = Convert.ToUInt16(rv.Player), shape = Shape(rv.Excluded) }, rv.Connection);
                    break;
                case RegionHiddenOut rh:
                    Send(new SetRegionHiddenMessage { tick = rh.Tick, player = Convert.ToUInt16(rh.Player), shape = Shape(rh.Excluded) }, rh.Connection);
                    break;
                case WaveTimeOut wt:
                    Send(new SetWaveTimeMessage { endTick = wt.EndTick, isPaused = wt.Paused }, wt.Connection);
                    break;
                case StartedOut st:
                    Loading?.Invoke(false);
                    Send(new GameStartedMessage
                    {
                        tick = st.Tick, showPregame = st.ShowPregame, missionId = "",
                        settings = new aag.Natives.Lib.ViewObjects.CustomGameSettingsProperties { customGameModes = GameModes(st.ArcadeModes), sandboxMode = _sandbox },
                    }, st.Connection);
                    break;
                case EffectOut ef:
                    SendEffect(ef);
                    break;
                case MissileOut mi:
                    SendMissile(mi);
                    break;
                case SpellHitOut sh:
                    SendSpellMissile(sh);
                    break;
                case AbilityMissileOut am:
                    SendAbilityMissile(am);
                    break;
                case UnitEffectOut ue:
                    SendUnitEffect(ue);
                    break;
                case DamageTrackerOut dt:
                    var tracker = new aag.Natives.Lib.Misc.PlayerDamageTracker();
                    foreach (var line in dt.Lines)
                    {
                        tracker.table[line.Unit] = new aag.Natives.Lib.Misc.PlayerDamageTrackerValue
                        {
                            damage = line.Damage, abilityDamage = 0f, damageTaken = line.DamageTaken, isMercenary = line.Mercenary,
                        };
                    }
                    Send(new RefreshPlayerDamageTrackerMessage { tracker = tracker }, dt.Connection, quiet: true);
                    break;
                case EnemiesLeftOut el:
                    if (el.West) { Send(new SetWestEnemiesRemainingTextMessage { amount = el.Amount }, el.Connection, quiet: true); }
                    else { Send(new SetEastEnemiesRemainingTextMessage { amount = el.Amount }, el.Connection, quiet: true); }
                    break;
                case BountyLeftOut bl:
                    Send(new RefreshGoldBountyRemainingMessage { goldBountyRemaining = bl.Bounty, leakGoldRemaining = bl.Leaked, castleGold = bl.Castle, cartelGold = bl.Cartel },
                        bl.Connection, quiet: true);
                    break;
                case MercenariesReceivedOut mr:
                    Send(new RefreshMercenariesReceivedMessage
                    {
                        mythiumReceived = mr.MythiumReceived.ToList(), mythiumSent = mr.MythiumSent.ToList(),
                        mercenariesReceived = mr.Mercenaries.Select(l => l.Select(MapApi.SerializeUnitType).ToList()).ToList(),
                        hideNotifications = false,
                        kingUpgrades = mr.KingUpgrades.Select(l => l.Select(MapApi.SerializeResearchType).ToList()).ToList(),
                        opponentKingUpgrades = mr.KingUpgrades.Select(_ => new List<ushort>()).ToList(),
                        opponentKingUpgradesValue = mr.KingUpgrades.Select(_ => 0).ToList(),
                        opponentExtraIcons = mr.KingUpgrades.Select(_ => new List<string>()).ToList(),
                    }, mr.Connection);
                    break;
                case VersusOut vs:
                    Send(new ShowVersusOverlayMessage
                    {
                        versusInfos = vs.Players.Select(p => new aag.Natives.Lib.Misc.PlayerVersusInfo
                        {
                            player = Convert.ToUInt16(p.Slot), tagline = "", guildAbbr = "", openingUnitType = p.Opening,
                        }).ToList(),
                    }, vs.Connection);
                    break;
                case LeakedOut lk:
                    Send(new DisplayPlayerLeakedTextMessage
                    {
                        header = "legion", content = Apex("player_leaked_lane", new[] { $"|player({lk.Slot})", $"|c({lk.Colour}):({lk.Percent}%)|r" }),
                        duration = 10f, image = lk.Them ? "icons/LeakedThem.png" : "icons/Leaked.png", leakTime = lk.Seconds, mercenariesReceived = lk.Mercenaries.ToArray(),
                        mercenariesReceivedDead = lk.MercenariesDead.ToArray(), shutdownGold = lk.ShutdownGold,
                    }, lk.Connection);
                    break;
                case ClearedOut cl:
                    Send(new DisplayPlayerClearedTextMessage
                    {
                        header = "legion", content = Apex("player_cleared_lane", new[] { $"|player({cl.Slot})" }), duration = 10f, image = "icons/Cleared.png",
                        clearTime = cl.Seconds,
                    }, cl.Connection);
                    break;
                case LeakedShareOut ls:
                    Send(new UpdatePlayerLeakedPercentOnWaveMessage { player = Convert.ToUInt16(ls.Slot), waveNumber = ls.Wave, percent = ls.Percent }, ls.Connection);
                    break;
                case SuddenDeathOut sd:
                    Send(new RefreshSuddenDeathCountMessage { suddenDeathCount = sd.Count }, sd.Connection);
                    break;
                case StackrankOut sr:
                    Send(new RefreshPlayerStackrankMessage { stackrankProperties = sr.Rows.Select(StackrankRowOf).ToList() }, sr.Connection);
                    break;
                case LeakRatioOut lr:
                    Send(new RefreshLeakRatioMessage { player = Convert.ToUInt16(lr.Slot), leakRatioFirstNumber = lr.First, leakRatioSecondNumber = lr.Second }, lr.Connection);
                    break;
                case PingOut pi:
                    if (Enum.TryParse<PingType>(pi.Type, out var ping))
                    {
                        Send(new MapPingMessage { player = Convert.ToUInt16(pi.Player), pingType = ping, point = new aag.Natives.Lib.Primitives.Point(pi.X, pi.Z) },
                            pi.Connection);
                    }
                    break;
                case ThemeOut th:
                    Send(new PlaySpecialThemeMessage { sfxPath = th.Path }, th.Connection);
                    break;
                case SoundAtOut sa:
                    Send(new PlaySoundAtPointMessage { sfxPath = sa.Path, point = new aag.Natives.Lib.Primitives.Point(sa.X, sa.Z) }, sa.Connection);
                    break;
                case WinChanceOut wc:
                    Send(new RefreshSpectatorWinProbabilitiesMessage { westWinProbability = wc.West, eastWinProbability = wc.East }, wc.Connection);
                    break;
                case CameraOut ca:
                    Send(new SetCameraPositionMessage { point = new aag.Natives.Lib.Primitives.Point(ca.X, ca.Z), unit = ca.Unit, locked = ca.Locked, instant = true },
                        ca.Connection);
                    break;
                case GameOverOut go:
                    Send(PostGame(go), go.Connection);
                    break;
                case KilledOut ki:
                    Send(new UnitKilledEventMessage { tick = ki.Tick, unit = ki.Unit, killer = ki.Killer, bounty = ki.Bounty, bountyReceiver = Convert.ToUInt16(ki.Receiver) },
                        ki.Connection, quiet: true);
                    break;
                case SpellChoicesOut sc:
                    Send(new UpdatePlayerPowerupChoicesTimelineMessage { tick = sc.Tick, player = Convert.ToUInt16(sc.Slot), value = sc.Spells.ToList() }, sc.Connection,
                        quiet: sc.Slot != LocalMatch.FirstSlot);
                    break;
                case SpellWindowOut sw:
                    Send(new ShowPowerupsWindowMessage { powerupTypes = sw.Spells.ToList(), forced = sw.Forced }, sw.Connection);
                    break;
                case SpellChosenOut sp:
                    Send(new UpdatePlayerPowerupSelectedTimelineMessage { tick = sp.Tick, player = Convert.ToUInt16(sp.Slot), value = sp.Spell }, sp.Connection);
                    break;
                case FloatingTextOut ft:
                    if (Enum.TryParse<FloatingTextStyle>(ft.Style, out var style))
                    {
                        Send(new CreateFloatingTextMessage
                        {
                            point = new aag.Natives.Lib.Primitives.Point(ft.X, ft.Z), sourcePoint = new aag.Natives.Lib.Primitives.Point(ft.SourceX, ft.SourceZ),
                            message = ft.Text, presetStyle = style,
                        }, ft.Connection);
                    }
                    break;
                case ModeToldOut t:
                    // A friend's client hears it over Steam; this computer's, as an event.
                    if (Lobby?.Relay.TellMember(t.Connection, t.Message, t.Data) != true) { ModeTold?.Invoke(t.Message, t.Data); }
                    break;
                case BootOut b:
                    Info($"LOCAL turning away client {b.Connection}");
                    _server.Boot(b.Connection);
                    break;
            }
        }
        _routedTo = null;
        SendKeyframes(keyframes);
        if (_match?.State == MatchState.Closed) { Stop(); }
    }

    // The keyframe types the host sends (the client's ReceiveServerMessages reads them by number).
    private const byte FacingKeyframe = 1;
    private const byte LifeKeyframe = 5;
    private const byte MaxLifeKeyframe = 6;
    private const byte ManaKeyframe = 8;
    private const byte MaxManaKeyframe = 9;
    private const byte AnimationKeyframe = 12;
    private const byte AttackTargetKeyframe = 13;
    private const byte SpeedKeyframe = 11;
    private const byte FlagsKeyframe = 18;
    private const byte BuffsKeyframe = 20;
    private const byte BuffStacksKeyframe = 36;
    private const byte BonusDamageKeyframe = 14;
    private const byte AttackRateKeyframe = 17;
    private const byte ModelScaleKeyframe = 28;
    private const byte PositionVelocityKeyframe = 24;
    private const int KeyframesPerBatch = 22;
    private int _messageNumber;
    private int _batchNumber;

    private (UnitKeyframeMessage Keyframe, ushort Connection)? Keyframe(object o) => o switch
    {
        MoveOut mv => (new UnitKeyframeMessage(mv.Unit, PositionVelocityKeyframe, mv.Tick,
            new PositionVelocity(new aag.Natives.Lib.Primitives.Point(mv.X, mv.Z), new Velocity(mv.VelocityX, mv.VelocityZ), ++_messageNumber)), mv.Connection),
        FacingOut fa => (new UnitKeyframeMessage(fa.Unit, FacingKeyframe, fa.Tick, new AngleValue(fa.Degrees)), fa.Connection),
        SpeedOut sp => (new UnitKeyframeMessage(sp.Unit, SpeedKeyframe, sp.Tick, new MoveSpeed(sp.MoveSpeed)), sp.Connection),
        UnitBuffsOut bu => (new UnitKeyframeMessage(bu.Unit, BuffsKeyframe, bu.Tick, CountedStacks.Listed(bu.Buffs).Select(MapApi.SerializeBuffType).ToArray()), bu.Connection),
        UnitFlagsOut fl => (new UnitKeyframeMessage(fl.Unit, FlagsKeyframe, fl.Tick, Flags(fl)), fl.Connection),
        LifeOut li => (new UnitKeyframeMessage(li.Unit, LifeKeyframe, li.Tick, li.Life), li.Connection),
        MaxLifeOut ml => (new UnitKeyframeMessage(ml.Unit, MaxLifeKeyframe, ml.Tick, ml.MaxLife), ml.Connection),
        ManaOut mn => (new UnitKeyframeMessage(mn.Unit, ManaKeyframe, mn.Tick, mn.Mana), mn.Connection),
        MaxManaOut mm => (new UnitKeyframeMessage(mm.Unit, MaxManaKeyframe, mm.Tick, mm.MaxMana), mm.Connection),
        UnitValueOut uv => (new UnitKeyframeMessage(uv.Unit, uv.Value switch
        {
            UnitValue.BonusDamage => BonusDamageKeyframe,
            UnitValue.AttackRate => AttackRateKeyframe,
            _ => ModelScaleKeyframe,
        }, uv.Tick, uv.Amount), uv.Connection),
        AttackTargetOut at => (new UnitKeyframeMessage(at.Unit, AttackTargetKeyframe, at.Tick, at.Target), at.Connection),
        AnimationOut an when Enum.TryParse<AnimationType>(an.Animation, out var animation) =>
            (new UnitKeyframeMessage(an.Unit, AnimationKeyframe, an.Tick, animation), an.Connection),
        _ => null,
    };

    // A counted buff is listed once, its stacks in a keyframe of their own.
    private readonly CountedStacks _counted = new();
    private readonly SyncedScales _syncedScales = new();

    private IEnumerable<UnitKeyframeMessage> StackCounts(UnitBuffsOut bu) =>
        _counted.Next(bu.Unit, bu.Buffs).Select(c => new UnitKeyframeMessage(bu.Unit, BuffStacksKeyframe, bu.Tick,
            new[] { MapApi.SerializeBuffType(c.Buff), Convert.ToUInt16(Math.Min(c.Stacks, ushort.MaxValue)) })).ToList();

    private TargetFilter Flags(UnitFlagsOut f)
    {
        var own = _map?.Unit(f.UnitType).Flags ?? Array.Empty<string>();
        return WithUnnamed(MapApi.GetTargetFilter(own.Concat(f.Flags).Except(f.Without).Distinct().ToArray()), f.Hidden, f.Uncontrollable);
    }

    // The arcade modes as the game's settings hold them: the client skips the legion choice for
    // the modes that roll for everyone, and No Saving holds the send choice, by these.
    private static CustomGameModes GameModes(ArcadeModes modes) =>
        Enum.ToObject(typeof(CustomGameModes), Convert.ToInt32(modes)) is CustomGameModes game ? game : CustomGameModes.unset;

    private static TargetFilter Created(TargetFilter named) =>
        Enum.ToObject(typeof(TargetFilter), CreatedFlags.Of(Convert.ToInt64(named))) is TargetFilter created ? created : named;

    // The flags no map name stands for, on top of the named ones.
    private static TargetFilter WithUnnamed(TargetFilter named, bool hidden, bool uncontrollable) =>
        named | (hidden ? TargetFilter.Hidden : TargetFilter.None) | (uncontrollable ? TargetFilter.Uncontrollable : TargetFilter.None);

    // The clients the output being sent goes to; null outside a batch of the match's outputs.
    private IReadOnlyList<ushort>? _routedTo;

    // An output's own connection, which every output of the match names.
    private static ushort ConnectionOfOutput(object o) => o is IOutput output ? output.Connection : Convert.ToUInt16(0);

    // The clients an output of the match reaches; outside a match (a recording played), its own connection.
    private IReadOnlyList<ushort> RecipientsOf(object o, ushort connection) => _match?.Recipients(o) ?? new[] { connection };

    // Each client's keyframes, in batches the size the game's own server sends.
    private void SendKeyframes(List<(UnitKeyframeMessage Keyframe, IReadOnlyList<ushort> To)> keyframes)
    {
        if (_server == null || keyframes.Count == 0) { return; }
        foreach (var (connection, mine) in KeyframeRoutes.PerClient(keyframes))
        {
            for (var from = 0; from < mine.Count; from += KeyframesPerBatch)
            {
                var batch = new UnitKeyframesBatchMessage();
                try
                {
                    var w = _server.CreateWriter(batch);
                    var part = mine.Skip(from).Take(KeyframesPerBatch).ToList();
                    w.Write(part.Count);
                    foreach (var k in part) { w.Write(k); }
                    w.Write(++_batchNumber);
                    _server.SendMessage(batch.Tag, batch.Subject, w, connection);
                }
                catch (Exception e)
                {
                    _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not send keyframes: {e.Message}");
                }
            }
        }
        keyframes.Clear();
    }

    // The game's steering inspector (SyncInspector) for one unit: its pins, the goal and waypoint
    // lines, and the steer's terms in the property panel.
    private SyncInspectorMessage Inspector(InspectorOut o)
    {
        static aag.Natives.Lib.Primitives.Point P((float X, float Z)? p) => p is { } v ? new aag.Natives.Lib.Primitives.Point(v.X, v.Z) : aag.Natives.Lib.Primitives.Point.Zero;
        static Velocity V((float X, float Z) v) => new(v.X, v.Z);
        return new SyncInspectorMessage
        {
            tick = o.Tick, unit = o.Unit, unitType = o.UnitType,
            currentPosition = new aag.Natives.Lib.Primitives.Point(o.X, o.Z), currentVelocity = new Velocity(o.VelocityX, o.VelocityZ),
            goal = P(o.Goal), waypoint = P(o.Waypoint),
            unitFlags = Convert.ToInt32(WithUnnamed(MapApi.GetTargetFilter((_map?.Unit(o.UnitType).Flags ?? Array.Empty<string>()).Concat(o.Flags).Distinct().ToArray()), o.Hidden, o.Uncontrollable)),
            currentOrderString = o.State, facing = new AngleValue(o.Facing),
            orderNames = o.Waypoints.Select(_ => "waypoint").ToArray(), orderGoals = o.Waypoints.Select(w => P(w)).ToArray(),
            customValue = o.Patience, customPoint = aag.Natives.Lib.Primitives.Point.Zero,
            currentlyAcquiredTarget = o.Target, patience = o.Patience,
            nearbyTargets = Array.Empty<short>(), nearbyUnits = o.Near.ToArray(),
            sumVelocity = V(o.Terms.Sum), seekVelocity = V(o.Terms.Seek), separationVelocity = V(o.Terms.Separation),
            cohesionVelocity = V(o.Terms.Cohesion), alignVelocity = V(o.Terms.Align),
            avoidWallsVelocity = Velocity.Zero, spreadVelocity = Velocity.Zero, avoidVelocity = Velocity.Zero,
            shadow1Velocity = Velocity.Zero, shadow2Velocity = Velocity.Zero,
            attackMoveDestination = aag.Natives.Lib.Primitives.Point.Zero,
        };
    }

    // A power score tab row; the client fills in the name and the avatar (HudPlayerStackrank).
    private static aag.Natives.Lib.ViewObjects.PlayerStackrankProperties StackrankRowOf(StackrankRow r) => new()
    {
        key = r.Slot, number = r.Slot, playerNameHtml = "", guildAbbreviation = "", image = "", score = r.Score, percent = r.Percent,
        color = r.Ally ? "#4fc959" : "#b12225", leakRatioFirstNumber = r.LeakFirst, leakRatioSecondNumber = r.LeakSecond, shutdownBounty = r.ShutdownBounty,
    };

    // The end screen: every player's row, each wave's builds and the graphs, from what the match
    // recorded wave by wave (BackendApi.SendPostGameStats); nothing a backend would add.
    private static PostGameStatsMessage PostGame(GameOverOut o)
    {
        var rows = o.Rows.Count > 0 ? o.Rows : new[] { new EndRow(o.Slot, true, o.PlayFabId, o.Name, "", "", "", o.Value, o.Workers, o.Income, o.TotalMythium, o.Leaks) };
        var fought = o.Waves.Where(w => w.Number > 0).ToList();
        var humanWest = rows.FirstOrDefault(r => r.Slot == o.Slot)?.West ?? true;
        EndPlayerWave? At(EndWave? w, int slot) => w?.Players.FirstOrDefault(p => p.Slot == slot);
        aag.Natives.Lib.ViewObjects.PostGameStatsRowProperties Row(EndRow r)
        {
            var leaked = new float[22];
            foreach (var w in fought.Where(w => w.Number < leaked.Length)) { leaked[w.Number] = At(w, r.Slot)?.LeakedPercent ?? 0f; }
            var (playstyle, playstyleIcon) = Playstyle(r);
            // The power score of the last wave played out (PostGameStats).
            var scored = o.Waves.LastOrDefault(w => w.Number == o.Wave - 1) ?? o.Waves.LastOrDefault();
            return new aag.Natives.Lib.ViewObjects.PostGameStatsRowProperties
            {
                key = r.Slot, number = r.Slot, playFabId = r.PlayFabId, name = r.Name, displayName = r.Name, image = Avatar(r.PlayFabId), value = r.Value,
                leaks = r.Leaks, leakPercentValue = fought.Count == 0 ? 0f : leaked.Sum() / fought.Count, leaksPercentValueByWave = leaked,
                leaksCaughtByWave = new float[22], leaksCaught = fought.Count == 0 ? 0f : r.LeaksCaught / fought.Count, workers = r.Workers, income = r.Income,
                totalMythium = r.TotalMythium, leakRatioFirstNumber = r.LeakRatioFirst, leakRatioSecondNumber = r.LeakRatioSecond, mvpScore = r.MvpScore,
                mvpTooltips = r.MvpTooltips.ToList(), pressureApplied = r.PressureApplied,
                totalMythiumReceived = o.Waves.Sum(w => At(w, r.Slot)?.MythiumReceived ?? 0),
                netWorth = At(o.Waves.LastOrDefault(), r.Slot)?.NetWorth ?? r.Value, powerScore = At(scored, r.Slot)?.PowerScore ?? 0,
                spell = r.Spell, spellIcon = r.Spell.Length == 0 ? "" : SpellIcon(r.Spell), playstyle = playstyle, playstyleIcon = playstyleIcon,
                countryCode = "", countryName = "", guildAbbreviation = "",
            };
        }
        var build = new PostGameBuildData { players = rows.Select(r => Convert.ToUInt16(r.Slot)).ToList() };
        foreach (var w in fought)
        {
            build.builds.Add(new PostGameBuildWaveData
            {
                number = w.Number, leftKingPercentHp = w.LeftKingLife, rightKingPercentHp = w.RightKingLife,
                leftKingUpgradeCount = w.WestKingUpgrades, rightKingUpgradeCount = w.EastKingUpgrades,
                playerBuilds = w.Players.Select(p => new PostGameBuildFighterData
                {
                    player = Convert.ToUInt16(p.Slot), workers = p.Workers, workersThisWave = p.WorkersThisWave, value = p.Value, income = p.Income,
                    netWorth = p.NetWorth, percentLeakedThisWave = p.LeakedPercent, recommendedValue = p.RecommendedValue,
                    shiftedGold = p.Gold, shiftedMythium = p.Mythium, spellX = -1f, spellY = -1f, championX = -1f, championY = -1f,
                    rolls = p.Rolls.Select(MapApi.SerializeUnitType).ToList(), mercenariesReceived = p.MercenariesReceived.ToList(),
                    fighters = p.Fighters.Select(f => new aag.Natives.Lib.ViewObjects.FighterPosition
                    {
                        t = MapApi.SerializeUnitType(f.UnitType), x = f.X, y = f.Z,
                    }).ToList(),
                }).ToList(),
            });
        }
        // The players' series run from wave 1, the teams' from the start (wave 0).
        var graph = new aag.Natives.Lib.ViewObjects.PostGameGraphsProperties { waveCount = fought.Count };
        foreach (var r in rows)
        {
            var mine = fought.Select(w => At(w, r.Slot) ?? new EndPlayerWave(r.Slot)).ToList();
            graph.players.Add(new aag.Natives.Lib.ViewObjects.PostGameGraphsPlayerProperties
            {
                key = r.Slot.ToString(System.Globalization.CultureInfo.InvariantCulture), name = r.Name, color = Colour(r.Slot),
                workers = mine.Select(p => Convert.ToInt32(Math.Round(p.Workers))).ToList(), netWorth = mine.Select(p => p.NetWorth).ToList(), fighterValue = mine.Select(p => p.Value).ToList(),
                incomes = mine.Select(p => p.Income).ToList(), powerScore = mine.Select(p => p.PowerScore).ToList(),
                mythiumSent = mine.Select(p => p.MythiumSent).ToList(), mythiumReceived = mine.Select(p => p.MythiumReceived).ToList(),
            });
        }
        int Team(EndWave w, bool west, Func<EndPlayerWave, int> of) =>
            w.Number == 0 ? 0 : w.Players.Where(p => rows.Any(r => r.Slot == p.Slot && r.West == west)).Sum(of);
        graph.teams.Add(new aag.Natives.Lib.ViewObjects.PostGameGraphsTeamProperties
        {
            key = "9", name = "West Team", color = Colour(9), netWorth = o.Waves.Select(w => Team(w, true, p => p.NetWorth)).ToList(),
            kingUpgrades = o.Waves.Select(w => w.WestKingUpgrades).ToList(),
        });
        graph.teams.Add(new aag.Natives.Lib.ViewObjects.PostGameGraphsTeamProperties
        {
            key = "10", name = "East Team", color = Colour(10), netWorth = o.Waves.Select(w => Team(w, false, p => p.NetWorth)).ToList(),
            kingUpgrades = o.Waves.Select(w => w.EastKingUpgrades).ToList(),
        });
        graph.goldAdvantage = o.Waves.Select(w => Team(w, true, p => p.NetWorth) - Team(w, false, p => p.NetWorth)).ToList();
        graph.powerScoreAdvantage = o.Waves.Take(Math.Max(0, o.Waves.Count - 1)).Select(w => Team(w, true, p => p.PowerScore) - Team(w, false, p => p.PowerScore)).ToList();
        // The player's side's chance each wave; the last is the result (VictoryDefeat).
        graph.winProbability = o.Waves.Select(w => humanWest ? w.WestWinPercent : 100 - w.WestWinPercent).ToList();
        if (graph.winProbability.Count > 0) { graph.winProbability[graph.winProbability.Count - 1] = o.Won ? 100 : 0; }
        var westWon = o.Won == humanWest;
        return new PostGameStatsMessage
        {
            localPlayer = Convert.ToUInt16(o.Slot), queueType = QueueType.Custom,
            postGameResult = westWon ? PostGameResult.LeftTeamWon : PostGameResult.RightTeamWon, gameResult = o.Won ? GameResult.Won : GameResult.Lost,
            wave = o.Wave, gameTimeSeconds = o.Seconds, openingUnitType = o.Opening, dateTimeUtcTicks = DateTime.UtcNow.Ticks, gameId = "",
            leftTeamRows = rows.Where(r => r.West).Select(Row).ToList(), rightTeamRows = rows.Where(r => !r.West).Select(Row).ToList(),
            buildData = build, graphData = graph, missionId = "", missionStarNumber = -1,
        };
    }

    // A row's playstyle as the end screen names it: the Mastermind's playstyle, or the legion (PostGameStats).
    private static (string Id, string Icon) Playstyle(EndRow r)
    {
        var id = r.Playstyle.Length > 0 && Enum.TryParse<MastermindVariant>(r.Playstyle, out var variant)
            ? "mastermind_variant_" + Convert.ToInt32(variant).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : r.Legion.Replace("_builder_unit_id", "_legion_id");
        return (id, Constants.Legion_Type_Icons.TryGetValue(id, out var icon) ? icon : r.Image);
    }

    // A player's avatar as the client has it cached; a bot's is the default one.
    private static string Avatar(string playFabId)
    {
        var avatar = playFabId.StartsWith("_", StringComparison.Ordinal) ? "" : PlayFabApi.StringCache.GetLastValue(playFabId, "Avatar");
        return "hud/img/" + (string.IsNullOrEmpty(avatar) ? "icons/DefaultAvatar.png" : avatar);
    }

    private static string SpellIcon(string spell)
    {
        string icon = MapApi.Get("powerups", spell, "iconpath");
        return icon ?? "";
    }

    private static string Colour(int player) => Snapshot.PlayerProperties[player].Color.Hex;

    private void SendMissile(MissileOut m)
    {
        if (_server == null) { return; }
        var batch = new AutoAttackMissileBatchMessage();
        try
        {
            var w = _server.CreateWriter(batch);
            w.Write(1);
            w.Write(new AutoAttackMissileMessage(m.Tick, m.Arrival, m.Caster, m.Target));
            foreach (var c in _routedTo ?? new[] { m.Connection }) { _server.SendMessage(batch.Tag, batch.Subject, w, c); }
        }
        catch (Exception ex)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not send a missile: {ex.Message}");
        }
    }

    // A spell's bolt as the client draws it: from the caster (no launch point), or bounced off a
    // unit (ChainHeal's launch point: 3, that unit, 0); it strikes at once.
    private void SendUnitEffect(UnitEffectOut e)
    {
        if (_server == null) { return; }
        var batch = new UnitSpecialEffectBatchMessage();
        try
        {
            var w = _server.CreateWriter(batch);
            w.Write(1);
            // A slot names its attachment point after "slot" (MapApi.GetAttachmentPoint); none is the origin.
            var point = e.Slot.StartsWith("slot", StringComparison.Ordinal) && Enum.TryParse<AttachmentPoint>(e.Slot.Substring(4), true, out var p) ? p : AttachmentPoint.Origin;
            w.Write(new aag.Natives.Lib.Primitives.UnitSpecialEffectMessage(MapApi.SerializeEffectType(e.Effect), e.Unit, point));
            foreach (var c in _routedTo ?? new[] { e.Connection }) { _server.SendMessage(batch.Tag, batch.Subject, w, c); }
        }
        catch (Exception ex)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not send effect {e.Effect} on a unit: {ex.Message}");
        }
    }

    private void SendAbilityMissile(AbilityMissileOut m)
    {
        if (_server == null) { return; }
        var batch = new AbilityMissileBatchMessage();
        try
        {
            var w = _server.CreateWriter(batch);
            w.Write(1);
            var launch = m.FromChest ? new UnityEngine.Vector3(2f, 2f, 2f) : m.FromUnit >= 0 ? new UnityEngine.Vector3(3f, m.FromUnit, 0f)
                : m.Launch is { } p ? new UnityEngine.Vector3(p.X, 0f, p.Z) : UnityEngine.Vector3.zero;
            w.Write(new aag.Natives.Lib.Primitives.AbilityMissileMessage(m.Tick, m.Arrival, m.Caster, m.Target, launch, m.Ability, m.Projectile));
            foreach (var c in _routedTo ?? new[] { m.Connection }) { _server.SendMessage(batch.Tag, batch.Subject, w, c); }
        }
        catch (Exception ex)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not send an ability's missile: {ex.Message}");
        }
    }

    private void SendSpellMissile(SpellHitOut h)
    {
        if (_server == null || h.Ability.Length == 0) { return; }
        var batch = new AbilityMissileBatchMessage();
        try
        {
            var w = _server.CreateWriter(batch);
            w.Write(1);
            var launch = h.First ? UnityEngine.Vector3.zero : new UnityEngine.Vector3(3f, h.From, 0f);
            w.Write(new aag.Natives.Lib.Primitives.AbilityMissileMessage(h.Tick, h.Tick, h.Caster, h.Target, launch, h.Ability, h.Projectile));
            foreach (var c in _routedTo ?? new[] { h.Connection }) { _server.SendMessage(batch.Tag, batch.Subject, w, c); }
        }
        catch (Exception ex)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not send a spell's bolt: {ex.Message}");
        }
    }

    private void SendEffect(EffectOut e)
    {
        if (_server == null) { return; }
        var batch = new SpecialEffectBatchMessage();
        try
        {
            var w = _server.CreateWriter(batch);
            w.Write(1);
            w.Write(new SpecialEffectMessage(MapApi.SerializeEffectType(e.Effect), new aag.Natives.Lib.Primitives.Point(e.X, e.Z)));
            foreach (var c in _routedTo ?? new[] { e.Connection }) { _server.SendMessage(batch.Tag, batch.Subject, w, c); }
        }
        catch (Exception ex)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not send effect {e.Effect}: {ex.Message}");
            return;
        }
        Info($"LOCAL out effect {e.Effect} at {e.X:0.0},{e.Z:0.0}");
    }

    private void Send(GenericMessage message, ushort connection, bool quiet = false)
    {
        if (_server == null) { return; }
        FillNullStrings(message);
        try
        {
            var writer = _server.CreateWriter(message);
            message.SerializePayload(ref writer);
            foreach (var c in _routedTo ?? new[] { connection })
            {
                _server.SendMessage(message.Tag, message.Subject, writer, c);
                _sent++;
            }
        }
        catch (Exception e)
        {
            // One message that cannot be written must not hold back the rest of its batch.
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not send {message.GetType().Name}: {e.Message}");
            return;
        }
        if (!quiet) { Info($"LOCAL out {message.GetType().Name} to {connection}"); }
    }

    // The game's writer refuses a null string; an empty one reads the same to the client.
    private void FillNullStrings(GenericMessage message)
    {
        foreach (var field in message.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (field.FieldType == typeof(string) && field.GetValue(message) == null)
            {
                field.SetValue(message, "");
                Info($"LOCAL {message.GetType().Name}.{field.Name} was null; sent empty");
            }
        }
    }

    // One unit in a ForceSyncUnitBatch, field by field in the order the client reads it
    // (ReadForceSyncUnit): the game's own writer reads server tables this process does not have.
    // Stats come from the map's unit table in the install.
    private void SendUnit(UnitOut u)
    {
        if (_server == null || _map == null) { return; }
        var batch = new ForceSyncUnitBatchMessage();
        try
        {
            var w = _server.CreateWriter(batch);
            var at = new aag.Natives.Lib.Primitives.Point(u.X, u.Z);
            var stats = _map.Unit(u.UnitType);
            var owner = Convert.ToUInt16(u.Owner);
            w.Write(u.Tick);
            w.Write(1);                                   // one unit in the batch
            w.Write(u.Tick);
            w.Write(u.Unit);
            w.Write(u.IsNew);
            w.Write(at);
            w.Write(new Velocity(u.VelocityX, u.VelocityZ));
            w.Write(new AngleValue(u.Facing));
            w.Write(MapApi.SerializeUnitType(u.UnitType));
            w.Write(owner);
            w.Write(Convert.ToUInt16(u.Color));
            w.Write(u.Life ?? stats.Life);
            w.Write(0f);
            w.Write(u.MaxLife ?? stats.Life);
            w.Write(u.Mana ?? stats.Mana);
            w.Write(0f);
            w.Write(stats.Mana);
            w.Write(new MoveSpeed(stats.MoveSpeed));
            w.Write(0);
            w.Write(0f);
            w.Write(0f);
            w.Write(0f);
            w.Write(0f);
            w.Write(0);
            w.Write(NoUnit);                              // attack target
            w.Write(Array.Empty<short>());                // targeted by
            w.Write(WithUnnamed(Created(MapApi.GetTargetFilter(stats.Flags.Concat(u.Flags).Distinct().ToArray())), u.Hidden, u.Uncontrollable));
            w.Write(u.Abilities.Select(MapApi.SerializeAbilityType).ToArray());   // extra abilities: a fighter's card
            w.Write(CountedStacks.Synced(u.Buffs).Select(MapApi.SerializeBuffType).ToArray());   // extra buffs, one per stack
            w.Write(string.Join(",", u.Buildings));       // buildings built: the build bar
            w.Write(string.Join(",", u.Trained));         // units trained: a town's worker button
            w.Write(0f);
            w.Write(Array.Empty<string>());               // training queue
            w.Write(string.Join(",", u.Sold));            // units sold: the barracks' mercenaries
            w.Write(u.Stock.ToArray());                   // how many of each are left
            w.Write(u.Stock.Select(_ => 0f).ToArray());
            w.Write(u.ModelScale);                        // against the type's own scale
            w.Write(u.Tower);                             // the tower a fighter fights for
            w.Write(NoUnit);                              // summoner tower unit
            w.Write(default(AttackRange));
            w.Write(new aag.Natives.Lib.Primitives.Point(u.CreationX, u.CreationZ));   // creation position
            w.Write(u.Value);                             // total unit value
            w.Write(0);
            foreach (var c in _routedTo ?? new[] { u.Connection }) { _server.SendMessage(batch.Tag, batch.Subject, w, c); }
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not send unit {u.Unit} ({u.UnitType}): {e.Message}");
            return;
        }
        if (u.Buffs.Count > 0 || u.Unit == _match?.Builder)          // the builder and sudden death units
        {
            Info($"LOCAL out unit {u.Unit} {u.UnitType} at {u.X:0.0},{u.Z:0.0} moving {u.VelocityX:0.00},{u.VelocityZ:0.00} to {u.Connection}");
        }
    }

    private const short NoUnit = -1;

    // A localized text as the game sends it: its id and the values it fills in.
    private static string Apex(string apexId, IReadOnlyList<string> args) => ApexText.Of(apexId, args);


    // The map the client loads, in the install the game runs from.
    private static string MapPath(string map) => Path.Combine(UnityEngine.Application.streamingAssetsPath, "Maps", map + ".zip");

    // A player joined: the game's client reads their inventory, as it does for the loading screen.
    // Skins and monuments already sent without it go out again once it is in.
    private void AskCosmetics(string playFabId)
    {
        var match = _match;
        if (match == null || playFabId.Length == 0) { return; }
        Cosmetics.WhenKnown(playFabId, () => _main.Enqueue(() =>
        {
            if (_match == match) { Apply(match.CosmeticsKnown(playFabId)); }
        }));
    }

    // Each player's equipped cards come from their inventory, as the client holds it.
    private RefreshMonumentsMessage MonumentsMessage(MonumentsOut mo)
    {
        // The inventory names cards; the client shows each card's unit, from the map's units.
        var slots = new Dictionary<string, IReadOnlyList<int>>();
        foreach (var card in Cosmetics.MonumentSlots(mo.PlayFabId))
        {
            if (_map != null && _map.Cards.TryGetValue(card.Key, out var unit)) { slots[unit] = card.Value; }
        }
        var monuments = Monuments.Build(slots, mo.Flags, mo.Set);
        Info("LOCAL monuments: " + string.Join(", ", monuments.Skip(1).Select(m => m.UnitType.Length == 0 ? "-" : m.UnitType + " " + m.Pedestal)));
        return new RefreshMonumentsMessage
        {
            player = Convert.ToUInt16(mo.Slot),
            monuments = monuments.Select(m => new MonumentInfo { unit = m.Unit, unitType = m.UnitType, pedestalType = m.Pedestal }).ToList(),
        };
    }

    // Each player resource has its own timeline message.
    private static GenericMessage StatMessage(StatOut s)
    {
        var player = Convert.ToUInt16(s.Slot);
        return s.Stat switch
        {
            PlayerStat.Gold => new UpdatePlayerGoldTimelineMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.Mythium => new UpdatePlayerMythiumTimelineMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.TotalMythium => new UpdatePlayerTotalMythiumTimelineMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.FoodUsed => new UpdatePlayerFoodUsedTimelineMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.FoodCap => new UpdatePlayerFoodCapTimelineMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.Value => new UpdatePlayerValueTimelineMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.Workers => new UpdatePlayerWorkersTimelineMessage { tick = s.Tick, player = player, value = s.Amount },
            PlayerStat.Income => new UpdatePlayerIncomeTimelineMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.ExtraRecommendedValue => new UpdatePlayerExtraRecommendedValueMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.TotalGoldFromEnemyLeaks => new UpdatePlayerTotalGoldFromEnemyLeaksMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.TotalEnemyTeamGoldFromYourLeaks => new UpdatePlayerTotalEnemyTeamGoldFromYourLeaksMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.TotalGoldFromCatchingLeaks => new UpdatePlayerTotalGoldFromCatchingLeaksMessage { tick = s.Tick, player = player, value = s.Value },
            PlayerStat.TotalGoldLostToLeaks => new UpdatePlayerTotalGoldLostToLeaksMessage { tick = s.Tick, player = player, value = s.Value },
            _ => new UpdatePlayerTotalGoldFromIncomeMessage { tick = s.Tick, player = player, value = s.Value },
        };
    }

    // The playable map but the excluded regions, as the map rules build it (VisibilityShape.CreateOrReturnCached).
    private static aag.Natives.Lib.Misc.VisibilityShape Shape(IReadOnlyList<RegionInfo> excluded) =>
        aag.Natives.Lib.Misc.VisibilityShape.CreateOrReturnCached(MapApi.GetPlayableMapArea(),
            excluded.Select(r => new Rectangle(new Point(r.MinX, r.MinZ), new Point(r.MaxX, r.MaxZ))).ToList());

    private static ForceSyncPlayerMessage PlayerState(PlayerStateOut p) => new()
    {
        tick = p.Tick, player = Convert.ToUInt16(p.Slot), name = p.Name, controller = p.PlayFabId, image = "",
        gold = p.Gold, mythium = p.Mythium, foodUsed = 0, foodCap = p.FoodCap, income = p.Income, workers = p.Workers,
        value = 0, isConnected = true, defenderPlayer = 0, attackerPlayer = 0, powerupChoices = new List<string>(),
        powerupSelected = "", rolls = new List<string>(), legionUnitType = "", partyMembers = new List<string>(),
    };

    private static GameServerWelcomeMessage Welcome(WelcomeOut w)
    {
        var ids = new List<string>(w.SlotIds).ToArray();
        var names = new string[ids.Length];
        var avatars = new string[ids.Length];
        var totalXps = new int[ids.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            names[i] = "";
            avatars[i] = "";
        }
        // Each player's name, avatar and experience, as the game shows them: a recording of the game keeps them.
        foreach (var seat in w.Seats.Where(s => s.Slot >= 0 && s.Slot < ids.Length))
        {
            names[seat.Slot] = seat.Name;
            avatars[seat.Slot] = PlayFabApi.StringCache.GetLastValue(seat.PlayFabId, "Avatar") ?? "";
            totalXps[seat.Slot] = PlayFabApi.TotalXpCache.TryGetValue(seat.PlayFabId, out var xp) ? xp : 0;
        }
        // The client refuses a match whose players leave out its own account: each team lists its
        // human seats, and a team without one lists a closed slot.
        Team TeamOf(bool west)
        {
            var players = w.Seats.Where(s => s.Slot <= SlotOption.LastWestSlot == west).OrderBy(s => s.Slot)
                .Select(s => MatchedPlayer.Create(s.PlayFabId, s.Name)).ToList();
            return new Team(new Party(players.Count == 0 ? new List<MatchedPlayer> { MatchedPlayer.Create(WelcomeOut.Closed) } : players));
        }
        return new GameServerWelcomeMessage
        {
            connectionId = w.Connection,
            matchInfo = new Match(TeamOf(true), TeamOf(false), QueueType.Custom),
            GameStartTime = w.StartedUtc.Ticks,
            GameVersionString = "ProLeak local server",
            hostname = "127.0.0.1",
            tcpPort = w.TcpPort,
            udpPort = w.UdpPort,
            slotIds = ids,
            displayNames = names,
            totalXps = totalXps,
            ratings = new float[ids.Length],
            avatars = avatars,
            profileModifiers = new LoadingScreenProfileModifier[ids.Length],
            isReconnect = false,
            isSpectate = false,
            hexGameId = w.GameId,
            debugInfo = "",
            buildId = w.BuildId,
            serverId = w.GameId,
            startedTicks = w.StartedUtc.Ticks,
            missionId = "",
            incomeBonuses = new int[Constants.Max_Connected_Players],
        };
    }

    private static ushort FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = (probe.LocalEndpoint as IPEndPoint)?.Port ?? 0;
        probe.Stop();
        return Convert.ToUInt16(port);
    }

    private void Info(string message) => _log.Log(LogHub.CoreSource, LogLevel.Info, message);

    /// <summary>
    /// The client members the host needs that the stripped references do not expose: the client's
    /// <c>Multiplayer.Z.Connect</c>, <c>PlayFabApi.ToPortList</c> and DarkRift 1's server close.
    /// Null when this game version lacks them.
    /// </summary>
    private static class Client
    {
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                                         BindingFlags.Instance | BindingFlags.FlattenHierarchy;

        public static readonly Action<string, ushort>? Connect = MakeConnect();
        public static readonly Action? CloseServer = MakeClose();

        /// <summary>The host the client's game connection last aimed at.</summary>
        public static string? LastHostname()
        {
            var multiplayer = Multiplayer();
            return multiplayer == null ? null : Surface.Property(multiplayer.GetType(), "local-server.multiplayer.last-hostname")?.GetValue(multiplayer) as string;
        }

        private static object? Multiplayer() =>
            GameSurface.Property("local-server.multiplayer.z")?.GetValue(null);

        private static Action<string, ushort>? MakeConnect()
        {
            var connect = GameSurface.Method("local-server.multiplayer.connect");
            var toPorts = GameSurface.Method("local-server.playfab.to-port-list");
            if (connect == null || toPorts == null) { return null; }
            return (host, port) =>
            {
                var ports = toPorts.Invoke(null, new object[] { Convert.ToInt32(port), Convert.ToInt32(port) });
                connect.Invoke(Multiplayer(), new[] { host, ports, LegionTD2ServerType.GameServer });
            };
        }

        private static Action? MakeClose()
        {
            var close = GameSurface.Method("local-server.server.close");
            if (close == null) { return null; }
            return () => close.Invoke(null, new object[] { false });
        }
    }

    /// <summary>True when the client's current game server is this running host.</summary>
    public static bool ServesTheClient() => Active?.Serves(Client.LastHostname()) == true;
}
