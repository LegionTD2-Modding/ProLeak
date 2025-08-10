using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Runtime;

public sealed class Debouncer
{
    private readonly IClock _clock;
    private readonly TimeSpan _quiet;
    private readonly Dictionary<string, TimeSpan> _last = new(StringComparer.Ordinal);
    private readonly object _lock = new();

    public Debouncer(IClock clock, TimeSpan quiet)
    {
        _clock = clock;
        _quiet = quiet;
    }

    public void Touch(string key)
    {
        lock (_lock) { _last[key] = _clock.Now; }
    }

    public IReadOnlyList<string> Due()
    {
        lock (_lock)
        {
            var now = _clock.Now;
            var due = _last.Where(kv => now - kv.Value >= _quiet).Select(kv => kv.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
            foreach (var k in due) { _last.Remove(k); }
            return due;
        }
    }
}
