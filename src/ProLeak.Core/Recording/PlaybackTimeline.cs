using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Recording;

/// <summary>A point of a recording's timeline: a wave's build phase or fight starting.</summary>
public sealed class TimelineMark
{
    public TimelineMark(long tick, int wave, bool fight)
    {
        Tick = tick;
        Wave = wave;
        Fight = fight;
    }

    public long Tick { get; }
    public int Wave { get; }
    /// <summary>The wave's fight starts here; otherwise its build phase.</summary>
    public bool Fight { get; }
}

/// <summary>
/// Where playback can go in a recording: each wave's build phase and fight, from the first wave
/// the game played (wave 3 in Mini &amp; Wumbo) to the last the recording reached.
/// </summary>
public static class PlaybackTimeline
{
    /// <summary>Every build phase and fight start within <paramref name="first"/> to <paramref name="last"/>, in time order.</summary>
    public static IReadOnlyList<TimelineMark> Marks(IReadOnlyList<BoardWave> waves, long first, long last) =>
        OpenBoard.Fought(waves).SelectMany(w => new[] { new TimelineMark(w.BuildStart, w.Number, false), new TimelineMark(w.WaveStart, w.Number, true) })
            .Where(m => m.Tick <= last).Select(m => m.Tick < first ? new TimelineMark(first, m.Wave, m.Fight) : m).ToList();

    /// <summary>
    /// How long a build phase's start takes to settle: the towers are shown again, their flags
    /// first, then a full sync a few hundred milliseconds later. A jump to a build phase lands
    /// this far in.
    /// </summary>
    public const long BuildSettleMillis = 1000;

    /// <summary>
    /// Where playback can jump to, in time order: each phase's start, a build phase's once its
    /// towers are shown again (<see cref="BuildSettleMillis"/> in, at most <paramref name="last"/>).
    /// </summary>
    public static IReadOnlyList<long> Keyframes(IReadOnlyList<BoardWave> waves, long first, long last) =>
        Marks(waves, first, last).Select(m => KeyframeOf(m, last)).Distinct().OrderBy(t => t).ToList();

    /// <summary>
    /// The keyframe a jump to <paramref name="target"/> starts from: the start of the phase
    /// holding it (the first phase's before any), or null in a recording without phases.
    /// </summary>
    public static long Keyframe(IReadOnlyList<BoardWave> waves, long target, long first, long last) =>
        At(waves, target, first, last) is { } phase ? KeyframeOf(phase, last) : target;

    private static long KeyframeOf(TimelineMark m, long last) => m.Fight ? m.Tick : Math.Min(last, m.Tick + BuildSettleMillis);

    /// <summary>The build phase of the wave after the one playing at <paramref name="now"/>, or null after the last the recording reached.</summary>
    public static long? Next(IReadOnlyList<BoardWave> waves, long now, long first, long last) =>
        Step(waves, now, first, last, +1);

    /// <summary>The build phase of the wave before the one playing, or null in the first wave.</summary>
    public static long? Previous(IReadOnlyList<BoardWave> waves, long now, long first, long last) =>
        Step(waves, now, first, last, -1);

    /// <summary>The phase playing at <paramref name="now"/>: the last mark reached, or the first build phase before any; null without marks.</summary>
    public static TimelineMark? At(IReadOnlyList<BoardWave> waves, long now, long first, long last)
    {
        var marks = Marks(waves, first, last);
        return marks.LastOrDefault(m => m.Tick <= now) ?? marks.FirstOrDefault();
    }

    /// <summary>
    /// The other phase of the wave playing: its fight in its build phase, its build phase in its
    /// fight; null when the recording never reached it.
    /// </summary>
    public static long? OtherPhase(IReadOnlyList<BoardWave> waves, long now, long first, long last) =>
        At(waves, now, first, last) is { } at
            ? Marks(waves, first, last).FirstOrDefault(m => m.Wave == at.Wave && m.Fight != at.Fight)?.Tick
            : null;

    /// <summary>
    /// A wave's fight, from its start to the next build phase (or the recording's end); null when
    /// the recording never reached it.
    /// </summary>
    public static (long Start, long End)? Fight(IReadOnlyList<BoardWave> waves, int wave, long first, long last)
    {
        var marks = Marks(waves, first, last);
        if (marks.FirstOrDefault(m => m.Fight && m.Wave == wave) is not { } fight) { return null; }
        var end = marks.FirstOrDefault(m => !m.Fight && m.Tick > fight.Tick)?.Tick ?? last;
        return (fight.Tick, end);
    }

    private static long? Step(IReadOnlyList<BoardWave> waves, long now, long first, long last, int direction)
    {
        var marks = Marks(waves, first, last);
        if (At(waves, now, first, last) is not { } at) { return null; }
        return marks.FirstOrDefault(m => m.Wave == WaveAfter(marks, at.Wave, direction) && !m.Fight)?.Tick;
    }

    private static int WaveAfter(IReadOnlyList<TimelineMark> marks, int wave, int direction)
    {
        var numbers = marks.Select(m => m.Wave).Distinct().OrderBy(n => n).ToList();
        var i = numbers.IndexOf(wave) + direction;
        return i >= 0 && i < numbers.Count ? numbers[i] : int.MinValue;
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
