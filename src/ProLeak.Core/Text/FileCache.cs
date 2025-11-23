using System;
using System.Collections.Generic;
using System.IO;

namespace ProLeak.Core.Text;

/// <summary>
/// What a data file (or a folder of them) reads as, read once per path and kept in memory for the
/// life of the process; game data does not change while the game runs. A read that throws is not
/// kept.
/// </summary>
public sealed class FileCache<T> where T : class
{
    private readonly object _lock = new();
    private readonly Func<string, T> _load;
    private readonly Dictionary<string, T> _entries = new(StringComparer.Ordinal);

    public FileCache(Func<string, T> load) => _load = load;

    public T Get(string path)
    {
        var full = Path.GetFullPath(path);
        lock (_lock)
        {
            if (_entries.TryGetValue(full, out var value)) { return value; }
            value = _load(full);
            _entries[full] = value;
            return value;
        }
    }
}
