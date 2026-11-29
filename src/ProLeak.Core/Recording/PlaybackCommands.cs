using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProLeak.Core.Recording;

/// <summary>
/// The chat lines that control a recording playing: the sandbox bar's buttons (<c>-playback N</c>
/// from its minus and plus, <c>-start</c>, <c>-clear</c>, <c>-help</c>) and typed lines
/// (<c>-speed N</c>, <c>-pause</c>, <c>-resume</c>, <c>-leave</c>, <c>-overview</c>,
/// <c>-standard</c>, <c>-timeline</c>, <c>-numbers</c>, <c>-autotab</c>, <c>-autoview</c>,
/// <c>-orthographic</c>, <c>-perspective</c>, and in developer mode <c>-cameras</c>).
/// </summary>
public static class PlaybackCommands
{
    /// <summary>The control a line asks for (op: rate, toggle, pause, resume, leave, help, overview: 1 on, 0 off, timeline: shown or hidden, numbers: the floating numbers shown or hidden, autotab: on or off, autoview: the view switching by itself or not, orthographic: the top-down view on or off, perspective: off, cameras: the camera tool shown or hidden for the game), or null.</summary>
    public static (string Op, float Value)? Parse(string line)
    {
        var parts = (line ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) { return null; }
        switch (parts[0])
        {
            case "-playback":
            case "-speed":
                if (parts.Length != 2 || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var rate) || float.IsNaN(rate))
                {
                    return null;
                }
                return ("rate", Math.Max(DemoPlayer.SlowestRate, Math.Min(DemoPlayer.FastestRate, rate)));
            case "-start":
                return ("toggle", 0f);
            case "-pause":
                return ("pause", 0f);
            case "-resume":
                return ("resume", 0f);
            case "-clear":
            case "-leave":
                return ("leave", 0f);
            case "-help":
                return ("help", 0f);
            case "-overview":
                return ("overview", 1f);
            case "-standard":
                return ("overview", 0f);
            case "-timeline":
                return ("timeline", 0f);
            case "-numbers":
                return ("numbers", 0f);
            case "-autotab":
                return ("autotab", 0f);
            case "-autoview":
                return ("autoview", 0f);
            case "-orthographic":
                return ("orthographic", 0f);
            case "-perspective":
                return ("perspective", 0f);
            case "-cameras":
                return ("cameras", 0f);
            default:
                return null;
        }
    }
}

/// <summary>
/// Where a recording is worth watching from: the game's start is followed by its intro while the
/// players finish connecting, and the first build phase's countdown starts when the server sets
/// the wave number again (with the Mastermind pick, or Mini &amp; Wumbo's wave 3).
/// </summary>
public static class PlaybackStart
{
    private const string GameStarted = "GameStartedMessage";
    private const string WaveNumber = "SetWaveNumberMessage";

    /// <summary>The tick the countdown starts at, or null when the recording does not show it.</summary>
    public static long? Countdown(IReadOnlyList<DemoRecord> records, Func<DemoRecord, string> name)
    {
        long? started = null;
        foreach (var r in records)
        {
            if (r.Kind != DemoKind.Server) { continue; }
            var n = name(r);
            if (started == null)
            {
                if (n == GameStarted) { started = r.Tick; }
            }
            else if (n == WaveNumber && r.Tick > started) { return r.Tick; }
        }
        return null;
    }

    /// <summary>How long before the first fight playback starts at the latest, players missing or not.</summary>
    public const long LeftAtTheLatest = 30000;

    /// <summary>
    /// Whether a player's controller is a person: a PlayFab id, never a closed or open slot, the
    /// waves' and kings' players or a bot.
    /// </summary>
    public static bool IsPerson(string? controller) =>
        !string.IsNullOrEmpty(controller) && controller != "closed" && controller != "open" && controller != "npc" && controller![0] != '_';

    /// <summary>
    /// Where playback starts: the first build phase's countdown, or once every person missing then
    /// has joined (<paramref name="connections"/>, the game's ticks), or <see cref="LeftAtTheLatest"/>
    /// before the first fight (<paramref name="fight"/>) when some are still missing by then. A person
    /// the recording never shows as missing has joined.
    /// </summary>
    public static long WatchFrom(long countdown, long? fight, IReadOnlyCollection<int> people, IEnumerable<PlayerConnection> connections)
    {
        var all = connections.Where(c => people.Contains(c.Player)).OrderBy(c => c.Tick).ToList();
        var joined = countdown;
        foreach (var player in people)
        {
            var own = all.Where(c => c.Player == player).ToList();
            if (own.LastOrDefault(c => c.Tick <= countdown) is not { Connected: false }) { continue; }
            joined = own.FirstOrDefault(c => c.Tick > countdown && c.Connected) is { } back ? Math.Max(joined, back.Tick) : long.MaxValue;
            if (joined == long.MaxValue) { break; }
        }
        if (fight is { } f) { joined = Math.Min(joined, f - LeftAtTheLatest); }
        return joined == long.MaxValue ? countdown : Math.Max(countdown, joined);
    }
}

/// <summary>A player's connection as a recording shows it: from <see cref="Tick"/> (the game's) on, connected or not.</summary>
public sealed class PlayerConnection
{
    public PlayerConnection(int player, long tick, bool connected)
    {
        Player = player;
        Tick = tick;
        Connected = connected;
    }

    public int Player { get; }
    public long Tick { get; }
    public bool Connected { get; }
}

/// <summary>
/// The ticks at which one of each player's timelines was last given a value, so a value filled in
/// later counts as newer than each. The game keeps a timeline's value of the highest tick, and the
/// recording's messages carry the game's clock while what playback fills in is planned on the
/// recording's, which can lag it by seconds.
/// </summary>
public sealed class FillTicks
{
    private readonly Dictionary<int, List<long>> _sent = new();

    /// <summary>A value of <paramref name="player"/>'s went out at <paramref name="tick"/>.</summary>
    public void Sent(int player, long tick)
    {
        if (!_sent.TryGetValue(player, out var ticks)) { _sent[player] = ticks = new List<long>(); }
        ticks.Add(tick);
    }

    /// <summary>The tick a value filled in at <paramref name="tick"/> goes out with: after every value sent before.</summary>
    public long After(int player, long tick) =>
        _sent.TryGetValue(player, out var ticks) && ticks.Count > 0 ? Math.Max(tick, ticks.Max() + 1) : tick;

    /// <summary>The game cut its timelines back to <paramref name="point"/>: the values after it are gone.</summary>
    public void Cut(long point)
    {
        foreach (var ticks in _sent.Values) { ticks.RemoveAll(t => t > point); }
    }
}

/// <summary>What playback shows once a recording runs out.</summary>
public static class PlaybackEnd
{
    private const string EndScreen = "PostGameStatsMessage";

    /// <summary>
    /// The line shown when the recording ends, from the names of the messages it holds; null when it
    /// reached the end screen, which the game shows itself.
    /// </summary>
    public static string? Notice(IEnumerable<string> recorded) =>
        recorded.Contains(EndScreen) ? null : "The recording ends here: the game was left before it was over. Quit leaves.";

    /// <summary>Whether a server record is the end screen: once it went out, the game is over.</summary>
    public static bool IsEndScreen(string name) => name == EndScreen;

    /// <summary>
    /// Where the game a recording holds ends: its end screen (the game sends the camera onto the
    /// beaten king on the same tick), or the recording's last record when it stops before one.
    /// </summary>
    public static long EndOf(IReadOnlyList<DemoRecord> records, Func<DemoRecord, string> name) =>
        records.FirstOrDefault(r => r.Kind == DemoKind.Server && name(r) == EndScreen)?.Tick ?? (records.Count > 0 ? records[records.Count - 1].Tick : 0);

    /// <summary>
    /// Whether a record waits while the round with the last fight (<paramref name="lastFightRound"/>)
    /// loops (<paramref name="loopRound"/>): what comes from the game's end on (<paramref name="end"/>)
    /// never goes out, so the fight plays again in place of the end screen.
    /// </summary>
    public static bool Holds(int? loopRound, int? lastFightRound, long recordTick, long end) =>
        loopRound != null && loopRound == lastFightRound && recordTick >= end;
}

/// <summary>
/// What a recording holds that the server sent its player alone: prompts and HUD state of their own
/// (the playstyle and roll windows, their buildable squares, coach and achievements), the ready check
/// a spectator never takes part in (it loads at once), and the teammates' build cursors (where each
/// aims, a preview of the fighter and their name over it), the trophies they earn during the game
/// (reached wave 21, Unbreakable), their own research levels (each the game counts as one more king
/// upgrade on its top bar, over the king's own), and the fog over their sight that each fight lifts
/// and lays again. The HUD's sources stay: they also place the kings on the top bar. A spectator
/// never gets these, and the client would show the prompts or fail on them, so a spectator's playback
/// leaves them out. The team's queues are sent: the client keeps each player's queued workers, sends
/// and king upgrades for the boards.
/// </summary>
public static class SpectatorFeed
{
    private static readonly HashSet<string> PlayerOnly = new(StringComparer.Ordinal)
    {
        "ShowMastermindVariantWindowMessage", "ShowRerollWindowMessage", "SetPickedMastermind", "MakeSquaresBuildableMessage",
        "ConfirmUnitHiredMessage", "ConfirmUnitTrainedMessage",
        "RefreshInGameCoachMessage", "EarnIngameAchievementMessage", "RefreshAutoSendMercsMessage",
        "RefreshExtraGoldCountersMessage", "MatchmakingPlayerReadyMessage", "MatchmakingPlayerAllReadyMessage",
        "LoadViewMessage", "UpdateBuildCursorMessage", "SetRegionHiddenMessage", "SetRegionVisibleMessage", "AddMatchModifierMessage",
        "UpdateResearchLevelMessage", "SetResearchLevelsMessage",
    };

    public static bool LeavesOut(string messageName) => PlayerOnly.Contains(messageName);

    /// <summary>
    /// The records a spectator's playback sends later than recorded (OpenBoard.HoldHides): as a
    /// fight ends, the fog over the recorded player's sight comes with a hide of each unit of the
    /// other team (the same record tick). A spectator sees those units until the next build phase
    /// sends every fighter home. Indices into <paramref name="records"/> (each one's record tick
    /// and message name).
    /// </summary>
    public static IReadOnlyList<int> Held(IReadOnlyList<(long Tick, string Name)> records)
    {
        var fogs = new HashSet<long>(records.Where(r => r.Name == "SetRegionHiddenMessage").Select(r => r.Tick));
        return Enumerable.Range(0, records.Count).Where(i => records[i].Name == "ForceHideUnitMessage" && fogs.Contains(records[i].Tick)).ToList();
    }
}

/// <summary>
/// What playback leaves out of what it skips over (a seek, the intro): what passes as it is
/// shown (missiles, effects, sounds, floating and popup texts, pings, build cursors) and would
/// all go off at once. What stays (units, stats, chat) is still sent.
/// </summary>
public static class SeekFeed
{
    private static readonly HashSet<string> Passing = new(StringComparer.Ordinal)
    {
        "AutoAttackMissileBatchMessage", "AbilityMissileBatchMessage", "UnitSpecialEffectBatchMessage", "SpecialEffectBatchMessage",
        "CreateFloatingTextMessage", "PlaySoundAtPointMessage", "PlayGlobalSoundMessage", "PlaySoundFromUnitMessage", "PlaySpecialThemeMessage",
        "MapPingMessage", "DisplayGameTextMessage", "DisplayPlayerLeakedTextMessage", "UpdateBuildCursorMessage",
    };

    public static bool Passes(string messageName) => Passing.Contains(messageName);

    /// <summary>Every message name left out.</summary>
    public static IReadOnlyCollection<string> Names => Passing;
}

/// <summary>
/// The heartbeats left out of what one frame sends. The game sets its clock back to a heartbeat's
/// time when its clock is more than half a second past it. A long frame (a jump's board made
/// again, the game's own setup of a wave) makes several due at once, the game's clock having run
/// on as far meanwhile: only the last goes out.
/// </summary>
public static class HeartbeatFeed
{
    private const string Heartbeat = "SyncTimeHeartbeatMessage";

    /// <summary>Indices into one frame's message names: every heartbeat but the last.</summary>
    public static IReadOnlyList<int> Stale(IReadOnlyList<string> names)
    {
        var last = -1;
        for (var i = names.Count - 1; i >= 0 && last < 0; i--)
        {
            if (names[i] == Heartbeat) { last = i; }
        }
        return Enumerable.Range(0, Math.Max(last, 0)).Where(i => names[i] == Heartbeat).ToList();
    }
}

/// <summary>
/// Which seats of a recording were ProLeak's own bots: the bots of a local game, whose welcome
/// lists them by the bot account. An official game's bots stay the game's.
/// </summary>
public static class RecordedBots
{
    private const string BotAccount = "_bot";

    public static bool IsProLeakBot(DemoHeader header, int slot) =>
        header.Local && slot >= 0 && slot < header.SlotIds.Count && header.SlotIds[slot] == BotAccount;
}

/// <summary>
/// The ProLeak logo on a recording's loading screen, as on a local game's: the client opens its
/// loading screen on the map and closes it when the game starts.
/// </summary>
public static class PlaybackLoading
{
    /// <summary>True to show the logo, false to hide it, null to leave it as it is.</summary>
    public static bool? Of(string messageName) => messageName switch
    {
        "MapMessage" => true,
        "GameStartedMessage" => false,
        _ => null,
    };
}

/// <summary>
/// The bar shown while a recording plays: pause or play, a speed slider whose notches are the rates,
/// the timeline (shown or hidden; a point of it to go to, the previous or next wave's build phase,
/// the wave's other phase, its fight looped), the camera (standard or overview), and quit once the
/// recording has run out (until then the game goes on by itself).
/// </summary>
public static class PlaybackBar
{
    /// <summary>The speed slider's notches, slowest first: 1x in the middle.</summary>
    public static readonly IReadOnlyList<float> Rates = new[] { 0.125f, 0.25f, 0.5f, 1f, 2f, 4f, 8f };

    /// <summary>
    /// Whether the bar shows over the game's view <paramref name="view"/>: the match's own, as the
    /// rest of the match's interface (its menu, end screen and loading screen take it away).
    /// </summary>
    public static bool ShowsIn(string? view) => view == "game";

    /// <summary>The notch nearest <paramref name="rate"/>, by ratio (3.2x goes to 4x).</summary>
    public static float Notch(float rate) =>
        rate <= 0f || float.IsNaN(rate) ? 1f : Rates.OrderBy(r => Math.Abs(Math.Log(r) - Math.Log(rate))).First();

    /// <summary>The control a press asks for (as <see cref="PlaybackCommands.Parse"/> gives them), or null.</summary>
    public static (string Op, float Value)? Control(string button, float value) => button switch
    {
        "pause" => ("pause", 0f),
        "play" => ("resume", 0f),
        "rate" => ("rate", Notch(value)),
        "seek" when value >= 0f && !float.IsInfinity(value) => ("seek", value),
        "previous" => ("previous", 0f),
        "next" => ("next", 0f),
        "phase" => ("phase", 0f),
        "loop" => ("loop", 0f),
        "quit" => ("leave", 0f),
        "overview" => ("overview", value >= 0.5f ? 1f : 0f),
        "timeline" => ("timeline", 0f),
        _ => null,
    };
}
