using System;
using ProLeak.Core.Drift;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Assets.Api;
using ProLeak.Core.Logging;
using ProLeak.Core.Net;
using ProLeak.Core.Recording;
using ProLeak.Core.Text;
using ProLeak.Server;
using ProLeak.Server.Data;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// Playback of a recording through the local host, watched as a spectator: the recorded server's
/// messages go to the client at their recorded times, as their recorded bytes, the welcome
/// rewritten for the watcher; the client's messages only move playback past its loading steps.
/// </summary>
internal sealed partial class LocalHost
{
    private const string WelcomeName = "GameServerWelcomeMessage";
    private const string TicketName = "AuthenticateSessionTicketMessage";
    private const string TimeSyncedName = "ClientTimeSyncedGameLoadMessage";
    private static readonly string[] LoadingSteps = { "DoneLoadingGameMessage", "FinishedLoadingScreenMessage", TimeSyncedName };

    private sealed class Watching
    {
        public Watching(string path, DemoHeader header, DemoPlayer player)
        {
            Path = path;
            Header = header;
            Player = player;
        }

        public string Path { get; }
        public DemoHeader Header { get; }
        public DemoPlayer Player { get; }
        public IReadOnlyList<RecordedRank> Ranks { get; set; } = Array.Empty<RecordedRank>();
        // How it was started, to start it again further back.
        public string GameVersion { get; set; } = "";
        public bool Accept { get; set; }
        // Its waves, for the timeline; each wave's picture.
        public IReadOnlyList<BoardWave> Waves { get; set; } = Array.Empty<BoardWave>();
        public IReadOnlyDictionary<int, string> WaveIcons { get; set; } = new Dictionary<int, string>();
        // Records before this tick were skipped over: their passing effects, sounds and texts are left out.
        public long SeekFloor { get; set; } = long.MinValue;
        // The round whose fight plays again and again (the bar's loop), or null.
        public int? LoopRound { get; set; }
        // The seek under way: a jump waiting for its frame, and a paused seek playing on to settle.
        public PlaybackSeek Seek { get; } = new();
        // Paused, or a paused seek still settling: as the watcher sees it.
        public bool Paused => Player.Paused || (Seek.Holding && Seek.PausesAfter);
        // A jump has not landed yet: its records still going out or being read by the game, playing
        // on to its point, or its towers still being filed. Nothing else is done meanwhile, and the
        // bar shows the game's spinner.
        public bool Loading => Seek.AheadTo != null || JumpTo != null || Player.Frozen || Seek.Holding || Ui.ScoreboardRebuild.Settling;
        // The recording read for jumping in it by keyframes, once the board is planned (null for a
        // translated recording, which jumps by playing it again).
        public Recording.RewindFeed? Rewind { get; set; }
        // A keyframe jump under way: its point, and whether it was made (until then the game reads
        // what was sent before it).
        public long? JumpTo { get; set; }
        public bool JumpMade { get; set; }
        // Where the game ends (its end screen, or the recording's last record), and the round whose
        // fight is the last: looping it holds what comes from the end on.
        public long End { get; set; }
        public int? LastFightRound { get; set; }
        // A Continue shows (the game's end screen, or ProLeak's where the recording stops): no
        // jump goes back into the game from there.
        public bool Over { get; set; }
        // What a jump to each keyframe sends, once planned.
        public IReadOnlyDictionary<long, JumpPlan> Jumps { get; set; } = new Dictionary<long, JumpPlan>();
        // What the game has still to read of a jump's records, counted from when it joined.
        public ProLeak.Core.Recording.PlaybackCatchUp CatchUp { get; } = new();
        public long SentBase { get; set; }
        public long ReadBase { get; set; }
        // A keyframe jump's messages still to go to the game, a slice each frame (JumpPace), and
        // its board made again over several frames once the game has read them.
        public Queue<Action> JumpSends { get; } = new();
        public ProLeak.Core.Recording.JumpPace Pace { get; } = new();
        public bool Rebuilding { get; set; }
        // How fast a jump plays on to its point: the fastest rate the game draws smoothly at.
        public ProLeak.Core.Recording.HoldPace HoldPace { get; } = new(DemoPlayer.FastestRate);
        // When to look again, after a jump, for units the game has fighting and does not draw.
        public Queue<long> UnseenChecks { get; } = new();
        // A jump's point until the game has read what lies before it: heartbeats from before are left out.
        public long? JumpedTo { get; set; }
        // Started further back: once the clock runs, it stands at the start while what lies before goes out.
        public bool FreezeWhenTimed { get; set; }
        // Records were left for the next frame: what lies before the point is still going out.
        public bool Behind { get; set; }
        // The bar was taken away because the game left the match's views.
        public bool BarAway { get; set; }
        public bool WasLoading { get; set; }
        // The watcher's rate (a settling seek plays faster).
        public float Rate => Seek.Holding ? Seek.HeldRate : Player.Rate;
        // The timeline shows (-timeline); from the start as replay_start_timeline says.
        public bool Timeline { get; set; }
        // A replay just started: whether the interface starts hidden (null: a jump started it again, and it stays as it was).
        public bool? HideInterface { get; set; }
        // The game's clock kept from running ahead of the recording.
        public ProLeak.Core.Recording.ClockTrim Trim { get; } = new();
        public long BarSeconds { get; set; } = -1;
        // The game id this watch joins: new each time, since the client ignores a welcome for the game it joined last.
        public string GameId { get; } = Guid.NewGuid().ToString("N").Substring(0, 12);
        public ushort? Connection { get; set; }
        public IReadOnlyList<DemoRecord> Records { get; set; } = Array.Empty<DemoRecord>();
        // What the board sends later than recorded (SpectatorFeed.Held), left out where recorded.
        public HashSet<DemoRecord> Held { get; set; } = new();
        // What the recorded player was never sent (the other team's towers, sends and stats, every
        // player's opening), planned once the client has a map, and what of it is still to send.
        public System.Threading.Tasks.Task<Filled>? Board { get; set; }
        public bool BoardQueued { get; set; }
        // Every fighter each player could build or placed all game, once planned: the recorded
        // picks are shown as these.
        public IReadOnlyDictionary<int, IReadOnlyList<string>> Fighters { get; set; } = new Dictionary<int, IReadOnlyList<string>>();
        // Each player's rolls sent so far: those filled in go out after them, so they show.
        public ProLeak.Core.Recording.FillTicks Rolls { get; } = new();
        public Queue<(long Tick, object Output)> Pending { get; set; } = new();
        public long First { get; set; } = -1;
        public long Last { get; set; }
        // The last record sent and when (recorded seconds); why playback stopped, if the game failed to read one.
        public string LastFed { get; set; } = "";
        public long LastFedSeconds { get; set; }
        public string? Stopped { get; set; }
        // Shown once the recording runs out (null when it reached the end screen), and whether it was.
        public string? EndNotice { get; set; }
        public bool EndShown { get; set; }
        // Recorded messages to convert to this game's format, by their recorded tag and subject.
        public IReadOnlyDictionary<(byte Tag, ushort Subject), (MessageFormat Old, MessageFormat Live)> Translate { get; set; } =
            new Dictionary<(byte, ushort), (MessageFormat, MessageFormat)>();
    }

    private Watching? _watching;

    /// <summary>A recording is playing.</summary>
    public bool IsWatching => _watching != null;

    /// <summary>The path of the recording playing, or null.</summary>
    public string? WatchingPath => _watching?.Path;

    // Every message's name by its tag and subject, from the game's message table.
    private static readonly Dictionary<(byte, ushort), string> MessageNames = MessageTable.Embedded()
        .ToDictionary(kv => (kv.Value.Tag, kv.Value.Subject), kv => kv.Key.Substring(kv.Key.LastIndexOf('.') + 1));

    private static string RecordName(DemoRecord r) => MessageNames.TryGetValue((r.Tag, r.Subject), out var n) ? n : "";

    /// <summary>Whether a recording plays on this game, as the Mods menu shows it: <c>{kind, lines}</c>.</summary>
    public string WatchCheckJson(string path, string gameVersion)
    {
        var read = Prepared(path, gameVersion);
        if (!read.IsCompleted) { return Json.Write(new Dictionary<string, object?> { ["kind"] = "Reading", ["lines"] = new List<string>() }); }
        var (_, verdict, problem) = read.Result;
        var kind = verdict?.Kind.ToString() ?? "Refused";
        var lines = verdict?.Lines.ToList() ?? new List<string> { $"This recording cannot be replayed because {problem}." };
        if (kind != nameof(ReplayKind.Same)) { Info($"LOCAL check of {Path.GetFileName(path)}: {kind}: {string.Join(" ", lines)}"); }
        return Json.Write(new Dictionary<string, object?> { ["kind"] = kind, ["lines"] = lines });
    }

    /// <summary>
    /// Whether the recording at <paramref name="path"/> plays on this game, as the Recordings tab
    /// marks it: <c>current</c> (recorded on this game's version and files), <c>checking</c>,
    /// <c>translated</c> or <c>refused</c> (what <see cref="WatchCheckJson"/> would find).
    /// </summary>
    public string RecordingState(string path, DemoHeader header, string gameVersion)
    {
        var sameFiles = header.GameFiles.Count == 0 || header.GameFiles.All(kv => !DriftCheck.RunningFiles.TryGetValue(kv.Key, out var h) || h == kv.Value);
        if (header.GameVersion == gameVersion && sameFiles) { return "current"; }
        var info = new FileInfo(path);
        var key = $"{path}|{(info.Exists ? info.Length : -1)}|{(info.Exists ? info.LastWriteTimeUtc.Ticks : 0)}|{gameVersion}";
        _verdicts ??= new RecordingVerdicts(p => Read(p, gameVersion).Verdict?.Kind ?? ReplayKind.Refused);
        return _verdicts.Of(path, key) switch
        {
            null => "checking",
            ReplayKind.Refused => "refused",
            _ => "translated",
        };
    }

    /// <summary>
    /// Any thread. Whether the recording at <paramref name="path"/> no longer plays on this game
    /// (<c>refused</c> as <see cref="RecordingState"/> marks it, or unreadable). Reads the whole
    /// recording when it was played on another version.
    /// </summary>
    public static bool NoLongerPlays(string path, string gameVersion)
    {
        DemoHeader header;
        try { header = RecordingList.Summarise(path).Header; }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is DemoFormatException) { return true; }
        var sameFiles = header.GameFiles.Count == 0 || header.GameFiles.All(kv => !DriftCheck.RunningFiles.TryGetValue(kv.Key, out var h) || h == kv.Value);
        if (header.GameVersion == gameVersion && sameFiles) { return false; }
        return (Read(path, gameVersion).Verdict?.Kind ?? ReplayKind.Refused) == ReplayKind.Refused;
    }

    /// <summary>True once after the Recordings tab's checks found something new.</summary>
    public bool RecordingStatesChanged() => _verdicts?.ChangedNow() ?? false;

    private RecordingVerdicts? _verdicts;

    /// <summary>How hard a replay jump catches up with its point, read at each jump (<c>replay_catch_up:</c>).</summary>
    public Func<ProLeak.Core.Recording.CatchUp> ReplayCatchUp { get; set; } = () => ProLeak.Core.Recording.CatchUp.Fastest;

    /// <summary>The recording at <paramref name="path"/> has been read and checked.</summary>
    public bool WatchRead(string path, string gameVersion) => Prepared(path, gameVersion).IsCompleted;

    // A recording read and checked away from the game's frame: a long game takes longer than a
    // menu click may. Kept by path and file version; only the latest few stay in memory.
    private readonly object _readGate = new();
    private readonly List<(string Key, System.Threading.Tasks.Task<(ReadRecording? Read, ReplayVerdict? Verdict, string? Problem)> Task)> _reads = new();
    private const int ReadsKept = 2;

    private sealed class ReadRecording
    {
        public ReadRecording(DemoHeader header, List<DemoRecord> records)
        {
            Header = header;
            Records = records;
        }

        public DemoHeader Header { get; }
        public List<DemoRecord> Records { get; }
        public string? EndNotice { get; set; }
        // Each player's ratings as the recorded loading screen had them; none in an older recording.
        public IReadOnlyList<RecordedRank> Ranks { get; set; } = Array.Empty<RecordedRank>();
    }

    // What playback adds, in time order, and why the end screen could not add its part (or null).
    private sealed class Filled
    {
        public Filled(IReadOnlyList<(long Tick, object Output)> outputs, IReadOnlyDictionary<int, IReadOnlyList<string>> fighters, string? problem,
            Recording.RewindFeed? rewind, string? rewindProblem, IReadOnlyDictionary<(int Wave, int Player), IReadOnlyList<(float X, float Y, string Type)>> plans,
            long first, IReadOnlyList<long> keyframes)
        {
            Outputs = outputs;
            Fighters = fighters;
            Plans = plans;
            Problem = problem;
            Rewind = rewind;
            RewindProblem = rewindProblem;
            // Planned here, away from the frame, while the game still loads.
            Jumps = rewind == null ? new Dictionary<long, JumpPlan>() : keyframes.ToDictionary(t => t, t => rewind.Jump(first, t));
            Widest = Widest(records: null, outputs);
        }

        /// <summary>The largest entry of each board column over the whole recording, and the columns it never fills (the page leaves them out).</summary>
        public BoardWidest Widest { get; private set; }

        /// <summary>The sudden deaths the recording reaches: each plays wave 21 again.</summary>
        public int SuddenDeaths { get; private set; }

        public void Read(IReadOnlyList<DemoRecord> records)
        {
            Widest = LocalHost.Widest(records, Outputs);
            SuddenDeaths = LocalHost.SuddenDeaths(records);
        }

        public IReadOnlyList<(long Tick, object Output)> Outputs { get; }
        public IReadOnlyDictionary<int, IReadOnlyList<string>> Fighters { get; }
        /// <summary>The fighters each player of the team the recording never saw set out for each wave.</summary>
        public IReadOnlyDictionary<(int Wave, int Player), IReadOnlyList<(float X, float Y, string Type)>> Plans { get; }
        public string? Problem { get; }
        public Recording.RewindFeed? Rewind { get; }
        public string? RewindProblem { get; }
        /// <summary>What a jump to each keyframe sends, planned while the recording loads.</summary>
        public IReadOnlyDictionary<long, JumpPlan> Jumps { get; }
    }

    private System.Threading.Tasks.Task<(ReadRecording? Read, ReplayVerdict? Verdict, string? Problem)> Prepared(string path, string gameVersion)
    {
        var info = new FileInfo(path);
        var key = $"{path}|{(info.Exists ? info.Length : -1)}|{(info.Exists ? info.LastWriteTimeUtc.Ticks : 0)}|{gameVersion}";
        lock (_readGate)
        {
            var known = _reads.FirstOrDefault(r => r.Key == key);
            if (known.Task != null) { return known.Task; }
            var task = System.Threading.Tasks.Task.Run(() => Read(path, gameVersion));
            _reads.Add((key, task));
            while (_reads.Count > ReadsKept) { _reads.RemoveAt(0); }
            return task;
        }
    }

    // The recording and its check against the running game (ReplayCheck), or why it cannot be read.
    private static (ReadRecording? Read, ReplayVerdict? Verdict, string? Problem) Read(string path, string gameVersion)
    {
        try
        {
            using var reader = DemoReader.Open(File.OpenRead(path));
            var header = reader.Header;
            var records = reader.Records().ToList();
            GameStartClock.Mend(records, RecordName);
            var used = records.Where(r => r.Kind == DemoKind.Server).Select(r => (r.Tag, r.Subject)).Distinct().ToList();
            var natives = DriftCheck.Loaded("Natives");
            var verdict = ReplayCheck.Check(header, reader.Footer, used, v => SurfaceFile.Embedded($"history.{v}.json"), gameVersion,
                DriftCheck.RunningFiles, MessageFormat.LiveIn(natives),
                step => natives == null ? null : Recording.MessageTranslator.LiveReaderPrint(natives, step));
            var read = new ReadRecording(header, records)
            {
                EndNotice = PlaybackEnd.Notice(records.Where(r => r.Kind == DemoKind.Server).Select(RecordName)),
                Ranks = reader.Footer?.Ranks ?? Array.Empty<RecordedRank>(),
            };
            return (read, verdict, null);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is DemoFormatException)
        {
            return (null, null, $"the recording cannot be read: {e.Message}");
        }
        catch (Exception e)
        {
            // A check that fails refuses the recording, saying why, rather than leaving the menu waiting.
            return (null, null, $"ProLeak could not check it ({e.GetType().Name}: {e.Message})");
        }
    }

    // The players a person controls (PlaybackStart.IsPerson) in a recording, up to its first fight.
    private static HashSet<int> People(IReadOnlyList<DemoRecord> records, long? until)
    {
        var people = new HashSet<int>();
        void Seen(int player, string? controller)
        {
            if (player >= 1 && player <= 8 && PlaybackStart.IsPerson(controller)) { people.Add(player); }
        }
        foreach (var r in records.TakeWhile(r => until == null || r.Tick < until))
        {
            var payload = r.Payload ?? Array.Empty<byte>();
            switch (RecordName(r))
            {
                case nameof(SyncPlayerControllerMessage):
                    if (Recording.WireBytes.Decode(typeof(SyncPlayerControllerMessage), payload) is SyncPlayerControllerMessage sync) { Seen(sync.player, sync.controller); }
                    break;
                case nameof(UpdatePlayerControllerTimelineMessage):
                    if (Recording.WireBytes.Decode(typeof(UpdatePlayerControllerTimelineMessage), payload) is UpdatePlayerControllerTimelineMessage update) { Seen(update.player, update.value); }
                    break;
                case nameof(ForceSyncPlayerMessage):
                    if (Recording.WireBytes.Decode(typeof(ForceSyncPlayerMessage), payload) is ForceSyncPlayerMessage state) { Seen(state.player, state.controller); }
                    break;
            }
        }
        return people;
    }

    // Each player's connection as the recording shows it, up to its first fight, on the game's clock.
    private static List<PlayerConnection> Connections(IReadOnlyList<DemoRecord> records, long? until)
    {
        var connections = new List<PlayerConnection>();
        foreach (var r in records.TakeWhile(r => until == null || r.Tick < until))
        {
            var payload = r.Payload ?? Array.Empty<byte>();
            switch (RecordName(r))
            {
                case nameof(UpdatePlayerConnectedTimelineMessage):
                    if (Recording.WireBytes.Decode(typeof(UpdatePlayerConnectedTimelineMessage), payload) is UpdatePlayerConnectedTimelineMessage c)
                    {
                        connections.Add(new PlayerConnection(c.player, c.tick, c.value));
                    }
                    break;
                case nameof(ForceSyncPlayerMessage):
                    if (Recording.WireBytes.Decode(typeof(ForceSyncPlayerMessage), payload) is ForceSyncPlayerMessage p)
                    {
                        connections.Add(new PlayerConnection(p.player, p.tick, p.isConnected));
                    }
                    break;
            }
        }
        return connections;
    }

    /// <summary>Plays the recording at <paramref name="path"/> on the next frame, as a spectator. Null, or why it cannot.</summary>
    public string? Watch(string path, string gameVersion, bool accept = false)
    {
        // A replay starts as the replay settings say (a jump that starts it again keeps what the watcher chose).
        var start = ReplayStart();
        var problem = StartWatching(path, gameVersion, accept, null, timeline: start.ReplayStartTimeline, hideInterface: start.ReplayStartHideInterface);
        if (problem != null)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL will not watch {Path.GetFileName(path)}: {problem}");
            return problem;
        }
        Ui.WatchHud.ReplayStarts();
        var (overview, topDown) = ProLeak.Core.Recording.ReplayViews.Camera(start.ReplayStartView);
        if (Ui.SpectatorOverview.Set(overview) is { } refused) { Info("LOCAL replay starts out of the overview: " + refused); }
        Ui.TopDown.Set(topDown && Ui.SpectatorOverview.On);
        return null;
    }

    /// <summary>
    /// The phase the replay watched plays, from its timeline: the phase, whether it is the
    /// recording's first build phase, and whether a jump is still landing; null outside a replay or
    /// before its clock runs.
    /// </summary>
    public (ProLeak.Core.Recording.TimelineMark At, bool First, bool Loading)? ReplayAt()
    {
        if (_watching is not { } w || !w.Player.Timed || w.First < 0) { return null; }
        var marks = ProLeak.Core.Recording.PlaybackTimeline.Marks(w.Waves, w.First, w.Last);
        if (marks.Count == 0) { return null; }
        var now = w.Player.RecordedNow(NowMillis);
        var at = marks.LastOrDefault(m => m.Tick <= now) ?? marks[0];
        return (at, at == marks[0] && !at.Fight, w.Loading);
    }

    /// <summary>The settings a replay starts with (<c>replay_start_view:</c>, <c>replay_start_timeline:</c>, <c>replay_start_hide_interface:</c>), read at each replay.</summary>
    public Func<ProLeak.Core.Config.CoreConfig> ReplayStart { get; set; } = () => new ProLeak.Core.Config.CoreConfig();

    private string? StartWatching(string path, string gameVersion, bool accept, long? startAt, bool paused = false, float rate = 1f, int? loop = null,
        bool timeline = true, bool? hideInterface = null)
    {
        if (Running || Active != null || _starting) { return "a local game is already running"; }
        var watcher = ConfigApi.PlayFabId;
        if (string.IsNullOrEmpty(watcher)) { return "log in to Legion TD 2 first"; }
        var read = Prepared(path, gameVersion);
        if (!read.IsCompleted) { return "the recording is still being read"; }
        var (recording, verdict, problem) = read.Result;
        if (recording == null || verdict == null) { return problem; }
        var (header, records) = (recording.Header, recording.Records);
        if (verdict.Kind == ReplayKind.Refused) { return verdict.Lines.Last(); }
        if (verdict.Kind == ReplayKind.Translated && !accept) { return "this recording is of another game version: watch it from Mods > Recordings, which asks first"; }
        if (records.Count == 0) { return "the recording holds no game"; }
        var player = new DemoPlayer(records, RecordName, LoadingSteps, TimeSyncedName, new[] { (WelcomeName, TicketName) });
        // The intro after the game starts, while players finish connecting, passes at once, and so
        // does the first build phase until every player has joined (or 30 seconds before its fight).
        var waves = Recording.BoardFeed.Waves(records, RecordName);
        var fight = OpenBoard.Fought(waves).FirstOrDefault()?.WaveStart;
        long? begin = PlaybackStart.Countdown(records, RecordName) is { } countdown
            ? PlaybackStart.WatchFrom(countdown, fight, People(records, fight), Connections(records, fight))
            : null;
        // Started again further back: it plays from there, what comes before passing at once.
        var from = Math.Max(begin ?? long.MinValue, startAt ?? long.MinValue);
        if (from > long.MinValue) { player.StartAt = from; }
        // Started again paused, it plays on fast from there to settle, then pauses at its rate.
        if (paused || rate != 1f) { player.SetRate(paused ? DemoPlayer.FastestRate : rate, 0); }
        var connect = Client.Connect;
        if (connect == null) { return "this game version does not expose the game server connection ProLeak needs"; }
        // The recorded players are answered from the recording; without that the game would ask PlayFab for them.
        if (!Recording.PlaybackProfiles.Install(_harmony)) { return "this game version would look the recorded players up on PlayFab"; }
        Recording.PlaybackDaylight.Install(_harmony);
        _starting = true;
        var mapFile = MapPath(header.Map);
        AwayFromFrame("watch", () => WatchMap(mapFile), loaded =>
        {
            var problem = _listener == null ? Listen() : null;
            if (problem != null) { return problem; }
            var w = new Watching(path, header, player)
            {
                Translate = verdict.Translate,
                First = Math.Max(records.FirstOrDefault(r => RecordName(r) == TimeSyncedName)?.Tick ?? records[0].Tick, begin ?? long.MinValue),
                Last = records[records.Count - 1].Tick,
                Records = records,
                Held = new HashSet<DemoRecord>(HeldRecords(records).Select(i => records[i])),
                EndNotice = recording.EndNotice,
                Ranks = recording.Ranks,
                GameVersion = gameVersion,
                Accept = accept,
                Waves = waves,
                WaveIcons = (loaded.Map?.Waves ?? Array.Empty<WaveInfo>()).Where(v => v.Icon.Length > 0).GroupBy(v => v.Number)
                    .ToDictionary(g => g.Key, g => "hud/img/" + g.First().Icon),
                SeekFloor = startAt is { } back ? back - SeekQuiet : long.MinValue,
                // Once the clock runs, it stands until the game has read what came before and the
                // board is planned.
                FreezeWhenTimed = true,
                LoopRound = loop,
                Timeline = timeline,
                HideInterface = hideInterface,
                End = PlaybackEnd.EndOf(records, RecordName),
            };
            w.LastFightRound = PlaybackTimeline.LastFightRound(w.Waves, w.First, w.Last);
            if (paused) { w.Seek.Hold((from > long.MinValue ? from : w.First) + PlaybackSeek.SettleMillis, w.Last, rate, pause: true); }
            if (paused) { Recording.PlaybackAudio.Mute(); }
            if (!_settleTold)
            {
                _settleTold = true;
                Ui.ScoreboardRebuild.Settled += why => Info("LOCAL jump loaded: " + why);
            }
            _map = loaded.Map;
            if (loaded.Problem != null) { Info("LOCAL watching without filling in: " + loaded.Problem); }
            Net.NetTaps.ReceiveFailed = ClientReadFailed;
            GameIds.Remember(w.GameId);
            _watching = w;
            // The bar waits for the match; the page has a replay's HUD from now on.
            w.BarAway = true;
            HideBar(replay: true);
            Recording.PlaybackDaylight.On = true;
            _server = _listener;
            _clock = Stopwatch.StartNew();
            Active = this;
            Info($"LOCAL watching {Path.GetFileName(path)} ({header.Map}, {header.Queue})");
            _main.Enqueue(() => Join(connect, _listener!));
            return null;
        });
        return null;
    }

    // The map's units and lanes, for what is filled in; without it the recording plays as recorded.
    private static (MapData? Map, string? Problem) WatchMap(string file)
    {
        try { return File.Exists(file) ? (MapData.Load(file), null) : (null, null); }
        catch (MapDataException e) { return (null, e.Message); }
    }

    /// <summary>Pause, resume, a rate (an eighth to 8), seek (seconds in), previous or next wave, the next fight, the overview, the timeline or the floating numbers shown or hidden, autotab or the top-down view on or off, or leave. Null, or why not.</summary>
    public string? WatchControl(string op, float value)
    {
        var w = _watching;
        if (w == null) { return "no recording is playing"; }
        var now = NowMillis;
        if (w.Loading && Moves(op)) { return "the replay is still loading the point it went to"; }
        if (w.Over && Moves(op)) { return "the game is over"; }
        switch (op)
        {
            case "pause":
                // A settling seek pauses where it stands, at the watcher's rate.
                if (w.Seek.Holding) { w.Player.SetRate(w.Seek.Release(), now); }
                w.Player.Pause(now);
                SendRate(w, 0f);
                ShowBar(w);
                return null;
            case "resume":
                if (w.Seek.Holding) { w.Player.SetRate(w.Seek.Release(), now); }
                w.Player.Resume(now);
                SendRate(w, w.Player.Rate);
                ShowBar(w);
                return null;
            case "rate":
                if (value < DemoPlayer.SlowestRate || value > DemoPlayer.FastestRate) { return $"a rate is {DemoPlayer.SlowestRate} to {DemoPlayer.FastestRate}"; }
                // A settling seek keeps its pace; the rate is the one it pauses at.
                if (!w.Seek.Rate(value))
                {
                    w.Player.SetRate(value, now);
                    if (!w.Player.Paused) { SendRate(w, value); }
                }
                ShowBar(w);
                return null;
            case "seek":
                if (!w.Player.Timed) { return "the recording is still loading"; }
                var point = Math.Min(w.Last, w.First + Convert.ToInt64(Math.Round(value * 1000.0)));
                // Elsewhere than the looped round, the loop ends.
                if (PlaybackTimeline.At(w.Waves, point, w.First, w.Last)?.Round != w.LoopRound) { w.LoopRound = null; }
                return SeekTo(w, point);
            case "previous":
            case "next":
                if (!w.Player.Timed) { return "the recording is still loading"; }
                var recorded = w.Player.RecordedNow(now);
                var target = op == "next" ? PlaybackTimeline.Next(w.Waves, recorded, w.First, w.Last) : PlaybackTimeline.Previous(w.Waves, recorded, w.First, w.Last);
                w.LoopRound = null;
                return target is { } to ? SeekTo(w, to) : $"there is no {op} wave in the recording";
            case "phase":
                if (!w.Player.Timed) { return "the recording is still loading"; }
                return PlaybackTimeline.OtherPhase(w.Waves, w.Player.RecordedNow(now), w.First, w.Last) is { } phase
                    ? SeekTo(w, phase) : "the recording does not reach this wave's other phase";
            case "loop":
                if (!w.Player.Timed) { return "the recording is still loading"; }
                if (w.LoopRound != null) { w.LoopRound = null; }
                else
                {
                    var round = PlaybackTimeline.At(w.Waves, w.Player.RecordedNow(now), w.First, w.Last)?.Round;
                    if (round is not { } looped || PlaybackTimeline.Fight(w.Waves, looped, w.First, w.Last) == null) { return "the recording does not reach this wave's fight"; }
                    w.LoopRound = looped;
                }
                ShowBar(w);
                return null;
            case "leave":
                _restart = null;
                Stop();
                return null;
            case "timeline":
                w.Timeline = !w.Timeline;
                ShowBar(w);
                return null;
            case "numbers":
                Ui.SpectatorFloats.Floats.Toggle();
                return null;
            case "autotab":
                Ui.WatchHud.AutoTab = !Ui.WatchHud.AutoTab;
                Ui.WatchHud.Changed();
                return null;
            case "autoview":
                Ui.WatchHud.ToggleAutoView();
                return null;
            case "orthographic":
                Ui.TopDown.Set(!Ui.TopDown.On);
                return null;
            case "perspective":
                Ui.TopDown.Set(false);
                return null;
            case "cameras":
                if (!ProLeak.Core.Ui.PaneTuning.Shared.Ask(Ui.WatchHud.DevMode())) { return "the camera tool needs developer mode (dev: true in proleak.yml)"; }
                Ui.WatchHud.Changed();
                return null;
            case "overview":
                var refused = Ui.SpectatorOverview.Set(value >= 0.5f);
                ShowBar(w);
                return refused;
            default:
                return $"unknown control {op}";
        }
    }

    // The controls that move playback or its clock: none while a jump loads.
    private static bool Moves(string op) => op is "pause" or "resume" or "rate" or "seek" or "previous" or "next" or "phase" or "loop";

    // A jump goes to the keyframe at or before the point (the start of its phase, a second into a
    // build phase), either way (KeyframeJump); a point in a build phase's first second lands at its
    // keyframe (PlaybackTimeline.Landing): once the game has read what was sent before it, the game is cut back to the
    // clock sync and sent the state at the keyframe, and once it has read that, its board is made
    // again from its own state there (ClientBoard). The recorded clock stands meanwhile, and the
    // game's with it; then the game plays on, muted and at the fastest rate, up to the point
    // (paused, at least a little past the keyframe, to settle), and pauses or plays on there.
    // Without the recording read for keyframes, a point ahead plays every record between at once,
    // and a point back starts the recording again.
    private string? SeekTo(Watching w, long target)
    {
        var now = NowMillis;
        var at = w.Player.RecordedNow(now);
        target = Math.Max(w.First, Math.Min(w.Last, target));
        if (w.Rewind != null) { target = PlaybackTimeline.Landing(w.Waves, target, w.First, w.Last); }
        if (Math.Abs(target - at) < SeekSlack) { return null; }
        var paused = w.Paused;
        Recording.JumpQuiet.Set(true);
        if (KeyframesRefused(w) is not { } refused)
        {
            var keyframe = PlaybackTimeline.KeyframeBefore(w.Waves, target, w.First, w.Last) ?? target;
            Recording.PlaybackAudio.Mute();
            w.Player.Freeze(now);
            (w.JumpTo, w.JumpMade) = (keyframe, false);
            w.Seek.TakeAhead();
            Hold(w, keyframe, target, paused, now);
            SendRate(w, w.Player.Rate);
            ShowBar(w);
            return null;
        }
        if (target < at)
        {
            Info($"LOCAL going back to {Math.Max(0, target - w.First) / 1000}s starts the recording again: {refused}");
            Restart(w, target);
            return null;
        }
        // The jump makes no sound; paused, it plays on to settle once the game has read it all.
        Recording.PlaybackAudio.Mute();
        if (!w.Player.Seek(target, now))
        {
            Recording.PlaybackAudio.Unmute();
            return "the recording cannot go there yet";
        }
        w.SeekFloor = target - SeekQuiet;
        w.Seek.Ahead(target);
        Hold(w, target, target, paused, now);
        SendRate(w, w.Player.Rate);
        ShowBar(w);
        return null;
    }

    // Why the game cannot jump by keyframes, or null.
    private static string? KeyframesRefused(Watching w)
    {
        if (w.Rewind == null) { return w.BoardQueued ? "the recording could not be read for it" : "the recording is still being read"; }
        return Recording.ClientRewind.Missing() is { } missing ? $"this game version lacks {missing}" : null;
    }

    // Makes a keyframe jump to the point, once the game has read what was sent before it: the
    // game cut back to the clock sync, then sent the state at the point, as planned while the
    // recording loaded.
    private string? JumpNow(Watching w, long target, ushort connection)
    {
        var feed = w.Rewind!;
        var now = NowMillis;
        var plan = w.Jumps.TryGetValue(target, out var planned) ? planned : feed.Jump(w.First, target);
        if (w.Player.Position < plan.SettledCut) { return "the recording has not reached the start of the game yet"; }
        if (!w.Player.JumpTo(target, plan.SettledTarget, now)) { return "the point lies before the recording's start"; }
        // The recorded game's rate there (a fight plays faster than a build phase), whatever played before.
        w.Player.SetRecordedRate(PlaybackRewind.RecordedRate(feed.Rates, plan.SettledTarget), now);
        Recording.ClientBoard.Note();
        Recording.ClientRewind.To(w.First);
        w.Rolls.Cut(w.First);
        aag.Natives.Snapshot.SetAllTime(target);
        // As a heartbeat from there would: once the game's clock runs again, it runs on until the
        // next one comes. A heartbeat sent before the jump would set the clock back: this one
        // comes after it.
        aag.Natives.Snapshot.ExpirationTime = target + HeartbeatGrace;
        Send(Recording.PlaybackJump.Landing(target), connection);
        Ui.ScreenPanes.Shared.Cut();
        // The models are taken away, then the point's units and states go out, a slice each frame
        // (SendJumpSlice), in this order.
        w.JumpSends.Clear();
        w.Pace.Begin();
        foreach (var step in Recording.ClientBoard.Clear()) { w.JumpSends.Enqueue(step); }
        foreach (var unit in plan.Hide) { w.JumpSends.Enqueue(() => Send(new ForceHideUnitMessage { tick = target, unit = unit }, connection)); }
        var sync = new ForceSyncUnitBatchMessage();
        foreach (var e in plan.Send.Where(e => e.Kind != UnitEventKind.Keyframe)) { w.JumpSends.Enqueue(() => SendRaw(sync.Tag, sync.Subject, feed.Resync(e), connection)); }
        var keys = new UnitKeyframesBatchMessage();
        foreach (var batch in feed.Keyframes(plan.Send.Where(e => e.Kind == UnitEventKind.Keyframe))) { w.JumpSends.Enqueue(() => SendRaw(keys.Tag, keys.Subject, batch, connection)); }
        foreach (var m in plan.State) { w.JumpSends.Enqueue(() => SendState(w, feed, feed.Items[m], connection)); }
        // What the fill adds: its stats up to the point again, the rest on the recorded clock.
        if (w.Board is { IsCompleted: true, IsFaulted: false } board)
        {
            Apply(board.Result.Outputs.Where(o => o.Tick <= target && !(o.Output is Recording.BoardMessage)).Select(o => Stamped(w, o.Output)).ToList());
            w.Pending = new Queue<(long, object)>(board.Result.Outputs.Where(o => o.Tick > target));
        }
        w.SeekFloor = target - SeekQuiet;
        w.JumpedTo = target;
        w.EndShown = false;
        Info($"LOCAL jumped to {Math.Max(0, target - w.First) / 1000}s ({(planned != null ? "planned" : "planned now")}): {plan.Hide.Count} units hidden, "
            + $"{plan.Send.Count} syncs and keyframes and {plan.State.Count} states");
        return null;
    }

    // A state message sent again, as playback sends it; the sends panel without its popup and sound.
    private void SendState(Watching w, Recording.RewindFeed feed, Recording.FeedItem item, ushort connection)
    {
        var payload = feed.Payload(item);
        if (item.Name == nameof(UpdatePlayerRollsTimelineMessage)) { payload = WholeGameFighters(w, payload); }
        else if (item.Name == nameof(ForceSyncPlayerMessage)) { payload = WholeGameFightersSynced(w, payload); }
        else if (item.Name == nameof(RefreshMercenariesReceivedMessage)
                 && Recording.WireBytes.Decode(typeof(RefreshMercenariesReceivedMessage), payload) is RefreshMercenariesReceivedMessage sends)
        {
            sends.hideNotifications = true;
            payload = Recording.WireBytes.Encode(sends);
        }
        var (tag, subject) = feed.Address(item);
        SendRaw(tag, subject, payload, connection);
    }

    // A jump that lands on its keyframe plays on from there, sound off and at the fastest rate the
    // game draws smoothly at (HoldPace, as hard as ReplayCatchUp says), up to its point
    // (PlaybackSeek.Until), then pauses or plays on at the watcher's rate. The bar shows the
    // watcher's rate meanwhile.
    private void Hold(Watching w, long keyframe, long target, bool paused, long now)
    {
        if (PlaybackSeek.Until(keyframe, target, paused) is not { } until) { return; }
        w.Seek.Hold(until, w.Last, w.Rate, paused);
        w.HoldPace.Begin(now, ReplayCatchUp());
        w.Player.SetRate(w.HoldPace.Rate, now);
        w.Player.Resume(now);
    }

    // Each frame of a hold playing on to its point: slower while the game's frames run long,
    // faster again while they run short.
    private void PaceHold(Watching w)
    {
        if (!w.Seek.Holding || w.Player.Frozen || w.Player.Paused) { return; }
        var frame = UnityEngine.Time.unscaledDeltaTime * 1000.0;
        if (!w.HoldPace.Next(frame, NowMillis)) { return; }
        w.Player.SetRate(w.HoldPace.Rate, NowMillis);
        SendRate(w, w.Player.Rate);
        Info($"LOCAL jump plays on at {w.HoldPace.Rate}x (frames of {frame:0} ms)");
    }

    private void Restart(Watching w, long target)
    {
        _restart = (w.Path, w.GameVersion, w.Accept, Math.Max(w.First, target), w.Paused, w.Rate, w.LoopRound, w.Timeline);
        _restartClock = Stopwatch.StartNew();
        Stop();
    }

    // Messages sent to the watching game and read by it since it joined.
    private long SentSince(Watching w) => _sent - w.SentBase;
    private static long ReadSince(Watching w) => Net.NetTaps.Received - w.ReadBase;

    // Each frame of a jump: once nothing is left for the next frame (and what the board fills in
    // is planned and sent), the recorded clock stands until the game has read every message sent
    // up to then; then it runs again from the point.
    private void CatchUp(Watching w)
    {
        if (!w.Player.Frozen || w.Behind || (w.Board != null && !w.BoardQueued) || w.JumpSends.Count > 0) { return; }
        var now = NowMillis;
        if (!w.Rebuilding)
        {
            w.CatchUp.Wait(SentSince(w), ReadSince(w), now);
            if (w.CatchUp.Tick(ReadSince(w), now)) { return; }
            if (w.CatchUp.GaveUp) { Info($"LOCAL jump: the game read {ReadSince(w)} of {SentSince(w)} messages, then nothing for {PlaybackCatchUp.StallMillis / 1000}s; playing on"); }
        }
        // A keyframe jump: the game holds the state at the point; its board is made again from it,
        // a share of the units each frame.
        if (w.JumpTo is { } point)
        {
            w.Rebuilding = true;
            if (!Recording.ClientBoard.Rebuild(point, RebuildMillisPerFrame, out var rebuilt)) { return; }
            w.Rebuilding = false;
            var (made, kept, away, failed) = rebuilt;
            Info($"LOCAL board made again at {Math.Max(0, point - w.First) / 1000}s: {made} units" + (kept > 0 ? $" ({kept} kept)" : "") + $", {away} away"
                + (failed > 0 ? $", {failed} could not be made" : ""));
            w.JumpTo = null;
            w.UnseenChecks.Clear();
            foreach (var after in UnseenAfterMillis) { w.UnseenChecks.Enqueue(now + after); }
        }
        w.Player.Thaw(now);
        w.JumpedTo = null;
        // The game has the board at the point: the panes cut to it and the towers are filed again.
        Ui.ScreenPanes.Shared.Cut();
        Ui.ScoreboardRebuild.Begin();
        SendRate(w, w.Paused && !w.Seek.Holding ? 0f : w.Player.Rate);
        if (!w.Seek.Holding) { Recording.PlaybackAudio.UnmuteAt(now + SoundBackAfterMillis); }
        ShowBar(w);
    }

    // A slice of a keyframe jump's messages goes to the game each frame, as many as JumpPace
    // allows after the last frame's length.
    private void SendJumpSlice(Watching w)
    {
        if (w.JumpSends.Count == 0) { return; }
        var slice = w.Pace.Next(UnityEngine.Time.unscaledDeltaTime * 1000.0);
        for (var i = 0; i < slice && w.JumpSends.Count > 0; i++) { w.JumpSends.Dequeue()(); }
    }

    // How long making the board again may take in one frame.
    private const double RebuildMillisPerFrame = 8;

    // After a jump, when the board is looked over for units the game has fighting and does not draw.
    private static readonly long[] UnseenAfterMillis = { 2000, 10000 };
    // The most such units one look names: a team's towers.
    private const int UnseenNamed = 40;

    private void LookForUnseen(Watching w, long now)
    {
        if (w.UnseenChecks.Count == 0 || now < w.UnseenChecks.Peek() || w.Player.Frozen) { return; }
        var after = UnseenAfterMillis[UnseenAfterMillis.Length - w.UnseenChecks.Count];
        w.UnseenChecks.Dequeue();
        var unseen = Recording.ClientBoard.Unseen(UnseenNamed);
        if (unseen.Count > 0) { Info($"LOCAL unseen units {after / 1000}s after a jump: " + string.Join("; ", unseen)); }
    }

    // How far past a heartbeat the game's clock runs before it waits for the next (as the game sets it).
    private const long HeartbeatGrace = 1100;
    // Closer than this, a seek leaves playback where it is.
    private const long SeekSlack = 500;
    // What was skipped over this long before the seek's point keeps its passing effects out.
    private const long SeekQuiet = 1500;
    // Records sent in one frame while catching up: a long seek is spread over frames (a paused one is not).
    private const int MostPerFrame = 3000;
    // After a paused seek, the sound comes back this long after the game paused again.
    private const long SoundBackAfterMillis = 1000;

    private (string Path, string GameVersion, bool Accept, long At, bool Paused, float Rate, int? Loop, bool Timeline)? _restart;
    // Messages sent to a watching game, to know when it has read a jump's records.
    private long _sent;
    // How a jump finished loading is logged (told once per host).
    private bool _settleTold;
    private Stopwatch _restartClock = new();

    // Each frame: a recording started again further back, once the game is back in its menus
    // (as it is after the last replay left), paused and at the speed it was.
    private void RestartIfDue()
    {
        if (_restart is not { } r || Active != null || _starting) { return; }
        var step = PlaybackRestart.Next(Assets.Api.HudApi.CurrentView, _restartClock.ElapsedMilliseconds);
        if (step == PlaybackRestart.Step.Wait) { return; }
        _restart = null;
        var problem = step == PlaybackRestart.Step.GiveUp ? "the game did not get back to its menus"
            : StartWatching(r.Path, r.GameVersion, r.Accept, r.At, r.Paused, r.Rate, r.Loop, r.Timeline);
        if (problem == null) { return; }
        Recording.PlaybackAudio.Unmute();
        _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL could not go back in {Path.GetFileName(r.Path)}: {problem}");
        Failed?.Invoke(problem);
    }

    /// <summary>The playback's state as JSON, or null when none plays.</summary>
    public string? WatchStatusJson()
    {
        var w = _watching;
        if (w == null) { return null; }
        var at = Math.Max(0, w.Player.RecordedNow(NowMillis) - w.First);
        return Json.Write(new Dictionary<string, object?>
        {
            ["file"] = Path.GetFileName(w.Path), ["map"] = w.Header.Map, ["queue"] = w.Header.Queue,
            ["rate"] = w.Rate, ["paused"] = w.Paused, ["waiting"] = w.Player.WaitingFor,
            ["seconds"] = at / 1000, ["length"] = Math.Max(0, w.Last - w.First) / 1000, ["finished"] = w.Player.Finished,
            ["stopped"] = w.Stopped,
        });
    }

    // The game failed to read what it was sent: playback pauses, saying what and when; leaving stays possible.
    private void ClientReadFailed(Exception e)
    {
        _main.Enqueue(() =>
        {
            var w = _watching;
            if (w == null || w.Stopped != null) { return; }
            w.Stopped = $"the game could not read {w.LastFed} at {w.LastFedSeconds / 60}:{w.LastFedSeconds % 60:00}";
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL playback stopped: {w.Stopped}: {e.GetBaseException()}");
            WatchControl("pause", 0f);
        });
    }

    private long NowMillis => _clock.ElapsedMilliseconds;

    // How long the game's loading screen waits for the board and keyframes to be planned.
    private const long BoardWaitMillis = 60000;

    // The board (what is filled in) and the keyframes, planned away from the frame, once.
    private void StartBoard(Watching w, ushort connection)
    {
        if (w.Board != null) { return; }
        var (records, slot, mapName, map, translated) = (w.Records, w.Header.Slot, w.Header.Map, _map, w.Translate.Count > 0);
        var (first, keyframes) = (w.First, PlaybackTimeline.Keyframes(w.Waves, w.First, w.Last));
        w.Board = System.Threading.Tasks.Task.Run(() => Fill(records, slot, mapName, map, connection, translated, first, keyframes));
    }

    // A client joined: playback starts with the recorded welcome.
    private void WatchConnected(ushort connection)
    {
        var w = _watching!;
        if (w.Connection != null)
        {
            _server?.Boot(connection);
            return;
        }
        w.Connection = connection;
        (w.SentBase, w.ReadBase) = (_sent, Net.NetTaps.Received);
        // The board and the keyframes are planned while the game loads; its loading screen ends
        // (the game starting) only once they are, or a minute has passed.
        StartBoard(w, connection);
        var since = NowMillis;
        w.Player.Admits = (r, name) =>
            (name != nameof(GameStartedMessage) || w.Board is not { IsCompleted: false } || NowMillis - since >= BoardWaitMillis)
            && !PlaybackEnd.Holds(w.LoopRound, w.LastFightRound, r.Tick, w.End);
        w.Player.Start(NowMillis);
    }

    // Main thread or away from it, once the client has a map (the unit and research types the
    // recording names are the map's). The board; then the end screen's part, a nicety a recording
    // plays without.
    private static Filled Fill(IReadOnlyList<DemoRecord> records, int recordedSlot, string mapName, MapData? map, ushort connection, bool translated,
        long first, IReadOnlyList<long> keyframes)
    {
        var outputs = Recording.BoardFeed.Plan(records, RecordName).Select<Recording.BoardMessage, (long Tick, object Output)>(m => (m.Tick, m)).ToList();
        string? problem = null;
        IReadOnlyDictionary<int, IReadOnlyList<string>> fighters = new Dictionary<int, IReadOnlyList<string>>();
        IReadOnlyDictionary<(int, int), IReadOnlyList<(float, float, string)>> plans = new Dictionary<(int, int), IReadOnlyList<(float, float, string)>>();
        try
        {
            fighters = FightersUsed(records, map);
            var unseenWest = !(recordedSlot >= 1 && recordedSlot <= 4);
            plans = Plans(records, slot => slot >= 1 && slot <= 8 && (slot <= 4) == unseenWest);
            // The end screen keys its waves by number: a wave played over several rounds spans them.
            var waves = OpenBoard.ByNumber(Recording.BoardFeed.Waves(records, RecordName));
            var spending = Recording.BoardFeed.Spending(records, RecordName, waves,
                research => map != null && map.Researches.TryGetValue(research, out var r) ? r.MythiumCost : null);
            // The other team of the recorded player is filled in; the recorded player's team was sent.
            var recordedWest = recordedSlot >= 1 && recordedSlot <= 4;
            // A spectator also sees the chance of each side, which only spectators were ever sent.
            var chances = EndScreenChances(records);
            outputs.AddRange(RetroFill.Plan(EndScreenBuilds(records, spending), waves.ToDictionary(v => v.Number, v => v.BuildStart),
                slot => slot >= 1 && slot <= 8 && (slot <= 4) != recordedWest, connection, EndScreenLegions(records), chances.Count > 0 ? chances : null,
                fighters, map == null ? null : Leaks(records, waves, map, mapName, recordedWest)));
        }
        catch (Exception e) when (!(e is OutOfMemoryException))
        {
            problem = e.GetBaseException().Message;
        }
        var ordered = outputs.OrderBy(o => o.Tick).ToList();
        // Jumping reads the recording as it plays (a translated one jumps by playing it again).
        Recording.RewindFeed? rewind = null;
        string? rewindProblem = translated ? "the recording is translated to this game's messages" : null;
        if (!translated)
        {
            try
            {
                var held = new HashSet<int>(HeldRecords(records));
                rewind = Recording.RewindFeed.Build(records, ordered.Select(o => o.Output).OfType<Recording.BoardMessage>().ToList(), RecordName,
                    (tag, subject) => MessageNames.TryGetValue((tag, subject), out var n) ? n : "",
                    (i, n) => !SpectatorFeed.LeavesOut(n) && !held.Contains(i));
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                rewindProblem = e.GetBaseException().Message;
            }
        }
        var filled = new Filled(ordered, fighters, problem, rewind, rewindProblem, plans, first, rewind == null ? Array.Empty<long>() : keyframes);
        try
        {
            filled.Read(records);
        }
        catch (Exception e) when (!(e is OutOfMemoryException))
        {
            // The columns then widen as the game goes.
        }
        return filled;
    }

    private static IReadOnlyList<int> HeldRecords(IReadOnlyList<DemoRecord> records) =>
        SpectatorFeed.Held(records.Select(r => (r.Tick, r.Kind == DemoKind.Server && r.Payload != null ? RecordName(r) : "")).ToList());

    // Each player's fighters of the whole game, in the order they first fought: every fighter the
    // recording shows, then each wave's placed fighters on the end screen (a lane the recording never
    // saw), each as the fighter it was placed as (an upgrade as the fighter it upgrades from).
    private static IReadOnlyDictionary<int, IReadOnlyList<string>> FightersUsed(IReadOnlyList<DemoRecord> records, MapData? map)
    {
        var used = new Dictionary<int, List<string>>();
        void Add(int player, string type)
        {
            if (player < 1 || player > 8 || string.IsNullOrEmpty(type)) { return; }
            if (!used.TryGetValue(player, out var list)) { used[player] = list = new List<string>(); }
            var placed = Placed(type, map);
            if (!list.Contains(placed)) { list.Add(placed); }
        }
        foreach (var f in Recording.BoardFeed.Fighters(records, RecordName)) { Add(f.Owner, f.UnitType); }
        if (EndScreen(records) is { } stats)
        {
            foreach (var b in stats.buildData.builds.OrderBy(b => b.number))
            {
                foreach (var p in b.playerBuilds)
                {
                    foreach (var f in p.fighters ?? new List<aag.Natives.Lib.ViewObjects.FighterPosition>()) { Add(p.player, aag.Natives.Api.MapApi.DeserializeUnitType(f.t)); }
                }
            }
        }
        return used.ToDictionary<KeyValuePair<int, List<string>>, int, IReadOnlyList<string>>(kv => kv.Key, kv => kv.Value);
    }

    // Each wave's fighters of every player <paramref name="unseen"/> keeps, from the end screen: where
    // each stood in its lane as the wave started (map units from the lane's bottom-left corner).
    private static IReadOnlyDictionary<(int Wave, int Player), IReadOnlyList<(float X, float Y, string Type)>> Plans(IReadOnlyList<DemoRecord> records,
        Func<int, bool> unseen)
    {
        var plans = new Dictionary<(int, int), IReadOnlyList<(float, float, string)>>();
        if (EndScreen(records) is not { } stats) { return plans; }
        foreach (var b in stats.buildData.builds)
        {
            foreach (var p in b.playerBuilds.Where(p => unseen(p.player)))
            {
                plans[(b.number, p.player)] = (p.fighters ?? new List<aag.Natives.Lib.ViewObjects.FighterPosition>())
                    .Select(f => (f.x, f.y, aag.Natives.Api.MapApi.DeserializeUnitType(f.t))).ToList();
            }
        }
        return plans;
    }

    // Every player's leak gold after each wave, by the game's rules from the end screen; the other
    // team's gains add up to what the recorded team's stats say it gave (its leaks and shutdowns).
    private static IReadOnlyDictionary<int, IReadOnlyDictionary<int, LeakTotals>>? Leaks(IReadOnlyList<DemoRecord> records, IReadOnlyList<BoardWave> fought,
        MapData map, string mapName, bool recordedWest)
    {
        if (EndScreen(records) is not { } stats) { return null; }
        int Bounty(string type)
        {
            try { return map.Combat(type).Bounty; }
            catch (MapDataException) { return 0; }
        }
        bool Boss(string type)
        {
            try { return map.Combat(type).Boss; }
            catch (MapDataException) { return false; }
        }
        var rows = stats.leftTeamRows.Concat(stats.rightTeamRows).ToDictionary(r => r.number);
        var power = stats.graphData.players.ToDictionary(g => g.key, g => g.powerScore);
        var leakWaves = new List<LeakWave>();
        foreach (var b in stats.buildData.builds.OrderBy(b => b.number))
        {
            if (map.Waves.FirstOrDefault(v => v.Number == b.number) is not { } wave) { continue; }
            var creeps = wave.Amount * Bounty(wave.Unit) + (wave.SecondUnit.Length > 0 ? wave.SecondAmount * Bounty(wave.SecondUnit) : 0);
            var lanes = b.playerBuilds.Where(p => p.player >= 1 && p.player <= 8).Select(p => new LeakLane(p.player,
                (p.unitsLeaked ?? new List<string>()).Select(t => new LeakedUnit(Bounty(t), Boss(t))).ToList(), p.percentLeakedThisWave,
                rows.TryGetValue(p.player, out var row) && row.leaksCaughtByWave != null && b.number < row.leaksCaughtByWave.Length ? row.leaksCaughtByWave[b.number] : 0f,
                power.TryGetValue(p.player.ToString(System.Globalization.CultureInfo.InvariantCulture), out var scores) && b.number - 1 < scores.Count && b.number >= 1 ? scores[b.number - 1] : 0f,
                p.workers)).ToList();
            leakWaves.Add(new LeakWave(b.number, wave.Leak.Hourglass, wave.Leak.Leaker, wave.Leak.Leaker1v1, wave.BossLeakConstant, creeps, lanes));
        }
        var attackers = new Dictionary<int, int>();
        foreach (var r in records.Where(r => r.Kind == DemoKind.Server && r.Payload != null && RecordName(r) == nameof(UpdatePlayerAttackerPlayerTimelineMessage)))
        {
            if (Recording.WireBytes.Decode(typeof(UpdatePlayerAttackerPlayerTimelineMessage), r.Payload!) is UpdatePlayerAttackerPlayerTimelineMessage m) { attackers[m.player] = m.value; }
        }
        // The other team's whole gain after each wave: the recorded team's "enemy team gold from your leaks".
        var given = records.Where(r => r.Kind == DemoKind.Server && r.Payload != null && RecordName(r) == nameof(UpdatePlayerTotalEnemyTeamGoldFromYourLeaksMessage))
            .Select(r => (r.Tick, Message: Recording.WireBytes.Decode(typeof(UpdatePlayerTotalEnemyTeamGoldFromYourLeaksMessage), r.Payload!) as UpdatePlayerTotalEnemyTeamGoldFromYourLeaksMessage))
            .Where(g => g.Message != null && g.Message.player >= 1 && g.Message.player <= 8 && (g.Message.player <= 4) == recordedWest).ToList();
        var teamGained = new Dictionary<int, int>();
        var ordered = fought.OrderBy(v => v.Number).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var end = i + 1 < ordered.Count ? ordered[i + 1].BuildStart : long.MaxValue;
            var last = given.Where(g => g.Tick <= end).Select(g => g.Message!.value).DefaultIfEmpty(-1).Last();
            if (last >= 0) { teamGained[ordered[i].Number] = last; }
        }
        return RetroLeaks.Plan(leakWaves, attackers, s => s <= 4, mapName == MatchOptions.TwoVersusTwoMap, teamGained, s => s >= 1 && s <= 8 && (s <= 4) != recordedWest);
    }

    // The fighter a unit type was placed as: its upgrades followed back (upgradesfrom).
    private static string Placed(string type, MapData? map)
    {
        for (var step = 0; map != null && step < MaxUpgrades; step++)
        {
            string from;
            try { from = map.Unit(type).UpgradesFrom; }
            catch (MapDataException) { break; }
            if (from.Length == 0) { break; }
            type = from;
        }
        return type;
    }

    private const int MaxUpgrades = 8;

    // The recording's end screen, if it reached it.
    private static PostGameStatsMessage? EndScreen(IReadOnlyList<DemoRecord> records)
    {
        var end = records.LastOrDefault(r => r.Kind == DemoKind.Server && RecordName(r) == nameof(PostGameStatsMessage));
        if (end?.Payload == null) { return null; }
        return Recording.WireBytes.Decode(typeof(PostGameStatsMessage), end.Payload) as PostGameStatsMessage;
    }

    // The end screen's build data, wave by wave, as each wave started: value, workers, income,
    // gold and mythium (shiftedGold and shiftedMythium hold the player's Gold and Mythium),
    // with the mythium each player spent in that build phase.
    // The most sudden deaths the recording counts.
    private static int SuddenDeaths(IReadOnlyList<DemoRecord> records)
    {
        var most = 0;
        foreach (var r in records)
        {
            if (r.Kind != DemoKind.Server || r.Payload == null || RecordName(r) != nameof(RefreshSuddenDeathCountMessage)) { continue; }
            if (Recording.WireBytes.Decode(typeof(RefreshSuddenDeathCountMessage), r.Payload) is RefreshSuddenDeathCountMessage m) { most = Math.Max(most, m.suddenDeathCount); }
        }
        return most;
    }

    // The board's widest entries over the recording: every player stat the recording sends and
    // that playback adds (outputs), the end screen's net worths, the power scores and the rerolls.
    private static BoardWidest Widest(IReadOnlyList<DemoRecord>? records, IReadOnlyList<(long Tick, object Output)> outputs)
    {
        var widest = new BoardWidest();
        foreach (var (_, output) in outputs)
        {
            if (output is ProLeak.Server.StatOut stat) { widest.Stat(stat.Stat.ToString(), stat.Amount); }
        }
        if (records == null) { return widest; }
        var types = RuntimeMessages.Build(_ => { }).ToDictionary(m => m.Name, m => m.Type, StringComparer.Ordinal);
        object? Decode(DemoRecord r, string name) => types.TryGetValue(name, out var t) ? Recording.WireBytes.Decode(t, r.Payload!) : null;
        foreach (var r in records)
        {
            if (r.Kind != DemoKind.Server || r.Payload == null) { continue; }
            var name = RecordName(r);
            if (BoardWidest.StatOf(name) is { } statName)
            {
                if (Decode(r, name) is { } m && PublicFields.Value(m, "value") is { } v) { widest.Stat(statName, Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture)); }
            }
            else if (name == nameof(RefreshPlayerStackrankMessage))
            {
                if (Decode(r, name) is RefreshPlayerStackrankMessage ranks && ranks.stackrankProperties != null)
                {
                    foreach (var p in ranks.stackrankProperties)
                    {
                        widest.Player(p.number);
                        widest.Power(p.score, p.leakRatioFirstNumber, p.leakRatioSecondNumber, p.shutdownBounty);
                    }
                }
            }
            else if (name == "RefreshPlayerRerollsMessage" && Decode(r, name) is { } rolls && PublicFields.Value(rolls, "rerollsMax") is { } most
                && PublicFields.Value(rolls, "player") is { } rolled)
            {
                widest.Rerolls(Convert.ToInt32(rolled, System.Globalization.CultureInfo.InvariantCulture), Convert.ToInt32(most, System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (name == nameof(UpdatePlayerPowerupSelectedTimelineMessage) && Decode(r, name) is UpdatePlayerPowerupSelectedTimelineMessage chosen)
            {
                widest.Spell(chosen.value);
            }
        }
        if (EndScreen(records) is { } stats)
        {
            foreach (var p in stats.buildData.builds.SelectMany(b => b.playerBuilds)) { widest.NetWorth(p.netWorth); }
            // The end screen names the spell each player chose, the other team's too.
            foreach (var row in stats.leftTeamRows.Concat(stats.rightTeamRows)) { widest.Spell(row.spell); }
        }
        return widest;
    }

    private static IReadOnlyList<FilledWave> EndScreenBuilds(IReadOnlyList<DemoRecord> records, IReadOnlyDictionary<(int Wave, int Player), int> spending)
    {
        if (EndScreen(records) is not { } stats) { return Array.Empty<FilledWave>(); }
        return stats.buildData.builds.Select(b => new FilledWave(b.number, b.playerBuilds.Select(p => new FilledPlayer(p.player,
            p.value, p.workers, p.income, gold: p.shiftedGold, mythium: p.shiftedMythium,
            mythiumSpent: spending.TryGetValue((b.number, p.player), out var spent) ? spent : null)).ToList())).ToList();
    }

    // Each player's legion (its builder) and picture, from the end screen's rows: a Mastermind
    // playstyle (mastermind_variant_7) or a legion (forsaken_legion_id).
    private static IReadOnlyDictionary<int, (string Legion, string Image)> EndScreenLegions(IReadOnlyList<DemoRecord> records)
    {
        var legions = new Dictionary<int, (string, string)>();
        if (EndScreen(records) is not { } stats) { return legions; }
        foreach (var row in stats.leftTeamRows.Concat(stats.rightTeamRows))
        {
            var playstyle = row.playstyle ?? "";
            var builder = playstyle.StartsWith("mastermind_variant_", StringComparison.Ordinal) ? "mastermind_builder_unit_id"
                : playstyle.EndsWith("_legion_id", StringComparison.Ordinal) ? playstyle.Replace("_legion_id", "_builder_unit_id") : "";
            if (builder.Length > 0) { legions[row.number] = (builder, row.playstyleIcon ?? ""); }
        }
        return legions;
    }

    // The west's chance after each wave, from wave 0: the end screen holds it for the recorded
    // player's side, its last point the result.
    private static IReadOnlyList<int> EndScreenChances(IReadOnlyList<DemoRecord> records)
    {
        if (EndScreen(records) is not { } stats || stats.graphData?.winProbability is not { Count: > 0 } chances) { return Array.Empty<int>(); }
        var west = stats.leftTeamRows.Any(r => r.number == stats.localPlayer);
        return chances.Select(c => west ? c : 100 - c).ToList();
    }

    // A message from the watching client: only its name matters (a session ticket is never read).
    private void WatchReceived(ushort sender, byte tag, ushort subject, INetworkReader reader)
    {
        var name = MessageNames.TryGetValue((tag, subject), out var n) ? n : "";
        // A chat line may be a control: the sandbox bar's buttons send theirs as chat.
        string? chat = null;
        if (Is(tag, subject, GameChat))
        {
            var m = new SendGameChatMessage();
            m.DeserializePayload(ref reader);
            chat = m.message;
        }
        _main.Enqueue(() =>
        {
            var w = _watching;
            if (w == null || sender != w.Connection) { return; }
            w.Player.ClientSent(name, NowMillis);
            // Once the client's clock is synced the playback bar shows: it controls playback.
            if (name == TimeSyncedName)
            {
                // Started again at another speed: the game plays at it.
                if (w.Player.Rate != 1f) { SendRate(w, w.Player.Rate); }
                ShowBar(w);
            }
            if (chat != null && ProLeak.Core.Recording.PlaybackCommands.Parse(chat) is { } control) { Control(w, control.Op, control.Value); }
        });
    }

    private void Control(Watching w, string op, float value)
    {
        switch (op)
        {
            case "toggle":
                var paused = w.Paused;
                Reply(w, paused ? "resume" : "pause", WatchControl(paused ? "resume" : "pause", 0f));
                return;
            case "help":
                if (w.Connection is { } c)
                {
                    Send(new DisplayGameTextMessage
                    {
                        header = "ProLeak", duration = 12f, image = "",
                        content = "Watching a recording. Slower and Faster change the speed (0.5x to 8x), Pause and Play stop and go on. "
                            + "Quit shows once the recording has run out; Mods > Recordings > Leave quits at any time.",
                    }, c);
                }
                return;
            default:
                Reply(w, op, WatchControl(op, value));
                return;
        }
    }

    // A typed command's answer in the chat: what it did and how to undo it, or why it could not.
    private static void Reply(Watching w, string op, string? refused)
    {
        var line = refused != null ? Sentence(refused) : op switch
        {
            "pause" or "resume" => ProLeak.Core.Recording.PlaybackReplies.Line("pause", w.Paused, 0f),
            "perspective" => ProLeak.Core.Recording.PlaybackReplies.Line("orthographic", Ui.TopDown.On, 0f),
            _ => ProLeak.Core.Recording.PlaybackReplies.Line(op, op switch
            {
                "autotab" => Ui.WatchHud.AutoTab,
                "autoview" => Ui.WatchHud.AutoView.On,
                "timeline" => w.Timeline,
                "numbers" => Ui.SpectatorFloats.Floats.Shown,
                "orthographic" => Ui.TopDown.On,
                "overview" => Ui.SpectatorOverview.On,
                "cameras" => ProLeak.Core.Ui.PaneTuning.Shared.Asked,
                _ => true,
            }, w.Rate),
        };
        if (line != null) { Ui.SpectatorChat.Say(line); }
    }

    private static string Sentence(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1) + ".";

    // Each frame: the records due, as recorded; the welcome for the watcher.
    private void FeedPlayback()
    {
        var w = _watching;
        // The game left the match's view, or came back to it: first, whatever else this frame does.
        if (w != null && w.BarAway == PlaybackBar.ShowsIn(HudApi.CurrentView)) { ShowBar(w); }
        if (w?.Connection is not { } connection || _server == null) { return; }
        QueueBoard(w);
        // A keyframe jump waits for the game to read what was sent before it, then is made.
        if (w.JumpTo is { } jumpTo && !w.JumpMade)
        {
            w.CatchUp.Wait(SentSince(w), ReadSince(w), NowMillis);
            if (w.CatchUp.Tick(ReadSince(w), NowMillis)) { return; }
            string? problem;
            try { problem = JumpNow(w, jumpTo, connection); }
            catch (Exception e) when (!(e is OutOfMemoryException)) { problem = e.GetBaseException().Message; }
            if (problem != null)
            {
                Info($"LOCAL jumping starts the recording again: {problem}");
                w.JumpTo = null;
                Restart(w, jumpTo);
                return;
            }
            w.JumpMade = true;
        }
        SendJumpSlice(w);
        // What is filled in goes out on the recorded clock, once it runs, in record order among the
        // records; paused, the clock stands and what was due by then still goes (a paused seek's).
        long? recorded = w.Player.Timed ? w.Player.RecordedNow(NowMillis) : null;
        var jump = w.Seek.TakeAhead();
        if (jump is { } ahead)
        {
            // The recorded clock stands at the point until the game has read what lies before it.
            w.Player.Freeze(NowMillis);
            w.JumpedTo = ahead;
            aag.Natives.Snapshot.SetAllTime(ahead);
            SendRate(w, w.Player.Rate);
            Ui.ScreenPanes.Shared.Cut();
            // As a heartbeat from there would: once the game's clock runs again, it runs on until
            // the next one comes.
            aag.Natives.Snapshot.ExpirationTime = ahead + HeartbeatGrace;
            // A heartbeat sent before the jump may still be on its way and would set the clock
            // back: this one comes after it.
            Send(Recording.PlaybackJump.Landing(ahead), connection);
        }
        var stopped = false;
        var most = MostPerFrame;
        var due = w.Player.Due(NowMillis, most);
        var stale = new HashSet<DemoRecord>(HeartbeatFeed.Stale(due.Select(RecordName).ToList()).Select(i => due[i]));
        ProLeak.Core.Recording.FeedOrder.Send(due, r => r.Tick, w.Pending, recorded,
            r =>
            {
                if (FeedRecord(r)) { return true; }
                stopped = true;
                return false;
            },
            output =>
            {
                if (output is Recording.BoardMessage m) { SendRaw(m.Tag, m.Subject, m.Payload, connection); }
                else { Apply(new[] { Stamped(w, output) }); }
            });
        if (stopped) { return; }
        w.Behind = due.Count >= most;
        // The clock stands at the start once it runs, as after a jump, and the game's with it: run
        // on while the game reads what came before, it would come out ahead of the recording.
        if (w.FreezeWhenTimed && w.Player.Timed)
        {
            w.FreezeWhenTimed = false;
            w.Player.Freeze(NowMillis);
            SendRate(w, w.Player.Rate);
            Recording.PlaybackAudio.Mute();
        }
        CatchUp(w);
        LookForUnseen(w, NowMillis);
        ShowEnd(w, connection);
        // A hold has reached its point: the game pauses there or plays on, at the watcher's rate.
        if (w.Player.Timed && w.Seek.Settled(w.Player.RecordedNow(NowMillis), !w.Behind && !w.Player.Frozen, w.Player.Finished))
        {
            var pause = w.Seek.PausesAfter;
            w.Player.SetRate(w.Seek.Release(), NowMillis);
            if (pause) { w.Player.Pause(NowMillis); }
            SendRate(w, pause ? 0f : w.Player.Rate);
            Recording.PlaybackAudio.UnmuteAt(NowMillis + SoundBackAfterMillis);
            ShowBar(w);
        }
        PaceHold(w);
        Recording.PlaybackAudio.Tick(NowMillis);
        Loop(w);
        // Quiet while a jump loads, and only then (a seek that went nowhere ends it here).
        Recording.JumpQuiet.Set(w.Loading);
        // The jump has loaded (or began to): the bar lets its spinner go (or shows it).
        if (w.Loading != w.WasLoading)
        {
            w.WasLoading = w.Loading;
            ShowBar(w);
        }
        // Paused or settling a paused seek, motion blur would hold the smear of what jumped.
        Ui.ScreenPanes.Shared.Still = w.Paused;
        // While a jump loads, every unit placed at once, then walking at the fastest rate, would smear.
        Ui.ScreenPanes.Shared.Jumping = w.Loading;
        var seconds = Math.Max(0, w.Player.RecordedNow(NowMillis) - w.First) / 1000;
        if (w.Player.Timed && seconds != w.BarSeconds) { ShowBar(w); }

        // A record as the game takes it from a spectator's server; false once playback has ended.
        bool FeedRecord(DemoRecord r)
        {
            try
            {
                var payload = r.Payload ?? Array.Empty<byte>();
                var name = RecordName(r);
                // What the server sent the recorded player alone: a spectator would show it or fail on it.
                if (SpectatorFeed.LeavesOut(name) || w.Held.Contains(r)) { return true; }
                if (r.Tick < w.SeekFloor && SeekFeed.Passes(name)) { return true; }
                // The clock already stands at the jump's point: a heartbeat from before would set it back.
                if (w.JumpedTo is { } point && r.Tick < point && name == nameof(SyncTimeHeartbeatMessage)) { return true; }
                // A later heartbeat goes out in the same frame: this one would set the clock back.
                if (stale.Contains(r)) { return true; }
                if (name == nameof(SyncTimeHeartbeatMessage) && SetsClockBack(w, payload)) { return true; }
                if (name == WelcomeName)
                {
                    var welcome = Recording.WireBytes.Decode(typeof(GameServerWelcomeMessage), payload);
                    Recording.PlaybackProfiles.Show(Recording.PlaybackWelcome.Profiles(welcome, ConfigApi.PlayFabId, w.Ranks));
                    Recording.PlaybackWelcome.Apply(welcome, ConfigApi.PlayFabId, Port, w.GameId);
                    payload = Recording.WireBytes.Encode(welcome);
                }
                else if (name == nameof(UpdatePlayerRollsTimelineMessage))
                {
                    payload = WholeGameFighters(w, payload);
                }
                else if (name == nameof(ForceSyncPlayerMessage))
                {
                    payload = WholeGameFightersSynced(w, payload);
                }
                else if (name == nameof(MapMessage) || name == nameof(ForceSetPlayerIdMessage))
                {
                    payload = Recording.PlaybackSeat.Apply(name == nameof(MapMessage) ? typeof(MapMessage) : typeof(ForceSetPlayerIdMessage), payload);
                }
                var (tag, subject) = (r.Tag, r.Subject);
                if (w.Translate.TryGetValue((r.Tag, r.Subject), out var convert) && DriftCheck.Loaded("Natives") is { } natives)
                {
                    payload = Recording.MessageTranslator.Translate(natives, convert.Old, convert.Live, payload);
                    (tag, subject) = (convert.Live.Tag, convert.Live.Subject);
                }
                SendRaw(tag, subject, payload, connection);
                if (PlaybackEnd.IsEndScreen(name)) { w.Over = true; }
                if (name == nameof(SyncTimeHeartbeatMessage)) { Heard(w, payload); }
                // A build phase begins. The game shows a spectator the grid at the night event that
                // ends a wave; the first build phase's comes while the game still loads, before the
                // grid exists, so it shows here.
                if (name == nameof(SetWaveNumberMessage) && HudApi.CurrentView == "game") { EnvironmentApi.EnableGridOverlay(enabled: true); }
                if (PlaybackLoading.Of(name) is { } loading) { Loading?.Invoke(loading); }
                if (name == nameof(GameStartedMessage))
                {
                    WatchFromRecordedLane(w, connection);
                    Recording.PlaybackScoreboard.Ready();
                    StartBoard(w, connection);
                }
                w.LastFed = name.Length > 0 ? name : $"({r.Tag}, {r.Subject})";
                w.LastFedSeconds = Math.Max(0, r.Tick - w.First) / 1000;
                // A recorded rate (the game's own pause or speed) sets the recorded clock's pace, and the
                // client plays at the watcher's rate times it.
                if (name == nameof(RefreshPlaybackRateMessage) && Recording.WireBytes.Decode(typeof(RefreshPlaybackRateMessage), payload) is RefreshPlaybackRateMessage recorded)
                {
                    w.Player.SetRecordedRate(recorded.playbackRate, NowMillis);
                    SendRate(w, w.Player.Paused ? 0f : w.Player.Rate);
                }
            }
            catch (Exception e)
            {
                // Without its welcome the client never joins: playback ends, saying why.
                if (RecordName(r) == WelcomeName)
                {
                    var problem = $"the recording's welcome cannot be prepared for this game: {e.GetBaseException().Message}";
                    _log.Log(LogHub.CoreSource, LogLevel.Warning, "LOCAL " + problem);
                    Stop();
                    Failed?.Invoke(problem);
                    return false;
                }
                _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL playback {RecordName(r)}: {e.GetBaseException().Message}; left out");
            }
            return true;
        }
    }

    // A looped wave whose fight has run out goes back to the fight's start; one that plays before
    // the fight plays on into it. The last fight runs out where the game ends: what comes from
    // there on waits meanwhile (PlaybackEnd.Holds), so the end screen never shows. Never while a
    // seek is under way, nor once the game is over.
    private void Loop(Watching w)
    {
        if (w.LoopRound is not { } round || !w.Player.Timed || w.Loading || w.Over) { return; }
        if (PlaybackTimeline.Fight(w.Waves, round, w.First, w.Last) is not { } fight)
        {
            w.LoopRound = null;
            return;
        }
        var now = w.Player.RecordedNow(NowMillis);
        if (now < Math.Min(fight.End, w.End) && !w.Player.Finished) { return; }
        if (SeekTo(w, fight.Start) is not { } refused) { return; }
        Info($"LOCAL loop: {refused}");
        w.LoopRound = null;
        ShowBar(w);
    }

    // A recorded heartbeat the game's clock is well past (a long frame ran it on): it would set
    // the clock back, so it stays out and the clock waits for the next.
    private bool SetsClockBack(Watching w, byte[] payload)
    {
        if (!(Recording.WireBytes.Decode(typeof(SyncTimeHeartbeatMessage), payload) is SyncTimeHeartbeatMessage m) || m.forced) { return false; }
        var clock = aag.Natives.Snapshot.CurrentTime;
        if (!ClockTrim.SetsBack(m.currentTime, clock, w.Player.RecordedNow(NowMillis))) { return false; }
        Info($"LOCAL heartbeat of {m.currentTime} left out: the game's clock is {clock - m.currentTime} ms past it");
        return true;
    }

    // The game's clock as a heartbeat goes out: while it runs ahead of the recording, it runs a
    // little slower (ClockTrim), so it never stops to wait for a heartbeat.
    private void Heard(Watching w, byte[] payload)
    {
        if (Recording.WireBytes.Decode(typeof(SyncTimeHeartbeatMessage), payload) is SyncTimeHeartbeatMessage m && !m.forced)
        {
            if (w.Paused) { return; }
            if (w.Trim.Heartbeat(m.currentTime, aag.Natives.Snapshot.CurrentTime)) { SendRate(w, w.Player.Rate); }
        }
    }

    // A recorded player's picks, shown as every fighter they had all game.
    private static byte[] WholeGameFighters(Watching w, byte[] payload)
    {
        if (Recording.WireBytes.Decode(typeof(UpdatePlayerRollsTimelineMessage), payload) is not UpdatePlayerRollsTimelineMessage m) { return payload; }
        w.Rolls.Sent(m.player, m.tick);
        if (!w.Fighters.TryGetValue(m.player, out var all)) { return payload; }
        m.value = all.ToList();
        return Recording.WireBytes.Encode(m);
    }

    // A player's state as the server synced it, the recorded team's only: the game sets their
    // rolls from it as it reads it (the game's clock then, so after every rolls message), and the
    // recording's are those of the game's start, empty before the player picks.
    private static byte[] WholeGameFightersSynced(Watching w, byte[] payload)
    {
        if (Recording.WireBytes.Decode(typeof(ForceSyncPlayerMessage), payload) is not ForceSyncPlayerMessage m
            || !w.Fighters.TryGetValue(m.player, out var all)) { return payload; }
        m.rolls = all.ToList();
        return Recording.WireBytes.Encode(m);
    }

    // What is filled in, as it goes out: a player's fighters for the whole game come after their
    // rolls sent before, the recording's empty ones from before the fill was planned included, and
    // after those a synced state set on the game's clock.
    private static object Stamped(Watching w, object output)
    {
        if (output is not RollsOut r) { return output; }
        var stamped = new RollsOut(r.Connection, Math.Max(w.Rolls.After(r.Slot, r.Tick), aag.Natives.Snapshot.CurrentTime + 1), r.Slot, r.Fighters);
        w.Rolls.Sent(stamped.Slot, stamped.Tick);
        return stamped;
    }

    // What is filled in, once planned, is sent on the recorded clock; a plan that failed leaves
    // the recording as recorded.
    private void QueueBoard(Watching w)
    {
        if (w.BoardQueued || w.Board is not { IsCompleted: true } board) { return; }
        w.BoardQueued = true;
        if (board.IsFaulted)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL the other team's towers cannot be shown: {board.Exception?.GetBaseException().Message}");
            return;
        }
        if (board.Result.Problem is { } problem) { _log.Log(LogHub.CoreSource, LogLevel.Warning, $"LOCAL the end screen cannot fill in the other team: {problem}"); }
        w.Pending = new Queue<(long, object)>(board.Result.Outputs);
        w.Fighters = board.Result.Fighters;
        Ui.PlannedBuilds.Set(board.Result.Plans);
        w.Rewind = board.Result.Rewind;
        w.Jumps = board.Result.Jumps;
        if (board.Result.RewindProblem is { } rewind) { Info($"LOCAL jumping plays the recording again: {rewind}"); }
        Info($"LOCAL filled in: {board.Result.Outputs.Count} messages for the other team's towers, sends and stats");
    }

    // The recording ran out: the bar offers Quit, and without its end screen the watcher is told.
    private void ShowEnd(Watching w, ushort connection)
    {
        if (w.EndShown || !w.Player.Finished) { return; }
        w.EndShown = true;
        w.Over = true;
        ShowBar(w);
        if (w.EndNotice != null) { Send(new DisplayGameTextMessage { header = "ProLeak", duration = 60f, image = "", content = w.EndNotice }, connection); }
    }

    // A spectator's camera starts on the recorded player's lane, not at the map's foot.
    private void WatchFromRecordedLane(Watching w, ushort connection)
    {
        if (_map?.TryRegion($"Lane{w.Header.Slot}") is not { } lane) { return; }
        Send(new SetCameraPositionMessage { point = new aag.Natives.Lib.Primitives.Point(lane.CentreX, lane.CentreZ), unit = -1, locked = false, instant = true },
            connection);
    }

    /// <summary>The playback bar's state changed (JSON for the HUD): what it shows, or that it hides.</summary>
    public event Action<string>? BarChanged;

    // The bar's state: pause or play, the speed, where playback is in the recording and what the
    // timeline marks (each wave's build phase and fight, in seconds from its start).
    private void ShowBar(Watching w, bool refused = false)
    {
        // Out of the match's views (it is leaving, or loading), the bar is away.
        if (!PlaybackBar.ShowsIn(HudApi.CurrentView))
        {
            if (!w.BarAway) { HideBar(replay: true); }
            w.BarAway = true;
            return;
        }
        w.BarAway = false;
        var recorded = w.Player.RecordedNow(NowMillis);
        var seconds = Math.Max(0, recorded - w.First) / 1000;
        w.BarSeconds = seconds;
        BarChanged?.Invoke(Json.Write(new Dictionary<string, object?>
        {
            ["op"] = "playback.bar", ["id"] = "core/playback", ["show"] = true, ["refused"] = refused,
            ["paused"] = w.Paused, ["finished"] = w.Player.Finished, ["rate"] = w.Rate, ["timeline"] = w.Timeline,
            // The page names the looped fight by its wave, as the game's header names it.
            ["loop"] = w.LoopRound is { } looping ? PlaybackTimeline.Marks(w.Waves, w.First, w.Last).FirstOrDefault(m => m.Round == looping)?.Named : null, ["loading"] = w.Loading, ["over"] = w.Over,
            // Once for each replay started, by its game id: the interface hidden or shown.
            ["game"] = w.GameId, ["hide_interface"] = w.HideInterface,
            // It reached its end screen, which has the game's own Continue.
            ["ended"] = w.EndNotice == null,
            ["rates"] = PlaybackBar.Rates.Select<float, object?>(r => r).ToList(),
            ["seconds"] = seconds, ["length"] = Math.Max(0, w.Last - w.First) / 1000,
            ["marks"] = PlaybackTimeline.Marks(w.Waves, w.First, w.Last).Select<TimelineMark, object?>(m => new Dictionary<string, object?>
            {
                // The wave as the game's header names it (a sudden death counts on from 21), with the icon of the wave it plays.
                ["seconds"] = Math.Max(0, m.Tick - w.First) / 1000.0, ["wave"] = m.Named, ["fight"] = m.Fight,
                ["icon"] = w.WaveIcons.TryGetValue(m.Wave, out var icon) ? icon : null,
            }).ToList(),
            // The boards' widest entries over the whole recording, once it has been read for them.
            ["widest"] = w.Board is { IsCompleted: true, IsFaulted: false } board
                ? board.Result.Widest.Max.ToDictionary<KeyValuePair<string, double>, string, object?>(kv => kv.Key, kv => kv.Value) : null,
            // The columns the recording never fills, which the boards leave out.
            ["empty"] = w.Board is { IsCompleted: true, IsFaulted: false } read ? read.Result.Widest.Empty().Select<string, object?>(c => c).ToList() : null,
            // The sudden deaths the whole recording reaches, each a wave 21 more on the top bar.
            ["suddenDeaths"] = w.Board is { IsCompleted: true, IsFaulted: false } done ? done.Result.SuddenDeaths : null,
        }));
    }

    // The bar away; with replay, while the replay goes on (the page keeps a replay's HUD, from the
    // loading screen on, so the game's own spectator HUD never shows).
    private void HideBar(bool replay = false) =>
        BarChanged?.Invoke(Json.Write(new Dictionary<string, object?> { ["op"] = "playback.bar", ["id"] = "core/playback", ["show"] = false, ["replay"] = replay }));

    /// <summary>A control of the playback bar was used, with its value (a rate, seconds into the recording).</summary>
    public void PressPlaybackButton(string button, float value)
    {
        var w = _watching;
        if (w == null || PlaybackBar.Control(button, value) is not { } control) { return; }
        var problem = WatchControl(control.Op, control.Value);
        if (problem == null) { return; }
        Info($"LOCAL playback {button}: {problem}");
        // Said in the chat; the bar lets its spinner go.
        Reply(w, control.Op, problem);
        if (_watching == w) { ShowBar(w, refused: true); }
    }

    private void SendRate(Watching w, float rate)
    {
        // While the recorded clock stands (a jump, the start), the game's stands with it.
        if (w.Connection is { } c) { Send(new RefreshPlaybackRateMessage { playbackRate = w.Trim.Rate(rate * w.Player.RecordedRate, w.Player.Frozen) }, c); }
    }

    // A message's recorded bytes, sent as they are.
    private void SendRaw(byte tag, ushort subject, byte[] payload, ushort connection)
    {
        var writer = _server!.CreateWriter(new RefreshPlaybackRateMessage());
        if (writer.BaseWriter is not BinaryWriter binary) { throw new InvalidOperationException("the game's writer is no binary writer"); }
        binary.BaseStream.Write(payload, 0, payload.Length);
        _server.SendMessage(tag, subject, writer, connection);
        _sent++;
    }
}
