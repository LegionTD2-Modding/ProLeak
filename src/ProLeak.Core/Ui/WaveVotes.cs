using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// What a team's signals agree on: each is a vote for a wave (<see cref="WaveSignals"/>). A player
/// has one vote for each signal, moved by their next one, and one signal for a wave, replaced by
/// another on it. Each signal has its own lead, so up to three waves are marked at once: the wave
/// with the most votes for the signal, the nearest one on a tie. A wave's votes end as its fight
/// begins.
/// </summary>
public sealed class WaveVotes
{
    /// <summary>The wave a signal's votes lead to: its number (22 and up in sudden death), the signal and how many votes it has.</summary>
    public readonly struct Lead : IEquatable<Lead>
    {
        public Lead(int wave, WaveSignal signal, int votes)
        {
            Wave = wave;
            Signal = signal;
            Votes = votes;
        }

        public int Wave { get; }

        public WaveSignal Signal { get; }

        public int Votes { get; }

        /// <summary>The wave of the top bar it shows on: a sudden death's is the last one.</summary>
        public int Icon => Math.Min(Wave, WaveSignals.LastWave);

        public bool SameAs(Lead other) => Wave == other.Wave && Signal == other.Signal;

        public bool Equals(Lead other) => SameAs(other) && Votes == other.Votes;

        public override bool Equals(object? obj) => obj is Lead other && Equals(other);

        public override int GetHashCode() => Wave * 31 + Votes * 7 + (Signal == WaveSignal.Send ? 0 : Signal == WaveSignal.Expect ? 1 : 2);
    }

    /// <summary>What a frame changed: the leads now, those to announce, and the sounds to play.</summary>
    public sealed class Change
    {
        public Change(IReadOnlyList<Lead> leads, IReadOnlyList<WaveSignal> announce, IReadOnlyList<string> sounds)
        {
            Leads = leads;
            Announce = announce;
            Sounds = sounds;
        }

        /// <summary>One lead at most for each signal, by wave. On the same wave the one with the most votes is first, the latest on a tie.</summary>
        public IReadOnlyList<Lead> Leads { get; }

        /// <summary>The signals whose wave is the one being built for: each shows in full, once.</summary>
        public IReadOnlyList<WaveSignal> Announce { get; }

        /// <summary>The game's sounds to play, without those the game has just played itself.</summary>
        public IReadOnlyList<string> Sounds { get; }
    }

    // How long a signal asked for waits for the server to send it back, before it can be asked for
    // again: the game drops one past its limit on pings.
    private static readonly TimeSpan InFlight = TimeSpan.FromSeconds(1);

    private readonly Dictionary<(int Player, WaveSignal Signal), (int Wave, int Order)> _votes = new();
    private readonly HashSet<WaveSignal> _heard = new();
    // The wave each signal was last announced for, while it leads there.
    private readonly Dictionary<WaveSignal, int> _announced = new();
    private int _order;
    private (WaveSignal Signal, int Wave, TimeSpan At)? _asked;

    /// <summary>The waves the votes lead to, as of the last <see cref="Frame"/>.</summary>
    public IReadOnlyList<Lead> Leading { get; private set; } = Array.Empty<Lead>();

    /// <summary>
    /// A message of a player of the team. <paramref name="next"/> is the next wave to fight (22 and up
    /// in sudden death), <paramref name="sounded"/> whether the game plays a sound for the message.
    /// </summary>
    public void Heard(int player, string? text, int next, bool sounded)
    {
        if (next < 1 || WaveSignals.Read(text, next) is not { } said) { return; }
        var wave = WaveSignals.Round(said.Wave, next);
        if (wave < next || (wave > WaveSignals.LastWave && wave > next)) { return; }
        foreach (var other in _votes.Where(v => v.Key.Player == player && v.Value.Wave == wave).Select(v => v.Key).ToList()) { _votes.Remove(other); }
        _votes[(player, said.Signal)] = (wave, ++_order);
        if (sounded) { _heard.Add(said.Signal); }
    }

    /// <summary>
    /// Whether <paramref name="player"/>'s click on <paramref name="wave"/> is to be sent: false when
    /// their vote already says the same, or the same signal is on its way to the server.
    /// </summary>
    public bool Ask(int player, WaveSignal signal, int wave, int next, TimeSpan now)
    {
        var round = WaveSignals.Round(wave, next);
        if (_votes.TryGetValue((player, signal), out var vote) && vote.Wave == round) { return false; }
        if (_asked is { } last && last.Signal == signal && last.Wave == round && now - last.At < InFlight) { return false; }
        _asked = (signal, round, now);
        return true;
    }

    /// <summary>The game is left.</summary>
    public void Left()
    {
        _votes.Clear();
        _heard.Clear();
        _announced.Clear();
        _asked = null;
        Leading = Array.Empty<Lead>();
    }

    /// <summary>Each frame: the votes of the waves fought end. What changed, or null.</summary>
    public Change? Frame(int next, bool fighting)
    {
        if (_votes.Count == 0 && Leading.Count == 0) { return null; }
        foreach (var past in _votes.Where(v => v.Value.Wave < next).Select(v => v.Key).ToList()) { _votes.Remove(past); }
        var was = Leading;
        Leading = Count();
        foreach (var told in _announced.Where(a => !Leading.Any(l => l.Signal == a.Key && l.Wave == a.Value)).Select(a => a.Key).ToList())
        {
            _announced.Remove(told);
        }
        var announce = Leading.Where(l => l.Wave == next && !fighting && !_announced.ContainsKey(l.Signal)).ToList();
        foreach (var lead in announce) { _announced[lead.Signal] = lead.Wave; }
        var sounds = Leading.Where(l => (announce.Contains(l) || !was.Any(l.SameAs)) && !_heard.Contains(l.Signal)).Select(l => Sound(l, next)).Distinct().ToList();
        _heard.Clear();
        if (announce.Count == 0 && was.SequenceEqual(Leading)) { return null; }
        return new Change(Leading, announce.Select(l => l.Signal).ToList(), sounds);
    }

    private IReadOnlyList<Lead> Count() => _votes.GroupBy(v => v.Key.Signal)
        .Select(signal =>
        {
            var wave = signal.GroupBy(v => v.Value.Wave).OrderByDescending(w => w.Count()).ThenBy(w => w.Key).First();
            return (Lead: new Lead(wave.Key, signal.Key, wave.Count()), Latest: wave.Max(v => v.Value.Order));
        })
        .OrderBy(l => l.Lead.Wave).ThenByDescending(l => l.Lead.Votes).ThenByDescending(l => l.Latest)
        .Select(l => l.Lead).ToList();

    // The sounds the game plays for its own signals (HudSounds): its alert for sending now, its
    // affirmative for a later wave and for saving.
    private static string Sound(Lead lead, int next) => lead.Signal switch
    {
        WaveSignal.Expect => "ping-expecting-send",
        WaveSignal.Send when lead.Wave == next => "ping9",
        _ => "ping1",
    };
}
