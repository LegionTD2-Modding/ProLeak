using System;

namespace ProLeak.Core.World;

/// <summary>
/// Tells one unit from the next unit the game puts on the same id. A unit is born when its id is
/// seen present after being absent, and keeps its generation while it stays present, through
/// upgrades and a wave that hides its tower. The game rebuilds a unit it upgrades or downgrades,
/// so an id back within <c>graceFrames</c> with a related type (the same type, or one step up or
/// down its upgrade chain) is still the same unit, unless it died or was sold in between
/// (<see cref="End"/>). Fed by a scan of the unit table every frame of a game. Main thread.
/// </summary>
public sealed class UnitGenerations
{
    private readonly long[] _generation;
    private readonly bool[] _present;
    private readonly bool[] _ended;
    private readonly long[] _absentSince;
    private readonly string[] _type;
    private readonly int _graceFrames;
    private readonly Func<string, string, bool> _related;
    private long _next = 1;

    /// <param name="related">True when two unit types are one unit before and after an upgrade or downgrade.</param>
    public UnitGenerations(int size, int graceFrames = 60, Func<string, string, bool>? related = null)
    {
        _generation = new long[size];
        _present = new bool[size];
        _ended = new bool[size];
        _absentSince = new long[size];
        _type = new string[size];
        _graceFrames = graceFrames;
        _related = related ?? ((a, b) => a == b);
    }

    private bool InRange(short id) => id >= 0 && id < _present.Length;

    public void Observe(short id, bool present, string type, long frame)
    {
        if (!InRange(id)) { return; }
        if (present && !_present[id])
        {
            var same = _generation[id] != 0 && !_ended[id] && frame - _absentSince[id] <= _graceFrames
                       && _type[id] != null && _related(_type[id], type);
            if (!same) { _generation[id] = _next++; }
            _ended[id] = false;
        }
        else if (!present && _present[id])
        {
            _absentSince[id] = frame;
        }
        if (present) { _type[id] = type; }
        _present[id] = present;
    }

    /// <summary>The unit on <paramref name="id"/> died or was sold: the next unit there is a new one.</summary>
    public void End(short id)
    {
        if (InRange(id)) { _ended[id] = true; }
    }

    public bool Present(short id) => InRange(id) && _present[id];

    /// <summary>The generation of the unit on <paramref name="id"/>; 0 when none is present.</summary>
    public long Of(short id) => Present(id) ? _generation[id] : 0;

    /// <summary>A new game: every id starts absent.</summary>
    public void Reset()
    {
        Array.Clear(_present, 0, _present.Length);
        Array.Clear(_generation, 0, _generation.Length);
        Array.Clear(_ended, 0, _ended.Length);
        Array.Clear(_type, 0, _type.Length);
    }
}
