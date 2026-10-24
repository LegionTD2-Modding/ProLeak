using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;

namespace ProLeak.Core.World;

/// <summary>
/// Reads the game world when someone needs it: once per frame for plugins that read it, and for
/// the frame-diff events while one of them has a subscriber. A plugin that needs less than every
/// unit reads less: the header (the wave, the phase, the players and teams) or one unit. The
/// frame-diff events read the header alone unless one of <see cref="UnitEvents"/> has a
/// subscriber. Main thread.
/// </summary>
public sealed class WorldPump
{
    private readonly Func<WorldFrame?> _read;
    private readonly EventBus _bus;
    private readonly Func<long> _frame;
    private readonly Func<string, string, bool>? _upgradesInto;
    private readonly Func<WorldFrame?>? _readHeader;
    private readonly Func<short, UnitState?>? _readUnit;
    private WorldFrame? _header;
    private long _headerStamp = -1;
    private WorldFrame? _current;
    private long _currentFrame = -1;
    private long _epoch;
    private WorldFrame? _previous;

    /// <summary>The frame-diff events that compare placed fighters, so need every unit; the others need the header.</summary>
    public static readonly IReadOnlyCollection<string> UnitEvents = new HashSet<string>(StringComparer.Ordinal)
    {
        "unit.upgraded", "unit.downgraded", "spell.placed", "spell.removed",
    };

    /// <param name="read">Reads the game world now; null when no game is running.</param>
    /// <param name="upgradesInto">True when the first unit type upgrades into the second (from the game data).</param>
    /// <param name="readHeader">Reads the world without its units (the teams' kings aside); null: the whole world.</param>
    /// <param name="readUnit">Reads one unit, null when no unit stands on that id; null: from the whole world.</param>
    public WorldPump(Func<WorldFrame?> read, EventBus bus, Func<long> frame, Func<string, string, bool>? upgradesInto = null,
        Func<WorldFrame?>? readHeader = null, Func<short, UnitState?>? readUnit = null)
    {
        _read = read;
        _bus = bus;
        _frame = frame;
        _upgradesInto = upgradesInto;
        _readHeader = readHeader;
        _readUnit = readUnit;
    }

    /// <summary>How long the last whole read took in the game's tables, in milliseconds.</summary>
    public double LastReadMs { get; private set; }

    /// <summary>How many units the last whole read held.</summary>
    public int LastUnits { get; private set; }

    private WorldFrame? Current()
    {
        var frame = _frame();
        if (frame != _currentFrame)
        {
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            _current = _read();
            LastReadMs = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            LastUnits = _current?.Units.Count ?? 0;
            _currentFrame = frame;
        }
        return _current;
    }

    /// <summary>
    /// Changes whenever <see cref="Json"/> would read the world again: each frame, and after
    /// <see cref="Invalidate"/>. Callers that cache the JSON compare stamps.
    /// </summary>
    public long Stamp() => _frame() * 1024 + (_epoch & 1023);

    /// <summary>A unit appeared or died after this frame's read: the next request reads again.</summary>
    public void Invalidate()
    {
        _epoch++;
        _currentFrame = -1;
    }

    /// <summary>This frame's world, read once a frame, or null when no game is running.</summary>
    public WorldFrame? Read() => Current();

    /// <summary>This frame's world as JSON, or null when no game is running.</summary>
    public string? Json() => Current()?.ToJson();

    /// <summary>
    /// This frame's world without its units, as JSON (its "units" empty), or null when no game is
    /// running: read once per <see cref="Stamp"/>, or taken from the whole world when that is read.
    /// </summary>
    public string? HeaderJson()
    {
        if (_readHeader == null || _currentFrame == _frame()) { return Current()?.WithoutUnits().ToJson(); }
        return Header()?.ToJson();
    }

    // The world without its units (the kings aside), read once per stamp.
    private WorldFrame? Header()
    {
        var stamp = Stamp();
        if (stamp != _headerStamp)
        {
            _header = _readHeader!();
            _headerStamp = stamp;
        }
        return _header;
    }

    /// <summary>One unit now as JSON, or "null" when no unit stands on <paramref name="id"/> (or no game runs).</summary>
    public string UnitJson(short id)
    {
        var unit = _readUnit == null || _currentFrame == _frame() ? Current()?.Units.FirstOrDefault(u => u.Id == id) : _readUnit(id);
        return unit == null ? "null" : ProLeak.Core.Text.Json.Write(unit.ToMap());
    }

    public void Tick()
    {
        if (!WorldSpecs.All.Any(s => _bus.HasHandlers(s.Name, Phase.Post)))
        {
            _previous = null;           // the next subscriber starts from a fresh baseline
            return;
        }
        // Read already this frame, the whole world serves; else the header does unless a fighter event listens.
        var whole = _readHeader == null || _currentFrame == _frame() || UnitEvents.Any(e => _bus.HasHandlers(e, Phase.Post));
        var now = whole ? Current() : Header();
        if (now == null)
        {
            _previous = null;
            return;
        }
        foreach (var (name, fields) in WorldDiff.Compare(_previous, now, _upgradesInto))
        {
            if (_bus.HasHandlers(name, Phase.Post))
            {
                _bus.Post(name, new DictionaryPayload(fields.ToDictionary(kv => kv.Key, kv => kv.Value)), _frame());
            }
        }
        _previous = now;
    }

    /// <summary>A new game or a reconnect: the next frame is a baseline.</summary>
    public void Reset() => _previous = null;
}
