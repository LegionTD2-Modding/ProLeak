using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Recording;

/// <summary>A point of a recording's timeline: a round's build phase or fight starting.</summary>
public sealed class TimelineMark
{
    public TimelineMark(long tick, int wave, bool fight, int round, int named)
    {
        Tick = tick;
        Wave = wave;
        Fight = fight;
        Round = round;
        Named = named;
    }

    public long Tick { get; }
    /// <summary>The game's wave number, which repeats from wave 21 on.</summary>
    public int Wave { get; }
    /// <summary>Which round of the recording, from 0: one build phase and its fight.</summary>
    public int Round { get; }
    /// <summary>The wave as the game's header names it: wave 21's later rounds count on (22, 23).</summary>
    public int Named { get; }
    /// <summary>The wave's fight starts here; otherwise its build phase.</summary>
    public bool Fight { get; }
}

/// <summary>
/// Where playback can go in a recording: each round's build phase and fight, from the first wave
/// the game played (wave 3 in Mini &amp; Wumbo) to the last the recording reached. A round is one
/// build phase and its fight; from wave 21 the game plays wave 21 again, round after round.
/// </summary>
public static class PlaybackTimeline
{
    /// <summary>Every build phase and fight start within <paramref name="first"/> to <paramref name="last"/>, in time order.</summary>
    public static IReadOnlyList<TimelineMark> Marks(IReadOnlyList<BoardWave> waves, long first, long last)
    {
        var fought = OpenBoard.Fought(waves);
        var marks = new List<TimelineMark>();
        var sudden = 0;
        for (var round = 0; round < fought.Count; round++)
        {
            var w = fought[round];
            // The header adds the sudden deaths so far to wave 21 (HudMasthead, HudApi.GetWaveNumber).
            var named = w.Number == SuddenDeathWave ? w.Number + sudden++ : w.Number;
            marks.Add(new TimelineMark(w.BuildStart, w.Number, false, round, named));
            marks.Add(new TimelineMark(w.WaveStart, w.Number, true, round, named));
        }
        return marks.Where(m => m.Tick <= last).Select(m => m.Tick < first ? new TimelineMark(first, m.Wave, m.Fight, m.Round, m.Named) : m).ToList();
    }

    /// <summary>The wave the game plays again in each sudden death, until a king falls.</summary>
    public const int SuddenDeathWave = 21;

    /// <summary>Where playback has a keyframe, in time order: each phase's start.</summary>
    public static IReadOnlyList<long> Keyframes(IReadOnlyList<BoardWave> waves, long first, long last) =>
        Marks(waves, first, last).Select(m => m.Tick).Distinct().OrderBy(t => t).ToList();

    /// <summary>
    /// The keyframe a jump to <paramref name="target"/> starts from: the start of the phase
    /// holding it (the first phase's before any), or null in a recording without phases.
    /// </summary>
    public static long? KeyframeBefore(IReadOnlyList<BoardWave> waves, long target, long first, long last) =>
        At(waves, target, first, last)?.Tick;

    /// <summary>The round whose fight is the recording's last, or null when it reached none.</summary>
    public static int? LastFightRound(IReadOnlyList<BoardWave> waves, long first, long last) =>
        Marks(waves, first, last).LastOrDefault(m => m.Fight)?.Round;

    /// <summary>The build phase of the round after the one playing at <paramref name="now"/>, or null after the last the recording reached.</summary>
    public static long? Next(IReadOnlyList<BoardWave> waves, long now, long first, long last) =>
        Step(waves, now, first, last, +1);

    /// <summary>The build phase of the round before the one playing, or null in the first.</summary>
    public static long? Previous(IReadOnlyList<BoardWave> waves, long now, long first, long last) =>
        Step(waves, now, first, last, -1);

    /// <summary>The phase playing at <paramref name="now"/>: the last mark reached, or the first build phase before any; null without marks.</summary>
    public static TimelineMark? At(IReadOnlyList<BoardWave> waves, long now, long first, long last)
    {
        var marks = Marks(waves, first, last);
        return marks.LastOrDefault(m => m.Tick <= now) ?? marks.FirstOrDefault();
    }

    /// <summary>
    /// The other phase of the round playing: its fight in its build phase, its build phase in its
    /// fight; null when the recording never reached it.
    /// </summary>
    public static long? OtherPhase(IReadOnlyList<BoardWave> waves, long now, long first, long last) =>
        At(waves, now, first, last) is { } at
            ? Marks(waves, first, last).FirstOrDefault(m => m.Round == at.Round && m.Fight != at.Fight)?.Tick
            : null;

    /// <summary>
    /// A round's fight, from its start to the next build phase (or the recording's end); null when
    /// the recording never reached it.
    /// </summary>
    public static (long Start, long End)? Fight(IReadOnlyList<BoardWave> waves, int round, long first, long last)
    {
        var marks = Marks(waves, first, last);
        if (marks.FirstOrDefault(m => m.Fight && m.Round == round) is not { } fight) { return null; }
        var end = marks.FirstOrDefault(m => !m.Fight && m.Tick > fight.Tick)?.Tick ?? last;
        return (fight.Tick, end);
    }

    private static long? Step(IReadOnlyList<BoardWave> waves, long now, long first, long last, int direction)
    {
        var marks = Marks(waves, first, last);
        if (At(waves, now, first, last) is not { } at) { return null; }
        return marks.FirstOrDefault(m => m.Round == at.Round + direction && !m.Fight)?.Tick;
    }
}

/// <summary>
/// Going back in a recording starts it again: the game leaves the replay, and once it is back in
/// its menus the replay is joined again. A game that never gets back is given up on.
/// </summary>
public static class PlaybackRestart
{
    /// <summary>How long the game may take to get back to its menus.</summary>
    public const long GiveUpAfterMillis = 30000;

    public enum Step
    {
        Wait,
        Join,
        GiveUp,
    }

    /// <summary>What to do with the game's view <paramref name="view"/>, <paramref name="waited"/> ms after leaving.</summary>
    public static Step Next(string? view, long waited)
    {
        if (!string.IsNullOrEmpty(view) && view != "game" && view != "loading") { return Step.Join; }
        return waited >= GiveUpAfterMillis ? Step.GiveUp : Step.Wait;
    }
}
