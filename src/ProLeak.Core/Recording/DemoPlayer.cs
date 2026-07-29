using System;
using System.Collections.Generic;

namespace ProLeak.Core.Recording;

/// <summary>
/// Decides which of a recording's server records are due, for a live client that loads at its
/// own pace. Before the recorded client's message named <c>timedFrom</c> (its clock sync)
/// records go out in order as soon as they are reached; after it, each goes out when the
/// recorded clock reaches its tick, the clock running at <see cref="Rate"/>. Playback holds
/// before each recorded client message named in <c>syncs</c> until the live client sends the
/// same, and after each server record named in a hold until the live client answers; a sync
/// re-bases the recorded clock on its record's tick. Client and dev records are never sent.
/// With <see cref="StartAt"/> past the clock sync, the recorded clock starts there: the records
/// before it go out at once.
/// </summary>
public sealed class DemoPlayer
{
    public const float SlowestRate = 0.125f;
    public const float FastestRate = 8f;

    private readonly IReadOnlyList<DemoRecord> _records;
    private readonly Func<DemoRecord, string> _nameOf;
    private readonly HashSet<string> _syncs;
    private readonly string _timedFrom;
    private readonly Dictionary<string, string> _holds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _sent = new(StringComparer.Ordinal);
    private readonly HashSet<string> _opened = new(StringComparer.Ordinal);
    private int _next;
    private bool _timed;
    private long _wallBase;
    private long _recordedBase;
    private bool _paused;
    // The hold is on a recorded client step (passed when answered), not after a server record.
    private bool _holdOnStep;

    /// <summary>How long a hold waits for the live client before playback goes on without it.</summary>
    public const long DefaultHoldLimitMillis = 60000;

    private readonly long _holdLimit;
    private long _holdSince;
    private long _startAt = long.MinValue;
    // The first record of timed playback: going back never goes before it.
    private int _timedAt = int.MaxValue;

    public DemoPlayer(IReadOnlyList<DemoRecord> records, Func<DemoRecord, string> nameOf, IEnumerable<string> syncs, string timedFrom,
        IEnumerable<(string After, string WaitFor)>? holds = null, long holdLimitMillis = DefaultHoldLimitMillis)
    {
        _holdLimit = holdLimitMillis;
        _records = records;
        _nameOf = nameOf;
        _syncs = new HashSet<string>(syncs, StringComparer.Ordinal);
        _timedFrom = timedFrom;
        foreach (var (after, waitFor) in holds ?? Array.Empty<(string, string)>()) { _holds[after] = waitFor; }
    }

    /// <summary>The live client's message playback waits for, or null.</summary>
    public string? WaitingFor { get; private set; }

    public float Rate { get; private set; } = 1f;

    /// <summary>
    /// The rate the recorded game played at (its last recorded playback rate above 0: a battle
    /// plays faster); the recorded clock runs at <see cref="Rate"/> times this.
    /// </summary>
    public float RecordedRate { get; private set; } = 1f;
    public bool Paused => _paused;
    public bool Finished => _next >= _records.Count;

    /// <summary>The live client's clock is synced: the recorded clock runs.</summary>
    public bool Timed => _timed;

    /// <summary>Holds passed because the live client never answered within the limit.</summary>
    public int HoldsTimedOut { get; private set; }

    /// <summary>The recorded tick timed playback starts from, when it comes after the clock sync.</summary>
    public long StartAt
    {
        get => _startAt;
        set => _startAt = value;
    }

    public void Start(long now)
    {
        _wallBase = now;
        _recordedBase = _records.Count > 0 ? _records[0].Tick : 0;
    }

    /// <summary>Where the recording stands at wall time <paramref name="now"/>.</summary>
    public long RecordedNow(long now) => _paused || _frozen ? _recordedBase : _recordedBase + Convert.ToInt64(Math.Floor((now - _wallBase) * Rate * RecordedRate));

    /// <summary>The live client sent a message: a step playback waits for, or one it will reach.</summary>
    public void ClientSent(string name, long now)
    {
        if (WaitingFor == name)
        {
            WaitingFor = null;
            if (_holdOnStep && _next < _records.Count && _records[_next].Kind == DemoKind.Client)
            {
                var record = _records[_next];
                _next++;
                Rebase(now, name == _timedFrom ? Math.Max(record.Tick, _startAt) : record.Tick);
                if (name == _timedFrom)
                {
                    _timed = true;
                    _timedAt = _next;
                }
            }
            return;
        }
        _sent.Add(name);
    }

    /// <summary>The recording reached a playback rate of the recorded game; 0 (its pause) leaves the clock to <see cref="Pause"/>.</summary>
    public void SetRecordedRate(float rate, long now)
    {
        if (rate <= 0f || float.IsNaN(rate)) { return; }
        Rebase(now, RecordedNow(now));
        RecordedRate = rate;
    }

    public void SetRate(float rate, long now)
    {
        if (rate < SlowestRate || rate > FastestRate) { throw new ArgumentOutOfRangeException(nameof(rate), $"{SlowestRate} to {FastestRate}"); }
        Rebase(now, RecordedNow(now));
        Rate = rate;
    }

    /// <summary>
    /// Moves the recorded clock on to <paramref name="target"/> and plays: what lies before it is
    /// due at once. False when the clock does not run yet or the target is not ahead of it.
    /// </summary>
    public bool Seek(long target, long now)
    {
        if (!_timed || target <= RecordedNow(now)) { return false; }
        _paused = false;
        Rebase(now, target);
        return true;
    }

    /// <summary>Where playback is in the records: the first one not yet passed.</summary>
    public int Position => _next;

    /// <summary>
    /// Takes the recorded clock back to <paramref name="target"/>, paused or playing as it was:
    /// the records from <paramref name="from"/> on are due again (those up to the target at once,
    /// the rest as the clock reaches them). False when the clock does not run yet, the target is
    /// not behind it, or <paramref name="from"/> lies before timed playback or after where it is.
    /// </summary>
    public bool Rewind(long target, int from, long now)
    {
        if (!_timed || target >= RecordedNow(now) || from < _timedAt || from > _next) { return false; }
        _next = from;
        Rebase(now, target);
        return true;
    }

    /// <summary>
    /// Takes the recorded clock ahead to <paramref name="target"/>, paused or playing as it was,
    /// past the records before <paramref name="from"/> (they are never sent): the records from it
    /// up to the target are due at once. False when the clock does not run yet, the target is not
    /// ahead of it, or <paramref name="from"/> lies before where playback is.
    /// </summary>
    public bool Ahead(long target, int from, long now)
    {
        if (!_timed || target <= RecordedNow(now) || from < _next || from > _records.Count) { return false; }
        _next = from;
        Rebase(now, target);
        return true;
    }

    /// <summary>
    /// Takes the recorded clock to <paramref name="target"/>, back or ahead, paused or playing as
    /// it was: the records from <paramref name="from"/> on are due again (those up to the target at
    /// once). False when the clock does not run yet or <paramref name="from"/> lies before timed
    /// playback or past the end.
    /// </summary>
    public bool JumpTo(long target, int from, long now)
    {
        if (!_timed || from < _timedAt || from > _records.Count) { return false; }
        _next = from;
        Rebase(now, target);
        return true;
    }

    public void Pause(long now)
    {
        if (_paused) { return; }
        _recordedBase = RecordedNow(now);
        _paused = true;
    }

    public void Resume(long now)
    {
        if (!_paused) { return; }
        _paused = false;
        _wallBase = now;
    }

    private bool _frozen;

    /// <summary>The recorded clock stands (<see cref="Freeze"/>) while the records due by then still go out.</summary>
    public bool Frozen => _frozen;

    /// <summary>
    /// Stops the recorded clock where it is while playing on: the records due by then still go
    /// out, at whatever pace they are taken, and nothing after. <see cref="Thaw"/> runs it again.
    /// </summary>
    public void Freeze(long now)
    {
        if (_frozen) { return; }
        Rebase(now, RecordedNow(now));
        _frozen = true;
    }

    /// <summary>Runs the recorded clock again from where it stood.</summary>
    public void Thaw(long now)
    {
        if (!_frozen) { return; }
        _frozen = false;
        _wallBase = now;
    }

    /// <summary>The server records due by wall time <paramref name="now"/>, in order: at most <paramref name="most"/>, the rest next time.</summary>
    public IReadOnlyList<DemoRecord> Due(long now, int most = int.MaxValue)
    {
        var due = new List<DemoRecord>();
        if (_paused) { return due; }
        // A client that never answers cannot stall playback: past the limit, the hold passes.
        if (WaitingFor != null && now - _holdSince >= _holdLimit)
        {
            HoldsTimedOut++;
            ClientSent(WaitingFor, now);
        }
        while (_next < _records.Count && WaitingFor == null && due.Count < most)
        {
            var r = _records[_next];
            if (r.Kind == DemoKind.Client)
            {
                var name = _nameOf(r);
                // Once the clock is synced the client loads no more: a recorded reconnect's
                // loading steps pass.
                if (!_timed && _syncs.Contains(name) && !_sent.Remove(name))
                {
                    WaitingFor = name;
                    _holdOnStep = true;
                    _holdSince = now;
                    break;
                }
                _next++;
                if (name == _timedFrom && !_timed)
                {
                    _timed = true;
                    _timedAt = _next;
                    Rebase(now, Math.Max(r.Tick, _startAt));
                }
                continue;
            }
            if (r.Kind != DemoKind.Server)
            {
                _next++;
                continue;
            }
            if (_timed && r.Tick > RecordedNow(now)) { break; }
            _next++;
            var serverName = _nameOf(r);
            // A record that opens a hold (the welcome) comes once: a recorded reconnect's is left out.
            if (_holds.ContainsKey(serverName) && !_opened.Add(serverName)) { continue; }
            due.Add(r);
            if (_holds.TryGetValue(serverName, out var answer) && !_sent.Remove(answer))
            {
                WaitingFor = answer;
                _holdOnStep = false;
                _holdSince = now;
            }
        }
        return due;
    }

    private void Rebase(long now, long recorded)
    {
        _wallBase = now;
        _recordedBase = recorded;
    }
}
