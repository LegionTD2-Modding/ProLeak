using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

public sealed class NameplateRegistry
{
    private readonly object _lock = new();
    private readonly Dictionary<long, Plate> _plates = new();
    private long _next;

    private sealed class Plate
    {
        public Plate(string owner, short unit, string text, bool nameSuffix)
        {
            Owner = owner;
            Unit = unit;
            Text = text;
            NameSuffix = nameSuffix;
        }

        public string Owner { get; }
        public short Unit { get; }
        public string Text { get; set; }
        public bool NameSuffix { get; }

        /// <summary>Made before the unit appeared; its first activation adopts it.</summary>
        public bool Pending { get; set; }
    }

    public long Add(string owner, short unit, string text, string style, bool nameSuffix = false, bool pending = false)
    {
        lock (_lock)
        {
            var h = ++_next;
            _plates[h] = new Plate(owner, unit, text, nameSuffix) { Pending = pending };
            return h;
        }
    }

    public void SetText(long handle, string text)
    {
        lock (_lock)
        {
            if (_plates.TryGetValue(handle, out var p)) { p.Text = text; }
        }
    }

    /// <summary>
    /// The game's name for a selected unit, with the text of the oldest name-suffix plate on it (or
    /// on <paramref name="tower"/>, the tower a wave fighter belongs to) added in brackets. The game
    /// inserts the name as HTML, so the plate text is escaped.
    /// </summary>
    public string DecorateName(string name, short unit, short tower)
    {
        lock (_lock)
        {
            var plate = _plates.OrderBy(kv => kv.Key).Select(kv => kv.Value)
                .FirstOrDefault(p => p.NameSuffix && (p.Unit == unit || (tower >= 0 && p.Unit == tower)));
            return plate == null ? name : $"{name} ({Escape(plate.Text)})";
        }
    }

    private static string Escape(string s) =>
        s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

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

    /// <summary>A new unit on an id drops plates left from the unit that held it before.</summary>
    /// <remarks>
    /// A plate made before its unit appeared (tower.built comes before the game activates the tower)
    /// stays through that first activation. Any other plate on the id belonged to an earlier unit.
    /// </remarks>
    public IReadOnlyList<long> OnUnitActivated(short unit, bool newUnit)
    {
        if (!newUnit) { return System.Array.Empty<long>(); }
        lock (_lock)
        {
            var gone = new List<long>();
            foreach (var kv in _plates.Where(kv => kv.Value.Unit == unit).ToList())
            {
                if (kv.Value.Pending) { kv.Value.Pending = false; }
                else { gone.Add(kv.Key); }
            }
            foreach (var h in gone) { _plates.Remove(h); }
            return gone;
        }
    }

    public IReadOnlyList<long> OwnedBy(string owner)
    {
        lock (_lock) { return _plates.Where(kv => kv.Value.Owner == owner).Select(kv => kv.Key).ToList(); }
    }
}
