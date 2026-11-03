using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// Unit panels kept under handles. A panel taken to follow its unit is taken again when the unit
/// leaves the game (it dies or the game hides it), so it shows the unit as it last was there; a
/// take that fails then keeps the panel it had. Main thread.
/// </summary>
public sealed class KeptPanels<T> where T : class
{
    private readonly Func<short, T?> _take;
    private readonly Dictionary<long, (short Unit, bool Follow, T Panel)> _kept = new();
    private long _next;

    /// <param name="take">The unit's panel as the game would show it now, or null.</param>
    public KeptPanels(Func<short, T?> take) => _take = take;

    /// <summary>The handle of the unit's panel as it is now; 0 when the game does not hold the unit.</summary>
    public long Take(short unit, bool follow)
    {
        if (_take(unit) is not { } panel) { return 0; }
        _kept[++_next] = (unit, follow, panel);
        return _next;
    }

    public T? Get(long handle) => _kept.TryGetValue(handle, out var kept) ? kept.Panel : null;

    public void Drop(long handle) => _kept.Remove(handle);

    /// <summary>The unit is leaving the game: each panel that follows it is taken one last time.</summary>
    public void Leaving(short unit)
    {
        foreach (var handle in _kept.Where(k => k.Value.Follow && k.Value.Unit == unit).Select(k => k.Key).ToList())
        {
            _kept[handle] = (unit, false, _take(unit) ?? _kept[handle].Panel);
        }
    }
}
