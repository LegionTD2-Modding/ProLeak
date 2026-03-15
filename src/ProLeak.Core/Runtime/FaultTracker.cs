using System;
using System.Collections.Generic;

namespace ProLeak.Core.Runtime;

public sealed class FaultTracker
{
    private readonly IClock _clock;
    private readonly int _threshold;
    private readonly TimeSpan _window;
    private readonly Dictionary<string, Queue<TimeSpan>> _hits = new(StringComparer.Ordinal);
    private readonly object _lock = new();

    public IClock Clock => _clock;

    public FaultTracker(IClock clock, int threshold = 5, TimeSpan? window = null)
    {
        _clock = clock;
        _threshold = threshold;
        _window = window ?? TimeSpan.FromSeconds(10);
    }

    public bool Record(string owner)
    {
        lock (_lock)
        {
            var now = _clock.Now;
            if (!_hits.TryGetValue(owner, out var q)) { _hits[owner] = q = new Queue<TimeSpan>(); }
            q.Enqueue(now);
            while (q.Count > 0 && now - q.Peek() > _window) { q.Dequeue(); }
            return q.Count >= _threshold;
        }
    }

    public void Reset(string owner)
    {
        lock (_lock) { _hits.Remove(owner); }
    }
}
