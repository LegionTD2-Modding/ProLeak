using System;
using System.Linq;

namespace ProLeak.Core.Recording;

/// <summary>
/// How fast a jump plays on to its point (<see cref="PlaybackSeek"/>'s hold). It starts at the
/// fastest rate. While the game's frames run long (a crowded fight to simulate several times
/// over), the rate halves, down to <see cref="Least"/>; while they run short, it doubles back.
/// The game draws smoothly meanwhile, the loading spinner with it, at the fastest rate it can.
/// It reads the middle of the last few frames, so one long frame (a collection) changes nothing,
/// and a change waits <see cref="SettleMillis"/> after the last for the frames to show it. How
/// long a frame may run is the <see cref="CatchUp"/> the hold began with.
/// </summary>
public sealed class HoldPace
{
    public const float Least = 1f;

    /// <summary>
    /// <see cref="CatchUp.Smooth"/>: a middle frame longer than this halves the rate; one shorter
    /// than <see cref="ShortMillis"/> doubles it.
    /// </summary>
    public const double LongMillis = 45;

    public const double ShortMillis = 22;

    public const long SettleMillis = 300;

    // The last frames read, the oldest replaced first.
    private const int Frames = 9;

    private readonly float _fastest;
    private readonly double[] _frames = new double[Frames];
    private int _next;
    private long _changed;

    public HoldPace(float fastest)
    {
        _fastest = fastest;
        Rate = fastest;
    }

    /// <summary>The rate the hold plays at.</summary>
    public float Rate { get; private set; }

    /// <summary>
    /// A hold begins at <paramref name="now"/>: at the fastest rate, or once as fast for
    /// <see cref="CatchUp.Normal"/>.
    /// </summary>
    public void Begin(long now)
    {
        Rate = _fastest;
        for (var i = 0; i < Frames; i++) { _frames[i] = ShortMillis; }
        _changed = now;
    }

    /// <summary>A frame of <paramref name="frameMillis"/> ended at <paramref name="now"/>: whether <see cref="Rate"/> changed.</summary>
    public bool Next(double frameMillis, long now)
    {
        _frames[_next] = frameMillis;
        _next = (_next + 1) % Frames;
        if (now - _changed < SettleMillis) { return false; }
        var middle = _frames.OrderBy(f => f).ElementAt(Frames / 2);
        var rate = middle > LongMillis ? Math.Max(Least, Rate / 2) : middle < ShortMillis ? Math.Min(_fastest, Rate * 2) : Rate;
        if (rate == Rate) { return false; }
        Rate = rate;
        _changed = now;
        return true;
    }
}
