using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ProLeak.Core.Config;

public readonly struct Budget : IEquatable<Budget>
{
    public static readonly Budget Default = new(50, 10000);

    /// <summary>
    /// The least time a handler gets before it is stopped. A slow call only warns: stopped
    /// halfway, it leaves its work undone, and a slow computer alone can make it slow.
    /// </summary>
    public const int LeastStopMs = 2000;

    /// <summary>
    /// ProLeak's own budget: its menus read files on a click (the recordings list, a debug
    /// report), so its handlers are slow past a second where a plugin's are past 50 ms.
    /// </summary>
    public static readonly Budget Core = new(1000, 10000);

    public Budget(int handlerMs, int loadMs)
    {
        HandlerMs = handlerMs;
        LoadMs = loadMs;
    }

    /// <summary>A handler's call past this is slow.</summary>
    public int HandlerMs { get; }
    /// <summary>A handler's call past this hangs, and is stopped.</summary>
    public int StopMs => Math.Max(HandlerMs, LeastStopMs);
    public int LoadMs { get; }
    public bool Equals(Budget o) => HandlerMs == o.HandlerMs && LoadMs == o.LoadMs;
    public override bool Equals(object? obj) => obj is Budget b && Equals(b);
    public override int GetHashCode() => (HandlerMs, LoadMs).GetHashCode();
    public override string ToString() => $"handler {HandlerMs} ms, load {LoadMs} ms";
}

public sealed class CoreConfig
{
    // A plugin's own limits from budgets:, each unset one following the plugins' (null).
    private readonly Dictionary<string, (int? Handler, int? Load)> _budgets = new(StringComparer.Ordinal);
    private readonly List<string> _warnings = new();

    public bool Dev { get; set; }
    public string ChatPrefix { get; set; } = "!";
    public ISet<string> Disabled { get; } = new SortedSet<string>(StringComparer.Ordinal);
    public IReadOnlyList<string> Warnings => _warnings;
    /// <summary>The <c>authority:</c> key as written; see <see cref="AuthorityOverride"/>.</summary>
    public string? Authority { get; set; }
    /// <summary>The <c>releases:</c> key as written; see <see cref="ReleasesOverride"/>.</summary>
    public string? Releases { get; set; }

    /// <summary>An authority URL used instead of the official one (dev mode only; may be <c>file://</c>).</summary>
    public string? AuthorityOverride => Dev ? Authority : null;
    /// <summary>A local folder standing in for GitHub releases (dev mode only).</summary>
    public string? ReleasesOverride => Dev ? Releases : null;
    /// <summary>The <c>release_key:</c> key as written; see <see cref="ReleaseKeyOverride"/>.</summary>
    public string? ReleaseKey { get; set; }

    /// <summary>
    /// Captures every game in full detail (both sides' messages) to a file (<c>capture:</c>, the
    /// Mods menu's Record debug games); on unless turned off, in developer mode only.
    /// </summary>
    public bool Capture { get; set; } = true;

    /// <summary>True when the capture runs: asked for, in dev mode.</summary>
    public bool CaptureEnabled => Dev && Capture;
    /// <summary>Writes the game's fingerprints that differ from the build's, with their lines, at startup (<c>drift_dump:</c>); dev mode only.</summary>
    public bool DriftDump { get; set; }
    /// <summary>True when the drift dump is written: asked for, in dev mode.</summary>
    public bool DriftDumpEnabled => Dev && DriftDump;

    /// <summary>
    /// The cuts that make ProLeak's views cheaper to draw (<c>render_savings:</c>, on unless set to
    /// false): a split screen's panes render without shadows or anti-aliasing.
    /// </summary>
    public bool RenderSavings { get; set; } = true;

    /// <summary>
    /// The sends shown over each lane's cave count each kind once (<c>count_cave_sends:</c>, on
    /// unless set to false); off, the game draws an icon for each mercenary. From the next game.
    /// </summary>
    public bool CountCaveSends { get; set; } = true;

    /// <summary>
    /// ProLeak's debug controls in a game played in debug mode (<c>debug_controls:</c>, on unless
    /// set to false): the tiles and speed slider on the pause button, and the top bar's waves that
    /// show on the mouse, set, start and lock a wave. Off, the game's own debug links stay. A
    /// plugin's mode and a watched game keep them either way.
    /// </summary>
    public bool DebugControls { get; set; } = true;

    /// <summary>
    /// Purchases are free in the sandbox (<c>sandbox_refunds:</c>, on unless set to false): gold and
    /// mythium return to 10000 after each, and the mercenary send mode starts at Save.
    /// </summary>
    public bool SandboxRefunds { get; set; } = true;

    /// <summary>
    /// Ctrl's part in the HUD's tooltips is swapped (<c>detailed_tooltips:</c>, off unless set to
    /// true): they show their extended text, and their short text while Ctrl is held.
    /// </summary>
    public bool DetailedTooltips { get; set; }

    /// <summary>The settings of the top bar's waves set to false (<see cref="ProLeak.Core.Ui.WaveBarSettings"/>, each on unless listed).</summary>
    public HashSet<string> WaveBarOff { get; } = new(StringComparer.Ordinal);

    /// <summary>The game menu background's opacity a new player gets, in percent.</summary>
    public const int DefaultGameMenuOpacity = 75;

    /// <summary>
    /// How opaque the background of the menu that Escape opens in a match, and of the menus opened
    /// from it, is in percent (<c>game_menu_opacity:</c>, 0 to 100). At 100 it is the main menu's
    /// animated wallpaper, as the game draws it; below, plain black, the colour of the menus'
    /// diagonal lines, at that opacity over the match. It applies the next time a menu shows.
    /// </summary>
    public int GameMenuOpacity { get; set; } = DefaultGameMenuOpacity;

    /// <summary>
    /// The key acting as each modifier (<c>shift_key:</c>, <c>ctrl_key:</c>, <c>alt_key:</c>; see
    /// <see cref="ModifierBinds"/>), by the modifier's name; a modifier with none is absent.
    /// </summary>
    public IDictionary<string, string> ModifierKeys { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// How hard a replay jump catches up with its point (<c>replay_catch_up:</c> <c>normal</c>,
    /// <c>smooth</c>, <c>balanced</c>, <c>fast</c> or <c>fastest</c>; <c>fastest</c> unless set).
    /// </summary>
    public ProLeak.Core.Recording.CatchUp ReplayCatchUp { get; set; } = ProLeak.Core.Recording.CatchUp.Fastest;

    /// <summary>
    /// A replay jump keeps the model of each unit that is the same before and after it
    /// (<c>replay_keep_units:</c>, on unless set to false): it is moved, and only what changed
    /// about it shows. Off, every unit is made again.
    /// </summary>
    public bool ReplayKeepUnits { get; set; } = true;

    /// <summary>
    /// Autotab: in a replay's overview, every lane shows through each build phase
    /// (<c>replay_autotab:</c>, on unless set to false). <c>-autotab</c> flips it until the next replay.
    /// </summary>
    public bool ReplayAutotab { get; set; } = true;

    /// <summary>
    /// Where the fighters' icons show while autotab shows every lane (<c>replay_autotab_icons:</c>
    /// <c>over</c>, <c>alone</c> or <c>ground</c>; <c>alone</c> unless set).
    /// </summary>
    public ProLeak.Core.Recording.AutotabIcons ReplayAutotabIcons { get; set; } = ProLeak.Core.Recording.AutotabIcons.Alone;

    /// <summary>
    /// The view each replay starts in (<c>replay_start_view:</c> <c>overview</c>, <c>top_down</c>
    /// or <c>standard</c>; <c>top_down</c> unless set).
    /// </summary>
    public ProLeak.Core.Recording.ReplayStartView ReplayStartView { get; set; } = ProLeak.Core.Recording.ReplayStartView.TopDown;

    /// <summary>Each replay starts with the interface hidden (<c>replay_start_hide_interface:</c>, on unless set to false).</summary>
    public bool ReplayStartHideInterface { get; set; } = true;

    /// <summary>Each replay starts with its timeline shown (<c>replay_start_timeline:</c>, on unless set to false).</summary>
    public bool ReplayStartTimeline { get; set; } = true;

    /// <summary>
    /// The view a watched game switches to as each build phase starts (<c>replay_build_view:</c>
    /// <c>keep</c>, <c>overview</c> or <c>top_down</c>; <c>top_down</c> unless set).
    /// </summary>
    public ProLeak.Core.Recording.PhaseView ReplayBuildView { get; set; } = ProLeak.Core.Recording.PhaseView.TopDown;

    /// <summary>
    /// The view a watched game switches to as each fight starts (<c>replay_fight_view:</c>, as
    /// <see cref="ReplayBuildView"/>; <c>overview</c> unless set).
    /// </summary>
    public ProLeak.Core.Recording.PhaseView ReplayFightView { get; set; } = ProLeak.Core.Recording.PhaseView.Overview;

    /// <summary>
    /// How the overview shows a 2v2 game (<c>replay_2v2_overview:</c> <c>one_camera</c> or
    /// <c>two_cameras</c>; <c>one_camera</c> unless set).
    /// </summary>
    public ProLeak.Core.Recording.Overview2v2 ReplayOverview2v2 { get; set; } = ProLeak.Core.Recording.Overview2v2.OneCamera;

    /// <summary>
    /// What a lane's mark on the ground shows while a game is watched (<c>replay_lane_marks:</c>,
    /// <c>off</c> or any of <c>result</c>, <c>time</c>, <c>survivors</c>; all three unless set).
    /// </summary>
    public ProLeak.Core.Recording.LaneMarks ReplayLaneMarks { get; set; } =
        ProLeak.Core.Recording.LaneMarks.Result | ProLeak.Core.Recording.LaneMarks.Time | ProLeak.Core.Recording.LaneMarks.Survivors;

    /// <summary>Records every game to <c>ProLeak/recordings</c> (<c>record:</c>, on unless set to false).</summary>
    public bool Record { get; set; } = true;

    /// <summary>What a shared recording keeps of the players' names and ids (<c>share_keep:</c>).</summary>
    public ProLeak.Core.Recording.ShareKeep ShareKeep { get; set; } = ProLeak.Core.Recording.ShareKeeps.Default;

    /// <summary>Whether the leak stream listens (<c>stream:</c>).</summary>
    public bool Stream { get; set; }
    /// <summary>The leak stream's port on 127.0.0.1 (<c>stream_port:</c>).</summary>
    public int StreamPort { get; set; } = Streaming.StreamOptions.DefaultPort;
    /// <summary>The leak stream's token (<c>stream_token:</c>), kept until renewed in the Mods menu.</summary>
    public string? StreamToken { get; set; }
    /// <summary>Whether the leak stream shares the game events (<c>stream_events:</c>).</summary>
    public bool StreamEvents { get; set; } = true;
    /// <summary>Whether the leak stream shares ProLeak's log lines (<c>stream_log:</c>).</summary>
    public bool StreamLog { get; set; }
    /// <summary>Whether the leak stream shares the whole world (<c>stream_world:</c>).</summary>
    public bool StreamWorld { get; set; } = true;
    public const int DefaultStreamWorldRate = 5;
    public const int MaxStreamWorldRate = 30;
    /// <summary>How many times a second the leak stream sends the world (<c>stream_world_rate:</c>), 1 to 30.</summary>
    public int StreamWorldRate { get; set; } = DefaultStreamWorldRate;
    /// <summary>The game Elo of a local game, which some game rules read; none, no Elo rule applies.</summary>
    public int? LocalGameElo { get; set; }
    /// <summary>The map a local game plays (a zip in the game's Maps folder, without the extension); none, the one its lanes call for.</summary>
    public string? LocalMap { get; set; }
    /// <summary>Players a side in a local game (<c>local_teams: 2v2</c>), 1 to 4; none, the player alone.</summary>
    public int? LocalTeams { get; set; }
    /// <summary>Local games play as the game's sandbox (<c>local_sandbox:</c>): its grant, its hour-long first build phase and its debug commands.</summary>
    public bool LocalSandbox { get; set; }
    /// <summary>The classic special mode local games play (<c>local_special_mode: giga_mercs</c>); none, the plain rules.</summary>
    public string? LocalSpecialMode { get; set; }
    /// <summary>The arcade modes local games play (<c>local_arcade_modes: [x2, fog]</c>); none by default.</summary>
    public IList<string> LocalArcadeModes { get; } = new List<string>();
    /// <summary>Local games play the game's Gold Rush event (<c>local_gold_rush:</c>), on either map.</summary>
    public bool LocalGoldRush { get; set; }
    /// <summary>Local games play the classic rotation's Income and Chill mode (<c>local_income_and_chill:</c>).</summary>
    public bool LocalIncomeAndChill { get; set; }
    /// <summary>The experimental features local games play with (<c>local_experimental: [random_spawns, shared_luck]</c>); none by default.</summary>
    public IList<string> LocalExperimental { get; } = new List<string>();
    /// <summary>The seed every local game starts from (<c>local_seed:</c>); none, each game gets its own.</summary>
    public int? LocalSeed { get; set; }
    /// <summary>Under a local game's maphack the enemy king stays in view through the build phases (<c>local_maphack_shows_king:</c>).</summary>
    public bool LocalMaphackShowsKing { get; set; }
    /// <summary>A local game shows the full ready count before the wave starts (<c>local_show_all_ready:</c>).</summary>
    public bool LocalShowAllReady { get; set; }
    /// <summary>A local game shows the map's seasonal decorations (<c>local_seasonal:</c>).</summary>
    public bool LocalSeasonal { get; set; }
    /// <summary>The special modes a local game can play, each at the game's number for it.</summary>
    public static readonly IReadOnlyList<string> LocalSpecialModes = new[]
    {
        "super_fiesta", "ordered_chaos", "double_lock_in", "lizard_invasion", "blitz", "dual_build_duel", "giga_mercs",
        "leak_2_win", "superhero", "mini_and_wumbo", "tower_defense", "pve", "vanilla",
    };
    /// <summary>The arcade modes a local game can play.</summary>
    public static readonly IReadOnlyList<string> LocalArcadeModeNames = new[]
    {
        "x2", "no_t1s", "duel", "chaos", "all_visible", "hybrid", "prophet", "team_mercenaries", "fog", "no_saving", "extra_gold", "mastermind",
    };
    /// <summary>Each row of a wave, and its boss, comes at spots drawn at random for the whole game, the same on every lane.</summary>
    public const string RandomSpawns = "random_spawns";
    /// <summary>Every unit of a type rolls the same random effects in a wave, on every lane, all from the game's seed.</summary>
    public const string SharedLuck = "shared_luck";
    /// <summary>The player's team plays without an enemy team, and each lane's mercenaries come down the lanes of its own side.</summary>
    public const string NoEnemyTeam = "no_enemy_team";
    /// <summary>The player plays every lane of their team, with that many times one player's economy.</summary>
    public const string EveryLane = "every_lane";
    /// <summary>The experimental features a local game can play with.</summary>
    public static readonly IReadOnlyList<string> LocalExperimentalNames = new[] { RandomSpawns, SharedLuck, NoEnemyTeam, EveryLane };
    /// <summary>What a local game picks for a player still choosing (<c>random</c>, <c>forsaken</c>, <c>mastermind:greed</c>...); none, nothing.</summary>
    public string? LocalAutoPick { get; set; }
    /// <summary>What every bot of a local game picks (<c>forsaken</c>, <c>mastermind:aristocrat</c>...); none, the Mastermind with a playstyle at random.</summary>
    public string? LocalBotAutoPick { get; set; }
    /// <summary>The seconds left of wave 1's build phase when the auto pick picks.</summary>
    public int LocalAutoPickSeconds { get; set; } = DefaultAutoPickSeconds;
    public const int DefaultAutoPickSeconds = 20;
    public const int MostAutoPickSeconds = 3600;

    /// <summary>The settings a local game starts with.</summary>
    public LocalSettings LocalSettings => new(LocalGameElo, LocalMap, LocalAutoPick, LocalAutoPickSeconds, LocalTeams, LocalSandbox, LocalSpecialMode, LocalGoldRush,
        LocalIncomeAndChill, LocalBotAutoPick, LocalMaphackShowsKing, LocalShowAllReady, LocalSeasonal, LocalArcadeModes.ToList(), LocalExperimental.ToList(), LocalSeed);
    public const int MostElo = 10000;
    /// <summary>Browser origins the leak stream accepts (<c>stream_origins:</c>).</summary>
    public IList<string> StreamOrigins { get; } = new List<string>();
    /// <summary>A PEM public key trusted for ProLeak updates besides the built-in ones (dev mode only).</summary>
    public string? ReleaseKeyOverride => Dev ? ReleaseKey : null;

    public const int LeastHandlerMs = 10;
    public const int MostHandlerMs = 500;

    /// <summary>
    /// How long a plugin's handler, UI callback or timer may run before it is slow, in milliseconds
    /// (<c>plugin_handler_ms:</c>, 10 to 500); a plugin's own <c>budgets:</c> entry comes first.
    /// </summary>
    public int PluginHandlerMs { get; set; } = Budget.Default.HandlerMs;

    public Budget BudgetFor(string id)
    {
        if (id == Drift.FeatureMap.Core && !_budgets.ContainsKey(id)) { return Budget.Core; }
        var own = _budgets.TryGetValue(id, out var b) ? b : (null, null);
        return new Budget(own.Handler ?? PluginHandlerMs, own.Load ?? Budget.Default.LoadMs);
    }

    public static CoreConfig Load(string path)
    {
        var c = new CoreConfig();
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            return c;
        }
        YamlMappingNode root;
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(File.ReadAllText(path)));
            root = stream.Documents.FirstOrDefault()?.RootNode as YamlMappingNode ?? new YamlMappingNode();
        }
        catch (Exception e) when (e is YamlException || e is InvalidOperationException || e is IOException || e is UnauthorizedAccessException)
        {
            c._warnings.Add($"{path}: unreadable, using defaults ({e.Message})");
            return c;
        }
        foreach (var kv in root.Children)
        {
            var key = (kv.Key as YamlScalarNode)?.Value ?? "";
            var scalar = (kv.Value as YamlScalarNode)?.Value;
            switch (key)
            {
                case "dev":
                    if (scalar == "true" || scalar == "false") { c.Dev = scalar == "true"; }
                    else { c._warnings.Add("dev: expected true or false"); }
                    break;
                case "chat_prefix":
                    if (!string.IsNullOrEmpty(scalar) && scalar!.Length <= 3 && !scalar.Any(char.IsWhiteSpace)) { c.ChatPrefix = scalar; }
                    else { c._warnings.Add("chat_prefix: expected 1 to 3 non-space characters"); }
                    break;
                case "disabled":
                    if (kv.Value is YamlSequenceNode seq)
                    {
                        foreach (var s in seq.Children.OfType<YamlScalarNode>()) { c.Disabled.Add(s.Value ?? ""); }
                    }
                    else { c._warnings.Add("disabled: expected a list of plugin ids"); }
                    break;
                case "budgets":
                    if (kv.Value is YamlMappingNode bm)
                    {
                        foreach (var b in bm.Children) { c.ReadBudget((b.Key as YamlScalarNode)?.Value ?? "", b.Value); }
                    }
                    else { c._warnings.Add("budgets: expected a mapping"); }
                    break;
                case "capture":
                    if (scalar == "true" || scalar == "false") { c.Capture = scalar == "true"; }
                    else { c._warnings.Add("capture: expected true or false"); }
                    break;
                case "drift_dump":
                    if (scalar == "true" || scalar == "false") { c.DriftDump = scalar == "true"; }
                    else { c._warnings.Add("drift_dump: expected true or false"); }
                    break;
                case "debug_controls":
                    if (scalar == "true" || scalar == "false") { c.DebugControls = scalar == "true"; }
                    else { c._warnings.Add("debug_controls: expected true or false"); }
                    break;
                case "sandbox_refunds":
                    if (scalar == "true" || scalar == "false") { c.SandboxRefunds = scalar == "true"; }
                    else { c._warnings.Add("sandbox_refunds: expected true or false"); }
                    break;
                case "detailed_tooltips":
                    if (scalar == "true" || scalar == "false") { c.DetailedTooltips = scalar == "true"; }
                    else { c._warnings.Add("detailed_tooltips: expected true or false"); }
                    break;
                case "count_cave_sends":
                    if (scalar == "true" || scalar == "false") { c.CountCaveSends = scalar == "true"; }
                    else { c._warnings.Add("count_cave_sends: expected true or false"); }
                    break;
                case "plugin_handler_ms":
                    if (int.TryParse(scalar, NumberStyles.None, CultureInfo.InvariantCulture, out var limit) && limit >= LeastHandlerMs && limit <= MostHandlerMs)
                    {
                        c.PluginHandlerMs = limit;
                    }
                    else { c._warnings.Add($"plugin_handler_ms: expected a whole number from {LeastHandlerMs} to {MostHandlerMs}"); }
                    break;
                case "game_menu_opacity":
                    if (int.TryParse(scalar, NumberStyles.None, CultureInfo.InvariantCulture, out var opacity) && opacity <= 100) { c.GameMenuOpacity = opacity; }
                    else { c._warnings.Add("game_menu_opacity: expected a whole number from 0 to 100"); }
                    break;
                case "shift_key":
                case "ctrl_key":
                case "alt_key":
                    var modifier = key.Substring(0, key.Length - "_key".Length);
                    if (ModifierBinds.Refusal(modifier, scalar, ModifierBinds.IsKeyName) is { } refused) { c._warnings.Add($"{key}: {refused}"); }
                    else if (!string.IsNullOrEmpty(scalar)) { c.ModifierKeys[modifier] = scalar!; }
                    break;
                case "replay_catch_up":
                    if (ProLeak.Core.Recording.CatchUps.Parse(scalar) is { } catchUp) { c.ReplayCatchUp = catchUp; }
                    else { c._warnings.Add("replay_catch_up: expected normal, smooth, balanced, fast or fastest"); }
                    break;
                case "replay_keep_units":
                    if (scalar == "true" || scalar == "false") { c.ReplayKeepUnits = scalar == "true"; }
                    else { c._warnings.Add("replay_keep_units: expected true or false"); }
                    break;
                case ProLeak.Core.Recording.ReplayViews.Autotab:
                case ProLeak.Core.Recording.ReplayViews.Icons:
                case ProLeak.Core.Recording.ReplayViews.StartView:
                case ProLeak.Core.Recording.ReplayViews.StartHideInterface:
                case ProLeak.Core.Recording.ReplayViews.StartTimeline:
                case ProLeak.Core.Recording.ReplayViews.BuildView:
                case ProLeak.Core.Recording.ReplayViews.FightView:
                case ProLeak.Core.Recording.ReplayViews.Overview2v2Key:
                case ProLeak.Core.Recording.ReplayViews.LaneMarksKey:
                    if (ProLeak.Core.Recording.ReplayViews.Set(c, key, scalar) is { } wrong) { c._warnings.Add(wrong); }
                    break;
                case ProLeak.Core.Ui.WaveBarSettings.Signals:
                case ProLeak.Core.Ui.WaveBarSettings.TimerTypes:
                case ProLeak.Core.Ui.WaveBarSettings.Chart:
                case ProLeak.Core.Ui.WaveBarSettings.HoverFighter:
                    if (ProLeak.Core.Ui.WaveBarSettings.Set(c, key, scalar) is { } notSet) { c._warnings.Add(notSet); }
                    break;
                case "render_savings":
                    if (scalar == "true" || scalar == "false") { c.RenderSavings = scalar == "true"; }
                    else { c._warnings.Add("render_savings: expected true or false"); }
                    break;
                case "record":
                    if (scalar == "true" || scalar == "false") { c.Record = scalar == "true"; }
                    else { c._warnings.Add("record: expected true or false"); }
                    break;
                case "share_keep":
                    if (kv.Value is YamlSequenceNode keepNode)
                    {
                        c.ShareKeep = ProLeak.Core.Recording.ShareKeeps.Parse(
                            keepNode.Children.OfType<YamlScalarNode>().Select(n => n.Value ?? ""), out var unknownKeep);
                        foreach (var u in unknownKeep) { c._warnings.Add($"share_keep: {u} is none of " + string.Join(", ", ProLeak.Core.Recording.ShareKeeps.All.Select(a => a.Name))); }
                    }
                    else { c._warnings.Add("share_keep: expected a list"); }
                    break;
                case "stream":
                    if (scalar == "true" || scalar == "false") { c.Stream = scalar == "true"; }
                    else { c._warnings.Add("stream: expected true or false"); }
                    break;
                case "stream_port":
                    if (int.TryParse(scalar, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port >= 1024 && port <= 65535)
                    {
                        c.StreamPort = port;
                    }
                    else { c._warnings.Add("stream_port: expected a port from 1024 to 65535"); }
                    break;
                case "stream_token":
                    if (Streaming.StreamServer.ValidToken(scalar)) { c.StreamToken = scalar; }
                    else { c._warnings.Add("stream_token: expected 32 hex characters; a new token is made"); }
                    break;
                case "stream_events":
                    if (scalar == "true" || scalar == "false") { c.StreamEvents = scalar == "true"; }
                    else { c._warnings.Add("stream_events: expected true or false"); }
                    break;
                case "stream_log":
                    if (scalar == "true" || scalar == "false") { c.StreamLog = scalar == "true"; }
                    else { c._warnings.Add("stream_log: expected true or false"); }
                    break;
                case "stream_world":
                    if (scalar == "true" || scalar == "false") { c.StreamWorld = scalar == "true"; }
                    else { c._warnings.Add("stream_world: expected true or false"); }
                    break;
                case "stream_world_rate":
                    if (int.TryParse(scalar, NumberStyles.None, CultureInfo.InvariantCulture, out var rate) && rate >= 1 && rate <= MaxStreamWorldRate)
                    {
                        c.StreamWorldRate = rate;
                    }
                    else { c._warnings.Add($"stream_world_rate: expected a number from 1 to {MaxStreamWorldRate}"); }
                    break;
                case "stream_origins":
                    if (kv.Value is YamlSequenceNode origins)
                    {
                        foreach (var o in origins.Children.OfType<YamlScalarNode>()) { c.StreamOrigins.Add(o.Value ?? ""); }
                        if (origins.Children.Any(o => o is not YamlScalarNode)) { c._warnings.Add("stream_origins: only plain text origins are read"); }
                    }
                    else { c._warnings.Add("stream_origins: expected a list of origins"); }
                    break;
                case "local_teams":
                    if (scalar is { Length: 3 } t && t[1] == 'v' && t[0] == t[2] && t[0] >= '1' && t[0] <= '4') { c.LocalTeams = t[0] - '0'; }
                    else { c._warnings.Add("local_teams: expected 1v1, 2v2, 3v3 or 4v4"); }
                    break;
                case "local_sandbox":
                    if (scalar == "true" || scalar == "false") { c.LocalSandbox = scalar == "true"; }
                    else { c._warnings.Add("local_sandbox: expected true or false"); }
                    break;
                case "local_gold_rush":
                    if (scalar == "true" || scalar == "false") { c.LocalGoldRush = scalar == "true"; }
                    else { c._warnings.Add("local_gold_rush: expected true or false"); }
                    break;
                case "local_maphack_shows_king":
                    if (scalar == "true" || scalar == "false") { c.LocalMaphackShowsKing = scalar == "true"; }
                    else { c._warnings.Add("local_maphack_shows_king: expected true or false"); }
                    break;
                case "local_show_all_ready":
                    if (scalar == "true" || scalar == "false") { c.LocalShowAllReady = scalar == "true"; }
                    else { c._warnings.Add("local_show_all_ready: expected true or false"); }
                    break;
                case "local_seasonal":
                    if (scalar == "true" || scalar == "false") { c.LocalSeasonal = scalar == "true"; }
                    else { c._warnings.Add("local_seasonal: expected true or false"); }
                    break;
                case "local_income_and_chill":
                    if (scalar == "true" || scalar == "false") { c.LocalIncomeAndChill = scalar == "true"; }
                    else { c._warnings.Add("local_income_and_chill: expected true or false"); }
                    break;
                case "local_random_spawns":
                    // Read from older configs and saved as local_experimental.
                    if (scalar == "true" && !c.LocalExperimental.Contains(RandomSpawns)) { c.LocalExperimental.Add(RandomSpawns); }
                    else if (scalar is not ("true" or "false")) { c._warnings.Add("local_random_spawns: expected true or false"); }
                    break;
                case "local_experimental":
                    if (kv.Value is YamlSequenceNode features && features.Children.All(m => m is YamlScalarNode { Value: { } name } && LocalExperimentalNames.Contains(name)))
                    {
                        foreach (var m in features.Children.OfType<YamlScalarNode>())
                        {
                            if (!c.LocalExperimental.Contains(m.Value!)) { c.LocalExperimental.Add(m.Value!); }
                        }
                    }
                    else { c._warnings.Add("local_experimental: expected a list of " + string.Join(", ", LocalExperimentalNames)); }
                    break;
                case "local_seed":
                    if (int.TryParse(scalar, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seed)) { c.LocalSeed = seed; }
                    else { c._warnings.Add("local_seed: expected a whole number from -2147483648 to 2147483647"); }
                    break;
                case "local_special_mode":
                    if (scalar != null && LocalSpecialModes.Contains(scalar)) { c.LocalSpecialMode = scalar; }
                    else { c._warnings.Add("local_special_mode: expected one of " + string.Join(", ", LocalSpecialModes)); }
                    break;
                case "local_arcade_modes":
                    if (kv.Value is YamlSequenceNode arcade && arcade.Children.All(m => m is YamlScalarNode { Value: { } name } && LocalArcadeModeNames.Contains(name)))
                    {
                        foreach (var m in arcade.Children.OfType<YamlScalarNode>())
                        {
                            if (!c.LocalArcadeModes.Contains(m.Value!)) { c.LocalArcadeModes.Add(m.Value!); }
                        }
                    }
                    else { c._warnings.Add("local_arcade_modes: expected a list of " + string.Join(", ", LocalArcadeModeNames)); }
                    break;
                case "local_map":
                    if (!string.IsNullOrEmpty(scalar) && scalar!.All(ch => (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_')) { c.LocalMap = scalar; }
                    else { c._warnings.Add("local_map: expected a map name of lowercase letters, digits and underscores"); }
                    break;
                case "local_autopick":
                    if (!string.IsNullOrEmpty(scalar) && scalar!.All(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == ':')) { c.LocalAutoPick = scalar; }
                    else { c._warnings.Add("local_autopick: expected random, a legion or legion:playstyle"); }
                    break;
                case "local_bot_autopick":
                    if (!string.IsNullOrEmpty(scalar) && scalar!.All(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == ':')) { c.LocalBotAutoPick = scalar; }
                    else { c._warnings.Add("local_bot_autopick: expected random, a legion or legion:playstyle"); }
                    break;
                case "local_autopick_seconds":
                    if (int.TryParse(scalar, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds <= MostAutoPickSeconds)
                    {
                        c.LocalAutoPickSeconds = seconds;
                    }
                    else { c._warnings.Add($"local_autopick_seconds: expected a whole number from 0 to {MostAutoPickSeconds}"); }
                    break;
                case "local_game_elo":
                    if (int.TryParse(scalar, NumberStyles.None, CultureInfo.InvariantCulture, out var elo) && elo <= MostElo) { c.LocalGameElo = elo; }
                    else { c._warnings.Add($"local_game_elo: expected a whole number from 0 to {MostElo}"); }
                    break;
                case "authority":
                case "releases":
                case "release_key":
                    if (string.IsNullOrEmpty(scalar)) { c._warnings.Add($"{key}: expected a URL or a path"); }
                    else if (key == "authority") { c.Authority = scalar; }
                    else if (key == "releases") { c.Releases = scalar; }
                    else { c.ReleaseKey = scalar; }
                    break;
                default:
                    c._warnings.Add($"{key}: unknown key, ignored");
                    break;
            }
        }
        if (!c.Dev)
        {
            if (c.Authority != null) { c._warnings.Add("authority: only read in dev mode, ignored"); }
            if (c.Releases != null) { c._warnings.Add("releases: only read in dev mode, ignored"); }
            if (c.ReleaseKey != null) { c._warnings.Add("release_key: only read in dev mode, ignored"); }
        }
        return c;
    }

    private void ReadBudget(string id, YamlNode node)
    {
        int? Get(string k) =>
            node is YamlMappingNode m && m.Children.TryGetValue(new YamlScalarNode(k), out var v) &&
            int.TryParse((v as YamlScalarNode)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var i) && i > 0
                ? i : null;
        var handler = Get("handler_ms");
        var load = Get("load_ms");
        if (handler == null && load == null)
        {
            _warnings.Add($"budgets.{id}: expected handler_ms and/or load_ms as positive integers");
            return;
        }
        _budgets[id] = (handler, load);
    }

    public void Save(string path)
    {
        var root = new YamlMappingNode
        {
            { "dev", Dev ? "true" : "false" },
            { "chat_prefix", ChatPrefix },
            { "disabled", new YamlSequenceNode(Disabled.Select(d => new YamlScalarNode(d))) },
        };
        if (_budgets.Count > 0)
        {
            var bm = new YamlMappingNode();
            foreach (var kv in _budgets.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                var limits = new YamlMappingNode();
                if (kv.Value.Handler is { } handler) { limits.Add("handler_ms", handler.ToString(CultureInfo.InvariantCulture)); }
                if (kv.Value.Load is { } load) { limits.Add("load_ms", load.ToString(CultureInfo.InvariantCulture)); }
                bm.Add(kv.Key, limits);
            }
            root.Add("budgets", bm);
        }
        if (!Capture) { root.Add("capture", "false"); }
        if (DriftDump) { root.Add("drift_dump", "true"); }
        if (!Record) { root.Add("record", "false"); }
        if (!RenderSavings) { root.Add("render_savings", "false"); }
        if (!CountCaveSends) { root.Add("count_cave_sends", "false"); }
        if (!DebugControls) { root.Add("debug_controls", "false"); }
        if (!SandboxRefunds) { root.Add("sandbox_refunds", "false"); }
        if (DetailedTooltips) { root.Add("detailed_tooltips", "true"); }
        foreach (var key in ProLeak.Core.Ui.WaveBarSettings.Keys.Where(WaveBarOff.Contains)) { root.Add(key, "false"); }
        if (PluginHandlerMs != Budget.Default.HandlerMs) { root.Add("plugin_handler_ms", PluginHandlerMs.ToString(CultureInfo.InvariantCulture)); }
        if (GameMenuOpacity != DefaultGameMenuOpacity) { root.Add("game_menu_opacity", GameMenuOpacity.ToString(CultureInfo.InvariantCulture)); }
        foreach (var modifier in ModifierBinds.Modifiers.Where(ModifierKeys.ContainsKey)) { root.Add(modifier + "_key", ModifierKeys[modifier]); }
        if (!ReplayKeepUnits) { root.Add("replay_keep_units", "false"); }
        if (ReplayCatchUp != ProLeak.Core.Recording.CatchUp.Fastest) { root.Add("replay_catch_up", ProLeak.Core.Recording.CatchUps.Name(ReplayCatchUp)); }
        foreach (var key in ProLeak.Core.Recording.ReplayViews.Keys.Where(k => !ProLeak.Core.Recording.ReplayViews.IsDefault(this, k)))
        {
            root.Add(key, ProLeak.Core.Recording.ReplayViews.Get(this, key));
        }
        if (ShareKeep != ProLeak.Core.Recording.ShareKeeps.Default)
        {
            root.Add("share_keep", new YamlSequenceNode(ProLeak.Core.Recording.ShareKeeps.Names(ShareKeep).Select(n => new YamlScalarNode(n))));
        }
        if (Stream) { root.Add("stream", "true"); }
        if (StreamPort != Streaming.StreamOptions.DefaultPort) { root.Add("stream_port", StreamPort.ToString(CultureInfo.InvariantCulture)); }
        if (StreamToken != null) { root.Add("stream_token", StreamToken); }
        if (!StreamEvents) { root.Add("stream_events", "false"); }
        if (StreamLog) { root.Add("stream_log", "true"); }
        if (!StreamWorld) { root.Add("stream_world", "false"); }
        if (StreamWorldRate != DefaultStreamWorldRate) { root.Add("stream_world_rate", StreamWorldRate.ToString(CultureInfo.InvariantCulture)); }
        if (StreamOrigins.Count > 0) { root.Add("stream_origins", new YamlSequenceNode(StreamOrigins.Select(o => new YamlScalarNode(o)))); }
        if (LocalGameElo is { } elo) { root.Add("local_game_elo", elo.ToString(CultureInfo.InvariantCulture)); }
        if (LocalMap != null) { root.Add("local_map", LocalMap); }
        if (LocalTeams is { } teams) { root.Add("local_teams", $"{teams}v{teams}"); }
        if (LocalSandbox) { root.Add("local_sandbox", "true"); }
        if (LocalSpecialMode != null) { root.Add("local_special_mode", LocalSpecialMode); }
        if (LocalArcadeModes.Count > 0) { root.Add("local_arcade_modes", new YamlSequenceNode(LocalArcadeModes.Select(m => new YamlScalarNode(m)))); }
        if (LocalGoldRush) { root.Add("local_gold_rush", "true"); }
        if (LocalIncomeAndChill) { root.Add("local_income_and_chill", "true"); }
        if (LocalExperimental.Count > 0) { root.Add("local_experimental", new YamlSequenceNode(LocalExperimental.Select(m => new YamlScalarNode(m)))); }
        if (LocalSeed is { } localSeed) { root.Add("local_seed", localSeed.ToString(CultureInfo.InvariantCulture)); }
        if (LocalMaphackShowsKing) { root.Add("local_maphack_shows_king", "true"); }
        if (LocalShowAllReady) { root.Add("local_show_all_ready", "true"); }
        if (LocalSeasonal) { root.Add("local_seasonal", "true"); }
        if (LocalAutoPick != null) { root.Add("local_autopick", LocalAutoPick); }
        if (LocalBotAutoPick != null) { root.Add("local_bot_autopick", LocalBotAutoPick); }
        if (LocalAutoPickSeconds != DefaultAutoPickSeconds) { root.Add("local_autopick_seconds", LocalAutoPickSeconds.ToString(CultureInfo.InvariantCulture)); }
        if (Authority != null) { root.Add("authority", Authority); }
        if (Releases != null) { root.Add("releases", Releases); }
        if (ReleaseKey != null) { root.Add("release_key", ReleaseKey); }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, YamlText.Write(root));
    }
}
