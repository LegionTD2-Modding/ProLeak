using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// What a team's signals agree on: each is a vote for a wave (<see cref="WaveSignals"/>). A player
/// has one vote for each signal, moved by their next one, and one signal for a wave, replaced by
/// another on it. The wave with the most votes leads, the nearest one on a tie, with the signal
/// most of its votes say, the latest on a tie. A wave's votes end as its fight begins.
/// </summary>
public sealed class WaveVotes
{
    /// <summary>The wave the team's votes lead to: its number (22 and up in sudden death), the signal and how many votes it has.</summary>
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

    /// <summary>What a frame changed: the lead (null: no votes left), and whether it is announced or sounds.</summary>
    public readonly struct Change
    {
        public Change(Lead? now, bool announce, string? sound)
        {
            Now = now;
            Announce = announce;
            Sound = sound;
        }

        public Lead? Now { get; }

        /// <summary>The lead's wave is the one being built for: its signal shows in full, once.</summary>
        public bool Announce { get; }

        /// <summary>The game's sound to play, or null when there is none or the game has just played it.</summary>
        public string? Sound { get; }
    }

    private readonly Dictionary<(int Player, WaveSignal Signal), (int Wave, int Order)> _votes = new();
    private int _order;
    private bool _heard;
    private Lead? _lead;
    private Lead? _announced;

    /// <summary>The wave the votes lead to, as of the last <see cref="Frame"/>.</summary>
    public Lead? Leading => _lead;

    /// <summary>
    /// A message of a player of the team. <paramref name="next"/> is the next wave to fight (22 and up
    /// in sudden death), <paramref name="sounded"/> whether the game plays a sound for the message.
    /// </summary>
    public void Heard(int player, string? text, int next, bool sounded)
    {
        if (next < 1 || WaveSignals.Read(text, next) is not { } said) { return; }
        var wave = said.Wave == WaveSignals.LastWave && next > WaveSignals.LastWave ? next : said.Wave;
        if (wave < next || (wave > WaveSignals.LastWave && wave > next)) { return; }
        foreach (var other in _votes.Where(v => v.Key.Player == player && v.Value.Wave == wave).Select(v => v.Key).ToList()) { _votes.Remove(other); }
        _votes[(player, said.Signal)] = (wave, ++_order);
        _heard |= sounded;
    }

    /// <summary>The game is left.</summary>
    public void Left()
    {
        _votes.Clear();
        _lead = null;
        _announced = null;
        _heard = false;
    }

    /// <summary>Each frame: the votes of the waves fought end. What changed, or null.</summary>
    public Change? Frame(int next, bool fighting)
    {
        foreach (var past in _votes.Where(v => v.Value.Wave < next).Select(v => v.Key).ToList()) { _votes.Remove(past); }
        var was = _lead;
        _lead = Count();
        var announce = _lead is { } lead && lead.Wave == next && !fighting && !(_announced is { } told && told.SameAs(lead));
        if (announce) { _announced = _lead; }
        var moved = _lead is { } now && !(was is { } before && before.SameAs(now));
        var sounded = _heard;
        _heard = false;
        if (!announce && Nullable.Equals(was, _lead)) { return null; }
        return new Change(_lead, announce, (announce || moved) && !sounded ? Sound(_lead!.Value, next) : null);
    }

    private Lead? Count()
    {
        if (_votes.Count == 0) { return null; }
        var wave = _votes.Values.GroupBy(v => v.Wave).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First();
        var signal = _votes.Where(v => v.Value.Wave == wave.Key).GroupBy(v => v.Key.Signal)
            .OrderByDescending(g => g.Count()).ThenByDescending(g => g.Max(v => v.Value.Order)).First().Key;
        return new Lead(wave.Key, signal, wave.Count());
    }

    // The sounds the game plays for its own signals (HudSounds): its alert for sending now, its
    // affirmative for a later wave and for saving.
    private static string Sound(Lead lead, int next) => lead.Signal switch
    {
        WaveSignal.Expect => "ping-expecting-send",
        WaveSignal.Send when lead.Wave == next => "ping9",
        _ => "ping1",
    };
}
