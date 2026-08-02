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
    /// Whether a record waits while the last fight (<paramref name="lastFight"/>) loops
    /// (<paramref name="loopWave"/>): what comes from the game's end on (<paramref name="end"/>)
    /// never goes out, so the fight plays again in place of the end screen.
    /// </summary>
    public static bool Holds(int? loopWave, int? lastFight, long recordTick, long end) =>
        loopWave != null && loopWave == lastFight && recordTick >= end;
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
