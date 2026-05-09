using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// The game's floating numbers a spectator does not see, as in the game's stream view: the gold a
/// kill earns, healing and damage. The game makes each kind with its own method of VfxApi; the
/// other floating texts (mana, mythium, buffs, dodges) still show. The <c>-numbers</c> chat command
/// shows them, and hides them again, for the session.
/// </summary>
public sealed class WatchedFloats
{
    /// <summary>The VfxApi methods whose text a spectator does not see. Take one out to show its text again.</summary>
    public static readonly IReadOnlyCollection<string> Hidden = new[] { "CreateBountyText", "CreateHealText", "CreateDamageText" };

    private bool _shown;

    /// <summary>Whether <c>-numbers</c> shows the numbers now.</summary>
    public bool Shown => _shown;

    /// <summary>Shows the numbers, or hides them again: whether they show now.</summary>
    public bool Toggle() => _shown = !_shown;

    /// <summary>Whether the text made by the VfxApi method <paramref name="maker"/> shows.</summary>
    public bool Shows(string maker, bool spectator) => _shown || !(spectator && Hidden.Contains(maker, StringComparer.Ordinal));
}
