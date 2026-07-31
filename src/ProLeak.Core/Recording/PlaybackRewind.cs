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
    /// <summary>One of its keyframes: one kind of its state (place, life, buffs...) from then on.</summary>
    Keyframe,
}

/// <summary>
/// Where a message of the feed stands for a jump: kept by the client (settled), sent again or at
/// once to reach the point (window), skipped over (its state is sent in its place), or not sent
/// yet.
/// </summary>
public enum FeedPhase { Settled, Window, Undone, Skipped, Unsent }

/// <summary>Something the feed says of a unit, and where: the message (its place in the feed) and the unit's place in it.</summary>
public readonly struct UnitEvent
{
    public UnitEvent(int message, int index, short unit, UnitEventKind kind, byte keyframeType = 0)
    {
        Message = message;
        Index = index;
        Unit = unit;
        Kind = kind;
        KeyframeType = keyframeType;
    }

    public int Message { get; }
    public int Index { get; }
    public short Unit { get; }
    public UnitEventKind Kind { get; }
    /// <summary>A keyframe's type: which kind of the unit's state it sets.</summary>
    public byte KeyframeType { get; }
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
        var life = new Dictionary<short, (UnitEvent Created, UnitEvent? Synced, bool Alive)>();
        var shown = new Dictionary<short, bool>();
        var window = new HashSet<short>();
        var changed = new HashSet<short>();
        foreach (var e in events)
        {
            if (e.Kind == UnitEventKind.Keyframe) { continue; }
            var p = phase(e.Message);
            if (p == FeedPhase.Settled)
            {
                switch (e.Kind)
                {
                    case UnitEventKind.Created:
                        life[e.Unit] = (e, null, true);
                        break;
                    case UnitEventKind.Hidden:
                        if (life.TryGetValue(e.Unit, out var h)) { life[e.Unit] = (h.Created, h.Synced, false); }
                        break;
                    default:
                        if (life.TryGetValue(e.Unit, out var l)) { life[e.Unit] = (l.Created, e, true); }
                        break;
                }
            }
            if (p != FeedPhase.Unsent && (e.Kind != UnitEventKind.Synced || shown.ContainsKey(e.Unit))) { shown[e.Unit] = e.Kind != UnitEventKind.Hidden; }
            if (e.Kind == UnitEventKind.Synced) { continue; }
            if (p == FeedPhase.Window) { window.Add(e.Unit); }
            if (p == FeedPhase.Undone) { changed.Add(e.Unit); }
        }
        var hide = shown.Where(s => s.Value && !(life.TryGetValue(s.Key, out var l) && l.Alive) && !window.Contains(s.Key)).Select(s => s.Key).OrderBy(u => u).ToList();
        var resend = life.Where(l => l.Value.Alive && changed.Contains(l.Key) && !window.Contains(l.Key))
            .SelectMany(l => l.Value.Synced is { } s ? new[] { l.Value.Created, s } : new[] { l.Value.Created })
            .OrderBy(e => e.Message).ThenBy(e => e.Index).ToList();
        return (hide, resend);
    }

    /// <summary>
    /// Going ahead without sending what lies between: the units to hide, and what to send in its
    /// place, in feed order. For each unit alive at the point whose state changed in the skipped
    /// messages: its creation when that was skipped, its last full sync when skipped, then the
    /// latest keyframe of each type that came after them (a keyframe sets one kind of state, so the
    /// latest of each is the state at the point). A unit the client shows that is not alive at the
    /// point is hidden. Units the window makes or hides are left to it.
    /// </summary>
    public static (IReadOnlyList<short> Hide, IReadOnlyList<UnitEvent> Send) PlanAhead(IReadOnlyList<UnitEvent> events, Func<int, FeedPhase> phase)
    {
        var lives = new Dictionary<short, Life>();
        var shown = new Dictionary<short, bool>();
        var window = new HashSet<short>();
        foreach (var e in events)
        {
            var p = phase(e.Message);
            if (p == FeedPhase.Window && e.Kind is UnitEventKind.Created or UnitEventKind.Hidden) { window.Add(e.Unit); }
            if (p != FeedPhase.Settled && p != FeedPhase.Skipped) { continue; }
            if (p == FeedPhase.Settled && e.Kind is UnitEventKind.Created or UnitEventKind.Hidden) { shown[e.Unit] = e.Kind == UnitEventKind.Created; }
            switch (e.Kind)
            {
                case UnitEventKind.Created:
                    lives[e.Unit] = new Life(e, p == FeedPhase.Skipped);
                    break;
                case UnitEventKind.Hidden:
                    if (lives.TryGetValue(e.Unit, out var hidden)) { hidden.Alive = false; }
                    break;
                case UnitEventKind.Synced:
                    if (lives.TryGetValue(e.Unit, out var synced))
                    {
                        synced.Sync(e, p == FeedPhase.Skipped);
                        if (p == FeedPhase.Settled) { shown[e.Unit] = true; }
                    }
                    break;
                default:
                    if (lives.TryGetValue(e.Unit, out var keyed)) { keyed.Key(e, p == FeedPhase.Skipped); }
                    break;
            }
        }
        var hide = shown.Where(s => s.Value && !(lives.TryGetValue(s.Key, out var l) && l.Alive) && !window.Contains(s.Key)).Select(s => s.Key).OrderBy(u => u).ToList();
        var send = lives.Where(l => l.Value.Alive && !window.Contains(l.Key)).SelectMany(l => l.Value.Skipped())
            .OrderBy(e => e.Message).ThenBy(e => e.Index).ToList();
        return (hide, send);
    }

    // One life of a unit number, as far as the messages go: what of it was skipped.
    private sealed class Life
    {
        private readonly UnitEvent _created;
        private readonly bool _createdSkipped;
        private UnitEvent? _synced;
        private readonly Dictionary<byte, (UnitEvent Event, bool Skipped)> _keys = new();

        /// <summary>False once hidden, until a full sync shows it again (the client keeps a hidden unit's state).</summary>
        public bool Alive { get; set; } = true;

        public Life(UnitEvent created, bool skipped)
        {
            _created = created;
            _createdSkipped = skipped;
        }

        // A full sync sets every kind of state: the keyframes before it no longer count.
        public void Sync(UnitEvent e, bool skipped)
        {
            Alive = true;
            _synced = skipped ? e : null;
            _keys.Clear();
        }

        public void Key(UnitEvent e, bool skipped) => _keys[e.KeyframeType] = (e, skipped);

        public IEnumerable<UnitEvent> Skipped()
        {
            if (_createdSkipped) { yield return _created; }
            if (_synced is { } s) { yield return s; }
            foreach (var k in _keys.Values.Where(k => k.Skipped)) { yield return k.Event; }
        }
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
        "RefreshGoldBountyRemainingMessage", "RefreshPlayerDamageTrackerMessage", "RefreshSuddenDeathCountMessage",
        "SyncQueueStateMessage",
    };

    // The fields that tell one message of a kind of state from another of the same kind (a
    // player's queue for each kind of queue); a player's leak share is kept for each wave, and
    // each legion spell they chose (a special mode can give one more than one, which their
    // timeline keeps side by side).
    private static readonly string[] StateFields = { "player", "section", "researchType", "queueActionType" };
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
    public static IReadOnlyList<int> LatestState(IReadOnlyList<(int Message, string Key, long Tick)> state, Func<int, FeedPhase> phase, long at,
        FeedPhase from = FeedPhase.Settled) => LatestState(state, phase, at, p => p == from);

    /// <summary>
    /// <see cref="LatestState(IReadOnlyList{ValueTuple{int, string, long}}, Func{int, FeedPhase}, long, FeedPhase)"/>
    /// over the messages whose phase <paramref name="counts"/> takes.
    /// </summary>
    public static IReadOnlyList<int> LatestState(IReadOnlyList<(int Message, string Key, long Tick)> state, Func<int, FeedPhase> phase, long at,
        Func<FeedPhase, bool> counts)
    {
        var latest = new Dictionary<string, int>();
        var ahead = new List<int>();
        foreach (var (message, key, tick) in state)
        {
            if (!counts(phase(message))) { continue; }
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
    public static (long Tick, T Value) Cut<T>(SortedList<long, T> keyframes, IDictionary<long, int>? numbers, long at, T initial)
    {
        while (keyframes.Count > 0 && keyframes.Keys[keyframes.Count - 1] > at) { keyframes.RemoveAt(keyframes.Count - 1); }
        if (numbers != null)
        {
            foreach (var k in numbers.Keys.Where(k => k > at).ToList()) { numbers.Remove(k); }
        }
        if (keyframes.Count == 0) { keyframes.Add(at, initial); }
        var last = keyframes.Count - 1;
        return (keyframes.Keys[last], keyframes.Values[last]);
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

/// <summary>
/// A jump in a replay without leaving it, to the start of a phase (its keyframe), back or ahead
/// alike. The client is cut back to the start of the game (the clock sync), then sent the state
/// at the point: each unit alive there as its creation, its last full sync and its latest
/// keyframe of each type (<see cref="PlaybackRewind.PlanAhead"/>), with the latest state message
/// of each kind. The records just before the point, which carry keyframes past it, go out again
/// as recorded. What a jump sends depends only on its point, so it is planned once per keyframe
/// while the recording loads.
/// </summary>
public static class KeyframeJump
{
    /// <summary>
    /// Where a message of the feed stands for a jump cut back to <paramref name="cut"/> and going
    /// to <paramref name="target"/>: a board message by its tick (<paramref name="boardTick"/>), a
    /// record by its place and tick. <paramref name="settledCut"/> and
    /// <paramref name="settledTarget"/> are <see cref="PlaybackRewind.Settled"/> at each.
    /// </summary>
    public static FeedPhase Phase(long? boardTick, int record, long recordTick, int settledCut, int settledTarget, long cut, long target)
    {
        if (boardTick is { } b) { return b <= cut ? FeedPhase.Settled : b <= target ? FeedPhase.Skipped : FeedPhase.Unsent; }
        if (record < settledCut) { return FeedPhase.Settled; }
        if (record < settledTarget) { return FeedPhase.Skipped; }
        return recordTick <= target ? FeedPhase.Window : FeedPhase.Unsent;
    }

    /// <summary>The state messages a jump sends: the latest of each kind the client kept or the jump skipped.</summary>
    public static bool StateCounts(FeedPhase phase) => phase is FeedPhase.Settled or FeedPhase.Skipped;

    /// <summary>
    /// What a jump to <paramref name="target"/> sends, cut back to <paramref name="first"/>: the
    /// feed's unit events and state (in feed order), each record's tick and the latest tick it
    /// holds, and where each message of the feed comes from (<paramref name="board"/>: a board
    /// message's tick, or null for a record, whose place <paramref name="record"/> gives).
    /// </summary>
    public static JumpPlan Plan(IReadOnlyList<UnitEvent> units, IReadOnlyList<(int Message, string Key, long Tick)> state, IReadOnlyList<long> recordTicks,
        IReadOnlyList<long> messageTicks, Func<int, long?> board, Func<int, int> record, long first, long target)
    {
        var settledCut = PlaybackRewind.Settled(recordTicks, messageTicks, first);
        var settledTarget = Math.Max(settledCut, PlaybackRewind.Settled(recordTicks, messageTicks, target));
        FeedPhase Phase(int message)
        {
            var r = board(message) == null ? record(message) : 0;
            return KeyframeJump.Phase(board(message), r, board(message) == null ? recordTicks[r] : 0, settledCut, settledTarget, first, target);
        }
        var (hide, send) = PlaybackRewind.PlanAhead(units, Phase);
        return new JumpPlan(target, settledCut, settledTarget, hide, send, PlaybackRewind.LatestState(state, Phase, target, StateCounts));
    }
}

/// <summary>What a keyframe jump sends to reach its point, planned once.</summary>
public sealed class JumpPlan
{
    public JumpPlan(long target, int settledCut, int settledTarget, IReadOnlyList<short> hide, IReadOnlyList<UnitEvent> send, IReadOnlyList<int> state)
    {
        Target = target;
        SettledCut = settledCut;
        SettledTarget = settledTarget;
        Hide = hide;
        Send = send;
        State = state;
    }

    /// <summary>The point.</summary>
    public long Target { get; }
    /// <summary>The records the client keeps at the cut, from the start: playback must have sent them all.</summary>
    public int SettledCut { get; }
    /// <summary>The first record playback goes on from (those up to the point go out at once).</summary>
    public int SettledTarget { get; }
    /// <summary>The units the client had at the cut that are gone at the point.</summary>
    public IReadOnlyList<short> Hide { get; }
    /// <summary>Each unit at the point as its creation, last full sync and latest keyframe of each type, in feed order.</summary>
    public IReadOnlyList<UnitEvent> Send { get; }
    /// <summary>The state messages, by their place in the feed.</summary>
    public IReadOnlyList<int> State { get; }
}
