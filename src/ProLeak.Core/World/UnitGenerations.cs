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
    private long _next = 1;

    public UnitGenerations(int size)
    {
        _generation = new long[size];
        _present = new bool[size];
    }

    private bool InRange(short id) => id >= 0 && id < _present.Length;

    public void Observe(short id, bool present)
    {
        if (!InRange(id)) { return; }
        if (present && !_present[id]) { _generation[id] = _next++; }
        _present[id] = present;
    }

    public bool Present(short id) => InRange(id) && _present[id];

    /// <summary>The generation of the unit on <paramref name="id"/>; 0 when none is present.</summary>
    public long Of(short id) => Present(id) ? _generation[id] : 0;

    /// <summary>A new game: every id starts absent.</summary>
    public void Reset()
    {
        System.Array.Clear(_present, 0, _present.Length);
        System.Array.Clear(_generation, 0, _generation.Length);
    }
}
