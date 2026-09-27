using aag.Natives.Lib.Collections;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.World;

/// <summary>Where the game puts a unit at a given tick.</summary>
internal static class UnitPoints
{
    /// <summary>
    /// Where a unit stands at <paramref name="tick"/>, the server's tick for its sync. The client
    /// draws at render time, which trails the server: when the game reuses an id, the position at
    /// render time is still the previous unit's as the new one activates.
    /// </summary>
    public static Point At(MovementTimeline position, long tick) => position.GetPosition(tick);
}
