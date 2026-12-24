using System;
using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>
/// Whose actions the bottom bar shows in continuous play. The game gives the bar to a selected
/// building, and the player's fighters are buildings only between waves. Here a fighter the player
/// selects on the field takes the bar, with its upgrades and its sale, and the builder has it back
/// when the fighter is no longer selected or has left the field.
/// </summary>
public sealed class FighterBar
{
    /// <summary>No unit, as the game says it.</summary>
    public const short None = -1;

    // The fighter given the bar, until it loses the selection.
    private short _given = None;

    /// <summary>
    /// The unit to give the bar to now, or null to leave it. <paramref name="selected"/> is the unit
    /// selected, <paramref name="sells"/> whether it is one of the player's with a sale to offer,
    /// <paramref name="shown"/> the unit on the bar and <paramref name="home"/> the builder.
    /// </summary>
    public short? Next(short selected, bool sells, short shown, short home)
    {
        if (selected != None && sells)
        {
            if (_given == selected) { return null; }
            _given = selected;
            return shown == selected ? null : selected;
        }
        // A fighter just born has its sale a moment later.
        if (_given == None) { return null; }
        var left = _given;
        _given = None;
        return shown == left && home != None ? home : null;
    }

    /// <summary>The first of a selection of several that sells, or <paramref name="first"/> when none does.</summary>
    public static short Seller(short first, IReadOnlyList<short> selected, Func<short, bool> sells)
    {
        if (selected.Count < 2) { return first; }
        foreach (var unit in selected)
        {
            if (sells(unit)) { return unit; }
        }
        return first;
    }

    /// <summary>The game was left.</summary>
    public void Forget() => _given = None;
}
