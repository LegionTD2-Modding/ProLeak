using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Recording;

public enum UnitEventKind
{
    /// <summary>A full sync of a new unit: the number's unit starts again from it.</summary>
    Created,
    /// <summary>A full sync of a unit the client has.</summary>
    Synced,
    /// <summary>It was hidden: gone until the number is created again.</summary>
    Hidden,
}

/// <summary>
/// Where a message of the feed stands for a jump: kept by the client (settled), sent again or at
/// once to reach the point (window), skipped over (its state is sent in its place), or not sent
/// yet.
/// </summary>
public enum FeedPhase { Settled, Window, Undone, Unsent }

/// <summary>Something the feed says of a unit, and where: the message (its place in the feed) and the unit's place in it.</summary>
public readonly struct UnitEvent
{
    public UnitEvent(int message, int index, short unit, UnitEventKind kind)
    {
        Message = message;
        Index = index;
        Unit = unit;
        Kind = kind;
    }

    public int Message { get; }
    public int Index { get; }
    public short Unit { get; }
    public UnitEventKind Kind { get; }
}

/// <summary>
/// What a jump in a recording sends, read from the feed: which records the client keeps at a
/// point, each unit's state there as keyframes (<see cref="PlanAhead"/>), the latest state
/// messages, and how the client's histories and schedules are cut back. The messages sent just
/// before the point carry keyframes beyond it, so they go out again as recorded (the window), and
/// they settle their units themselves.
/// </summary>
public static class PlaybackRewind
{
    /// <summary>
    /// How many records the client keeps when playback goes back to <paramref name="at"/>: the
    /// longest run from the start whose records came by then and hold nothing beyond it.
    /// <paramref name="messageTicks"/>: the latest tick each record holds (long.MinValue for none).
    /// </summary>
    public static int Settled(IReadOnlyList<long> recordTicks, IReadOnlyList<long> messageTicks, long at)
    {
        for (var i = 0; i < recordTicks.Count; i++)
        {
            if (recordTicks[i] > at || messageTicks[i] > at) { return i; }
        }
        return recordTicks.Count;
    }

    /// <summary>
    /// The units to hide and the syncs to send again, in feed order, from what the feed says of
    /// each unit (<paramref name="events"/>, in feed order) and where each message stands.
    /// </summary>
    public static (IReadOnlyList<short> Hide, IReadOnlyList<UnitEvent> Resend) Plan(IReadOnlyList<UnitEvent> events, Func<int, FeedPhase> phase)
    {
        var life = new Dictionary<short, (UnitEvent Created, UnitEvent? Synced)>();
        var shown = new Dictionary<short, bool>();
        var window = new HashSet<short>();
        var changed = new HashSet<short>();
        foreach (var e in events)
        {
            var p = phase(e.Message);
            if (p == FeedPhase.Settled)
            {
                switch (e.Kind)
                {
                    case UnitEventKind.Created:
                        life[e.Unit] = (e, null);
                        break;
                    case UnitEventKind.Hidden:
                        life.Remove(e.Unit);
                        break;
                    default:
                        if (life.TryGetValue(e.Unit, out var l)) { life[e.Unit] = (l.Created, e); }
                        break;
                }
            }
            if (p != FeedPhase.Unsent && e.Kind != UnitEventKind.Synced) { shown[e.Unit] = e.Kind == UnitEventKind.Created; }
            if (e.Kind == UnitEventKind.Synced) { continue; }
            if (p == FeedPhase.Window) { window.Add(e.Unit); }
            if (p == FeedPhase.Undone) { changed.Add(e.Unit); }
        }
        var hide = shown.Where(s => s.Value && !life.ContainsKey(s.Key) && !window.Contains(s.Key)).Select(s => s.Key).OrderBy(u => u).ToList();
        var resend = life.Where(l => changed.Contains(l.Key) && !window.Contains(l.Key))
            .SelectMany(l => l.Value.Synced is { } s ? new[] { l.Value.Created, s } : new[] { l.Value.Created })
            .OrderBy(e => e.Message).ThenBy(e => e.Index).ToList();
        return (hide, resend);
    }

    // What the client keeps of a game besides its units and timelines, set again by the latest
    // message of each kind: the wave, its timer, the scoreboard's sources, sends, ranks, leaks,
    // openings, the bounty and damage panels, the queues. Every player timeline message counts too,
    // so the scoreboard shows the point at once. Monuments stay out: they never change in a game, and
    // the client raises a monument's statue again each time it loads one.
    private static readonly HashSet<string> State = new(StringComparer.Ordinal)
    {
        "SetWaveNumberMessage", "SetWaveTimeMessage", "SetHudSourceMessage", "SetMinimapImageMessage", "SetWestEnemiesRemainingTextMessage",
        "SetEastEnemiesRemainingTextMessage", "UpdateResearchLevelMessage", "SetResearchLevelsMessage", "ForceSyncPlayerMessage",
        "RefreshMercenariesReceivedMessage", "RefreshPlayerStackrankMessage", "RefreshLeakRatioMessage", "RefreshPlayerOpeningsMessage",
        "RefreshGoldBountyRemainingMessage", "RefreshPlayerDamageTrackerMessage", "RefreshSuddenDeathCountMessage", "RefreshMonumentsMessage",
    };

    // The fields that tell one message of a kind of state from another of the same kind (a
    // player's queue for each kind of queue); a player's leak share is kept for each wave, and
    // each legion spell they chose (a special mode can give one more than one, which their
    // timeline keeps side by side).
    private static readonly string[] StateFields = { "player", "section", "researchType" };
    private const string PerWave = "UpdatePlayerLeakedPercentOnWaveMessage";

    // The game's custom events that start a fight (day) and a build phase (night): the latest of
    // them sets the phase, its lighting and the grid overlay again.
    private const string CustomEvent = "CustomEventMessage";
    private static readonly int[] PhaseEvents = { 1, 3 };

    /// <summary>Whether a message may set state to send again when going back (<see cref="StateKey"/> tells).</summary>
    public static bool IsState(string name) => State.Contains(name) || name == CustomEvent || name.StartsWith("UpdatePlayer", StringComparison.Ordinal);

    /// <summary>
    /// A state message's key: its name, then its player, section or research when it has one
    /// (read by <paramref name="field"/>, null for none), and the wave of a leak share. Null when
    /// it is no state.
    /// </summary>
    public static string? StateKey(string name, Func<string, object?> field)
    {
        if (!IsState(name)) { return null; }
        if (name == CustomEvent) { return field("eventIndex") is int e && PhaseEvents.Contains(e) ? CustomEvent + "/phase" : null; }
        var fields = name == PerWave ? StateFields.Append("waveNumber") : StateFields;
        var parts = fields.Select(field).Where(v => v != null).Select(v => Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture));
        return string.Join("/", new[] { name }.Concat(parts));
    }

    /// <summary>
    /// The state messages to send again for <paramref name="at"/>, in feed order: the latest
    /// settled one of each kind, by its key (the message's name, with its player or section when
    /// it has one), and every settled one whose own tick lies past the point (a player's mythium is
    /// sent ahead of when it is gathered; the cut took it away). Going ahead takes the skipped
    /// ones (<paramref name="from"/>) in their place: the client has the settled ones.
    /// </summary>
    public static IReadOnlyList<int> LatestState(IReadOnlyList<(int Message, string Key, long Tick)> state, Func<int, FeedPhase> phase, long at)
    {
        var latest = new Dictionary<string, int>();
        var ahead = new List<int>();
        foreach (var (message, key, tick) in state)
        {
            if (phase(message) != FeedPhase.Settled) { continue; }
            latest[key] = message;
            if (tick > at) { ahead.Add(message); }
        }
        return latest.Values.Concat(ahead).Distinct().OrderBy(m => m).ToList();
    }

    /// <summary>
    /// A history cut back to <paramref name="at"/>: the keys after it go. A history that began
    /// after it holds its first value (<paramref name="initial"/>) at the point, as before it was
    /// ever set (the game reads a history by its keys, so one is always left). The latest key and
    /// value left, for the history's most recent value.
    /// </summary>
    public static (long Tick, T Value) Cut<T>(SortedList<long, T> keyframes, IDictionary<long, int>? numbers, long at)
    {
        while (keyframes.Count > 1 && keyframes.Keys[keyframes.Count - 1] > at) { keyframes.RemoveAt(keyframes.Count - 1); }
        if (numbers != null)
        {
            foreach (var k in numbers.Keys.Where(k => k > at).ToList()) { numbers.Remove(k); }
        }
        var last = keyframes.Count - 1;
        return last < 0 ? (0, default!) : (keyframes.Keys[last], keyframes.Values[last]);
    }

    /// <summary>
    /// Scheduled actions cut back to before <paramref name="from"/>: those at or after it go (the
    /// messages sent again schedule them again). The count left, which have all run.
    /// </summary>
    public static int CutActions<T>(SortedList<long, T> scheduled, long from)
    {
        while (scheduled.Count > 0 && scheduled.Keys[scheduled.Count - 1] >= from) { scheduled.RemoveAt(scheduled.Count - 1); }
        return scheduled.Count;
    }
}
