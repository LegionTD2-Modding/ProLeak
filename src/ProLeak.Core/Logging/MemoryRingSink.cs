using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Logging;

public sealed class MemoryRingSink : ILogSink
{
    private readonly LogRecord[] _items;
    private readonly object _lock = new();
    private long _written;

    public MemoryRingSink(int capacity = 2000) => _items = new LogRecord[capacity];

    public void Write(in LogRecord r)
    {
        lock (_lock)
        {
            _items[_written % _items.Length] = r;
            _written++;
        }
    }

    public IReadOnlyList<LogRecord> Snapshot(string? source = null)
    {
        lock (_lock)
        {
            var count = System.Convert.ToInt32(System.Math.Min(_written, _items.Length));
            var start = _written - count;
            var list = new List<LogRecord>(count);
            for (var i = start; i < _written; i++) { list.Add(_items[i % _items.Length]); }
            return source == null ? list : list.Where(r => r.Source == source).ToList();
        }
    }
}
