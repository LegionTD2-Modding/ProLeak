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

    /// <summary>The build phase of the wave after the one playing at <paramref name="now"/>, or null after the last the recording reached.</summary>
    public static long? Next(IReadOnlyList<BoardWave> waves, long now, long first, long last) =>
        Step(waves, now, first, last, +1);

    /// <summary>The build phase of the wave before the one playing, or null in the first wave.</summary>
    public static long? Previous(IReadOnlyList<BoardWave> waves, long now, long first, long last) =>
        Step(waves, now, first, last, -1);

    private static long? Step(IReadOnlyList<BoardWave> waves, long now, long first, long last, int direction)
    {
        var marks = Marks(waves, first, last);
        /// <summary>The phase playing at <paramref name="now"/>: the last mark reached, or the first build phase before any; null without marks.</summary>
        var at = marks.Where(m => m.Tick <= now).LastOrDefault() ?? marks.FirstOrDefault();
        if (at == null) { return null; }
        var target = marks.FirstOrDefault(m => m.Wave == WaveAfter(marks, at.Wave, direction) && m.Fight == at.Fight);
        return target?.Tick;
    }

    private static int WaveAfter(IReadOnlyList<TimelineMark> marks, int wave, int direction)
    {
        var numbers = marks.Select(m => m.Wave).Distinct().OrderBy(n => n).ToList();
        var i = numbers.IndexOf(wave) + direction;
        return i >= 0 && i < numbers.Count ? numbers[i] : int.MinValue;
    }
}
