using System.Collections.Generic;

namespace ProLeak.Core.World;

/// <summary>
/// The other team's last build, as the game's scoreboard shows it under Tab (Scoreboard): each
/// fighter the last fight started with, at the spot it was created on, those that fell in the
/// fight included. A fight's start clears it; the fighters synced within 3 s of that fight's first
/// sync make it up, as the game's towers turn into them.
/// </summary>
public sealed class LastBuild
{
    /// <summary>How long after a fight's first sync its fighters still join the build, in milliseconds.</summary>
    public const long Window = 3000;

    private readonly Dictionary<short, Placed> _units = new();
    private long _first;

    /// <summary>One fighter of the build: its unit, type and build spot.</summary>
    public readonly struct Placed
    {
        public Placed(short unit, string type, float x, float z)
        {
            Unit = unit;
            Type = type;
            X = x;
            Z = z;
        }

        public short Unit { get; }
        public string Type { get; }
        public float X { get; }
        public float Z { get; }
    }

    /// <summary>The build's fighters, in the order they joined.</summary>
    public IReadOnlyCollection<Placed> Units => _units.Values;

    /// <summary>A fight starts: the build is made again.</summary>
    public void FightStarted()
    {
        _first = 0;
        _units.Clear();
    }

    /// <summary>
    /// The game synced one of the other team's fighters at <paramref name="tick"/>; whether it
    /// joins the build (or takes its place again, at the spot given).
    /// </summary>
    public bool Synced(short unit, string type, float x, float z, long tick)
    {
        if (_first != 0 && _first < tick - Window) { return false; }
        if (_first == 0) { _first = tick; }
        _units.Remove(unit);
        _units[unit] = new Placed(unit, type, x, z);
        return true;
    }
}
