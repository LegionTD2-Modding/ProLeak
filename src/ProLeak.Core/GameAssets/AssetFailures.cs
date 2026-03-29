using System;
using System.Collections.Generic;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// The game paths that failed to load ahead, with why. The game loads a path once per session,
/// so a plugin that registers a failed path again (reloaded, or turned on again) hears of the
/// failure again rather than loading as if the path were there. Main thread.
/// </summary>
public sealed class AssetFailures
{
    private readonly Dictionary<string, string> _failed = new(StringComparer.Ordinal);
    private readonly Queue<(string Path, string Reason)> _again = new();

    /// <summary>A path failed to load, for <paramref name="reason"/>.</summary>
    public void Failed(string path, string reason) => _failed[path] = reason;

    /// <summary>Paths a plugin registers: those that failed before are told again at the next <see cref="Drain"/>.</summary>
    public void Asked(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            if (_failed.TryGetValue(path, out var reason)) { _again.Enqueue((path, reason)); }
        }
    }

    /// <summary>The failures to tell again, each once.</summary>
    public IReadOnlyList<(string Path, string Reason)> Drain()
    {
        var all = _again.ToArray();
        _again.Clear();
        return all;
    }
}
