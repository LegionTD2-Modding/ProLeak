using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.World;

/// <summary>
/// The other team's placed fighters made to stand on this client during a build phase. The fog
/// keeps them from the client, which gets only the wave fighters that fight for them, each naming
/// its placed fighter in its first sync of the fight. A stand-in is that placed fighter, made from
/// that sync on its build spot, as the game makes a unit the server sends. This book keeps the
/// syncs and the stand-ins; the game side writes the units. Main thread.
/// </summary>
/// <typeparam name="TSync">A wave fighter's sync, as the game read it.</typeparam>
public sealed class StandInBook<TSync> where TSync : class
{
    // The current fight's wave fighters of the other team, by fighter id: the placed fighter each
    // fights for and its first sync of the fight.
    private readonly Dictionary<short, (short Placed, TSync Sync)> _fought = new();
    // Each stand-in on the client, by placed fighter id, and the owners that asked for it.
    private readonly Dictionary<short, HashSet<string>> _standing = new();

    /// <summary>A wave fighter of the other team came into this fight, fighting for <paramref name="placed"/>.</summary>
    public void Fought(short fighter, short placed, TSync sync)
    {
        if (fighter < 0 || placed < 0 || fighter == placed) { return; }
        if (!_fought.ContainsKey(fighter)) { _fought[fighter] = (placed, sync); }
    }

    /// <summary>
    /// A fight begins: the server sends the new wave fighters, and the placed fighters they fight
    /// for leave the board. Gives the stand-ins to take away.
    /// </summary>
    public IReadOnlyList<short> FightBegins()
    {
        _fought.Clear();
        return Clear();
    }

    /// <summary>
    /// The placed fighter <paramref name="fighter"/> fought for, to stand for <paramref name="owner"/>,
    /// and its sync when the client must be sent it (null when it stands already). Null when this
    /// fight's syncs hold no such fighter, or the client holds the placed fighter itself.
    /// </summary>
    /// <param name="held">Whether the client holds a living unit on a slot.</param>
    public (short Placed, TSync? Sync)? Stand(short fighter, string owner, Func<short, bool> held)
    {
        if (!_fought.TryGetValue(fighter, out var f)) { return null; }
        if (_standing.TryGetValue(f.Placed, out var owners))
        {
            owners.Add(owner);
            return (f.Placed, null);
        }
        if (held(f.Placed)) { return null; }
        _standing[f.Placed] = new HashSet<string>(StringComparer.Ordinal) { owner };
        return (f.Placed, f.Sync);
    }

    /// <summary><paramref name="owner"/> lets go of a stand-in: true when no owner keeps it and it must go.</summary>
    public bool Release(short placed, string owner)
    {
        if (!_standing.TryGetValue(placed, out var owners) || !owners.Remove(owner) || owners.Count > 0) { return false; }
        _standing.Remove(placed);
        return true;
    }

    /// <summary>Whether the unit is a stand-in on the client now.</summary>
    public bool Stands(short unit) => _standing.ContainsKey(unit);

    /// <summary>Whether any of <paramref name="units"/> is a stand-in.</summary>
    public bool StandsAny(IEnumerable<short> units) => _standing.Count > 0 && units.Any(Stands);

    /// <summary>A new game, or none: every sync and stand-in is forgotten. Gives the stand-ins to take away.</summary>
    public IReadOnlyList<short> Reset()
    {
        _fought.Clear();
        return Clear();
    }

    private IReadOnlyList<short> Clear()
    {
        var gone = _standing.Keys.OrderBy(u => u).ToList();
        _standing.Clear();
        return gone;
    }
}
