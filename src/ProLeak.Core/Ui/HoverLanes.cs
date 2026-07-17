using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// The lanes marked while the mouse rests on one player's name: the lane the player sends to
/// glows (the game's enemy lane glow along its walls, and its crossed swords over the cave), white
/// crossed swords either side of its name card, and white chevrons either side of the name card of
/// each other player sending to the player (<see cref="BesideCard"/>). While no one, or every
/// player, is asked for, no lane is marked. The marks show in the overview only; the standard view shows what the
/// recording holds instead (the recorded player's own glow and swords), which the overview never
/// shows.
/// </summary>
public static class HoverLanes
{
    /// <summary>
    /// The lane that glows (or null) and the lanes that show chevrons, for <paramref name="hovered"/>
    /// (0 for none) among the players <paramref name="playing"/>, each sending to
    /// <paramref name="defender"/>'s lane, in the overview or not (<paramref name="overview"/>).
    /// </summary>
    public static (int? Glow, IReadOnlyList<int> Senders) Of(int hovered, IReadOnlyCollection<int> playing, Func<int, int> defender, bool overview)
    {
        if (!overview || !playing.Contains(hovered)) { return (null, Array.Empty<int>()); }
        var target = defender(hovered);
        int? glow = target != hovered && playing.Contains(target) ? target : null;
        return (glow, playing.Where(p => p != hovered && defender(p) == hovered).OrderBy(p => p).ToList());
    }

    /// <summary>
    /// The lanes shown at night in the overview while the mouse rests on <paramref name="hovered"/>'s
    /// name, so the eye finds the three that matter at a glance: every lane but the player's own, the
    /// one they send to and each one sending to them. None without a hovered player, or out of the
    /// overview.
    /// </summary>
    public static IReadOnlyList<int> Night(int hovered, IReadOnlyCollection<int> playing, Func<int, int> defender, bool overview)
    {
        if (!overview || !playing.Contains(hovered)) { return Array.Empty<int>(); }
        var target = defender(hovered);
        return playing.Where(p => p != hovered && p != target && defender(p) != hovered).OrderBy(p => p).ToList();
    }

    /// <summary>Whether the recorded player's own lane glow and swords show: in the standard view only.</summary>
    public static bool RecordedShown(bool overview) => !overview;
}
