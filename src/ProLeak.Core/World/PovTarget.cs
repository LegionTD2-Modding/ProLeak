using System;

namespace ProLeak.Core.World;

/// <summary>Which unit a unit view rides, as the game swaps placed fighters for copies during a wave.</summary>
public static class PovTarget
{
    /// <summary>The view has no unit to ride now: the camera keeps its last pose.</summary>
    public const short Hold = -1;

    /// <summary>
    /// The unit to ride for a view started on <paramref name="viewed"/>. A wave copy stands for its
    /// placed fighter (<paramref name="placedOf"/>). While the placed fighter has a copy
    /// (<paramref name="copyOf"/>), the copy is ridden, and its death holds the camera until the
    /// wave ends; then the placed fighter is ridden again. <paramref name="usable"/> says whether
    /// a unit is alive and on screen.
    /// </summary>
    public static short Ride(short viewed, Func<short, short> placedOf, Func<short, short> copyOf, Func<short, bool> usable)
    {
        var placed = placedOf(viewed);
        var unit = placed >= 0 ? placed : viewed;
        var copy = copyOf(unit);
        if (copy >= 0) { return usable(copy) ? copy : Hold; }
        return usable(unit) ? unit : Hold;
    }
}
