using System;
using System.Linq;

namespace ProLeak.Core.Recording;

/// <summary>
/// How hard a replay jump catches up with its point (<c>replay_catch_up:</c>): from not at all
/// (the watcher's own speed) to the fastest rate whatever the frames. In between, the longer the
/// game's frames may run before the rate drops.
/// </summary>
public enum CatchUp { Normal, Smooth, Balanced, Fast, Fastest }

public static class CatchUps
{
    /// <summary>The level of its lower-case name (<c>replay_catch_up:</c>), or null.</summary>
    public static CatchUp? Parse(string? name) => name switch
    {
        "normal" => CatchUp.Normal,
        "smooth" => CatchUp.Smooth,
        "balanced" => CatchUp.Balanced,
        "fast" => CatchUp.Fast,
        "fastest" => CatchUp.Fastest,
        _ => null,
    };

    /// <summary>Its lower-case name.</summary>
    public static string Name(CatchUp level) => level.ToString().ToLowerInvariant();
}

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
    private float _top;
    private double _long = LongMillis;
    private double _short = ShortMillis;

    public HoldPace(float fastest)
    {
        _fastest = fastest;
        _top = fastest;
        Rate = fastest;
    }

    /// <summary>The rate the hold plays at.</summary>
    public float Rate { get; private set; }

    /// <summary>
    /// A hold begins at <paramref name="now"/>: at the fastest rate, or once as fast for
    /// <see cref="CatchUp.Normal"/>.
    /// </summary>
    public void Begin(long now, CatchUp catchUp = CatchUp.Smooth)
    {
        _top = catchUp == CatchUp.Normal ? Least : _fastest;
        (_long, _short) = catchUp switch
        {
            CatchUp.Balanced => (70.0, 35.0),
            CatchUp.Fast => (110.0, 55.0),
            CatchUp.Fastest => (double.PositiveInfinity, double.PositiveInfinity),
            _ => (LongMillis, ShortMillis),
        };
        Rate = _top;
        for (var i = 0; i < Frames; i++) { _frames[i] = _short; }
        _changed = now;
    }

    /// <summary>A frame of <paramref name="frameMillis"/> ended at <paramref name="now"/>: whether <see cref="Rate"/> changed.</summary>
    public bool Next(double frameMillis, long now)
    {
        _frames[_next] = frameMillis;
        _next = (_next + 1) % Frames;
        if (now - _changed < SettleMillis) { return false; }
        var middle = _frames.OrderBy(f => f).ElementAt(Frames / 2);
        var rate = middle > _long ? Math.Max(Least, Rate / 2) : middle < _short ? Math.Min(_top, Rate * 2) : Rate;
        if (rate == Rate) { return false; }
        Rate = rate;
        _changed = now;
        return true;
    }
}
