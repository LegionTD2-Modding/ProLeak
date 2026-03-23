using System;
using System.Collections.Generic;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// The screen that covers the game while the assets plugins registered load: it opens with the
/// first path given, counts every path given until all of them have loaded, then closes and
/// starts its count again.
/// </summary>
public sealed class PrecacheScreen
{
    private readonly HashSet<string> _left = new(StringComparer.Ordinal);
    private int _total;
    private (bool Shown, int Done, int Total) _told = (false, 0, 0);

    /// <summary>A path to wait for; one already waited for counts once.</summary>
    public void Add(string path)
    {
        if (_left.Add(path)) { _total++; }
    }

    /// <summary>A path has loaded (or failed to).</summary>
    public void Done(string path) => _left.Remove(path);

    /// <summary>The screen as it is now (shown, paths loaded, paths in all), or null when it is as last told.</summary>
    public (bool Shown, int Done, int Total)? Changed()
    {
        var now = _left.Count > 0 ? (true, _total - _left.Count, _total) : (false, 0, 0);
        if (_left.Count == 0) { _total = 0; }
        if (now == _told) { return null; }
        _told = now;
        return now;
    }
}
