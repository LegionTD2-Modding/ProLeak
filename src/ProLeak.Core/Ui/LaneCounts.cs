using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>One kind of fighter on a lane: its icon as it shows now, how many stand there, and whether it starts its line (a fighter of the roll).</summary>
public readonly struct LaneCount
{
    public LaneCount(string type, string icon, int count, bool first)
    {
        Type = type;
        Icon = icon;
        Count = count;
        First = first;
    }

    public string Type { get; }
    public string Icon { get; }
    public int Count { get; }
    public bool First { get; }
}

/// <summary>
/// How many of each kind of fighter stand on a player's lane, in the order of their roll: each
/// fighter of the roll (even with none on the lane), then right after it each of its upgrades on
/// the lane, in the order they upgrade. Kinds on the lane that come from no fighter of the roll
/// follow at the end, in the order they stand on the lane.
/// </summary>
public static class LaneCounts
{
    /// <summary>
    /// The counts for a lane holding <paramref name="towers"/> (each tower's kind and its icon as it
    /// shows), a roll of <paramref name="rolls"/> (kind and icon), and what each kind upgrades to
    /// (<paramref name="upgradesTo"/>).
    /// </summary>
    public static IReadOnlyList<LaneCount> Of(IReadOnlyList<(string Type, string Icon)> rolls, IReadOnlyList<(string Type, string Icon)> towers,
        Func<string, IReadOnlyList<string>> upgradesTo)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var icons = new Dictionary<string, string>(StringComparer.Ordinal);
        var order = new List<string>();
        foreach (var (type, icon) in towers)
        {
            if (!counts.ContainsKey(type))
            {
                counts[type] = 0;
                icons[type] = icon;
                order.Add(type);
            }
            counts[type]++;
        }
        var list = new List<LaneCount>();
        var placed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (root, rollIcon) in rolls)
        {
            if (!placed.Add(root)) { continue; }
            list.Add(new LaneCount(root, icons.TryGetValue(root, out var shown) ? shown : rollIcon, counts.TryGetValue(root, out var n) ? n : 0, first: true));
            // Its upgrades, breadth first, each once: those on the lane.
            var next = new Queue<string>(upgradesTo(root));
            var seen = new HashSet<string>(StringComparer.Ordinal) { root };
            while (next.Count > 0)
            {
                var up = next.Dequeue();
                if (!seen.Add(up)) { continue; }
                if (counts.TryGetValue(up, out var c) && placed.Add(up)) { list.Add(new LaneCount(up, icons[up], c, first: false)); }
                foreach (var further in upgradesTo(up)) { next.Enqueue(further); }
            }
        }
        foreach (var type in order.Where(t => !placed.Contains(t))) { list.Add(new LaneCount(type, icons[type], counts[type], first: true)); }
        return list;
    }
}
