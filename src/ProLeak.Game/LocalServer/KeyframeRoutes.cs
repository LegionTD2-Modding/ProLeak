using System.Collections.Generic;

namespace ProLeak.Game.LocalServer;

/// <summary>Keyframes routed one by one (each to the clients that see its unit), as each client's batches.</summary>
internal static class KeyframeRoutes
{
    /// <summary>Each client's keyframes in the order they came; clients in the order they first appear.</summary>
    public static IReadOnlyList<(ushort Connection, List<T> Items)> PerClient<T>(IEnumerable<(T Item, IReadOnlyList<ushort> To)> routed)
    {
        var shares = new List<(ushort Connection, List<T> Items)>();
        var at = new Dictionary<ushort, int>();
        foreach (var (item, to) in routed)
        {
            foreach (var c in to)
            {
                if (!at.TryGetValue(c, out var i))
                {
                    i = at[c] = shares.Count;
                    shares.Add((c, new List<T>()));
                }
                shares[i].Items.Add(item);
            }
        }
        return shares;
    }
}
