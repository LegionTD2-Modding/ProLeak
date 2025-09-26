using System.Collections.Generic;

namespace ProLeak.Core.Curated;

/// <summary>
/// Decides when unit.built fires. The game announces a tower when it is placed and again whenever
/// its model is created (after an upgrade or a reload), so a tower is announced once while it
/// lives: until it is sold or removed, or a new game starts.
/// </summary>
public sealed class TowerLedger
{
    private readonly object _lock = new();
    private readonly HashSet<short> _towers = new();
    private object? _game;

    /// <summary>True when this is a new tower; <paramref name="game"/> changes with each game.</summary>
    public bool Announce(short unit, object game)
    {
        lock (_lock)
        {
            if (!ReferenceEquals(game, _game))
            {
                _towers.Clear();
                _game = game;
            }
            return _towers.Add(unit);
        }
    }

    public void Removed(short unit)
    {
        lock (_lock) { _towers.Remove(unit); }
    }
}
