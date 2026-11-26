using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.World;

/// <summary>
/// A lane's result on a wave, as the overview marks it on the ground: its leaked percent, and
/// whether it is a pro leak, or a clear (the server's 0, sent when the lane killed the whole wave
/// before any of it leaked).
/// </summary>
public readonly struct LaneLeak
{
    public LaneLeak(ushort player, int wave, float percent)
    {
        Player = player;
        Wave = wave;
        Percent = percent;
    }

    public ushort Player { get; }
    public int Wave { get; }
    public float Percent { get; }

    /// <summary>The lane cleared the wave.</summary>
    public bool Cleared => Percent <= 0f;

    /// <summary>A leak the game's in-game coach calls a pro leak: 17% of the wave or less.</summary>
    public bool Pro => !Cleared && Percent <= LaneLeaks.ProLeakMost;
}

/// <summary>
/// The leaks and clears of the wave playing, each told once, as the game learns of them. A wave the
/// game forgets (a replay gone back before its fight) is told again when it ends again.
/// </summary>
public sealed class LaneLeaks
{
    /// <summary>The largest leak the game's in-game coach praises as a pro leak, in percent.</summary>
    public const float ProLeakMost = 17f;

    private readonly HashSet<(ushort Player, int Wave)> _told = new();

    /// <summary>
    /// The leaks and clears not told yet: <paramref name="leaked"/> holds each player's leaked
    /// percent per wave as the game has it (0 for a clear); only <paramref name="wave"/>'s count.
    /// Players sharing a lane (<paramref name="lead"/> gives each the lowest slot building there)
    /// count as one, told once all of them have their result, with the average of their percents
    /// (each fights a wave of the same bounty) under the lead's slot.
    /// </summary>
    public IReadOnlyList<LaneLeak> Fresh(int wave, IReadOnlyDictionary<ushort, IReadOnlyDictionary<int, float>> leaked, Func<ushort, ushort>? lead = null)
    {
        lead ??= p => p;
        _told.RemoveWhere(k => !leaked.TryGetValue(k.Player, out var waves) || !waves.ContainsKey(k.Wave));
        var fresh = new List<LaneLeak>();
        foreach (var lane in leaked.Keys.GroupBy(lead).OrderBy(g => g.Key))
        {
            var percents = new List<float>();
            foreach (var p in lane)
            {
                if (leaked[p].TryGetValue(wave, out var percent)) { percents.Add(percent); }
            }
            if (percents.Count < lane.Count() || percents.Count == 0 || !_told.Add((lane.Key, wave))) { continue; }
            fresh.Add(new LaneLeak(lane.Key, wave, percents.Average()));
        }
        return fresh;
    }

    /// <summary>Marks every leak the game holds as told, without telling it: what a jump passes over.</summary>
    public void Skip(IReadOnlyDictionary<ushort, IReadOnlyDictionary<int, float>> leaked)
    {
        foreach (var kv in leaked)
        {
            foreach (var w in kv.Value.Keys) { _told.Add((kv.Key, w)); }
        }
    }

    public void Clear() => _told.Clear();
}
