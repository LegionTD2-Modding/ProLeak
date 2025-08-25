using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

public sealed class NameplateRegistry
{
    private readonly object _lock = new();
    private readonly Dictionary<long, (string Owner, short Unit)> _plates = new();
    private long _next;

    public long Add(string owner, short unit, string text, string style)
    {
        lock (_lock)
        {
            var h = ++_next;
            _plates[h] = (owner, unit);
            return h;
        }
    }

    public bool Remove(long handle)
    {
        lock (_lock) { return _plates.Remove(handle); }
    }

    public IReadOnlyList<long> OnUnitDied(short unit)
    {
        lock (_lock)
        {
            var gone = _plates.Where(kv => kv.Value.Unit == unit).Select(kv => kv.Key).ToList();
            foreach (var h in gone) { _plates.Remove(h); }
            return gone;
        }
    }

    public IReadOnlyList<long> OwnedBy(string owner)
    {
        lock (_lock) { return _plates.Where(kv => kv.Value.Owner == owner).Select(kv => kv.Key).ToList(); }
    }
}
