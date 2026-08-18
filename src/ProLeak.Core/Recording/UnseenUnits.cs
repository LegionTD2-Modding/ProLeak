namespace ProLeak.Core.Recording;

/// <summary>
/// A unit a replay's game has fighting yet does not draw: it took an attack target lately, it is
/// neither hidden nor dead, and the game shows no model for it, or no longer holds it as on the
/// board. Its attacks and effects still go off from where it stands. Read after a jump, to report
/// what the board made again left out. In a build phase, a tower the game holds on the board, not
/// hidden, without a model shown counts too: its buffs' effects show around nothing.
/// </summary>
public static class UnseenUnits
{
    /// <summary>How lately a unit took its attack target, in game milliseconds, to count as fighting.</summary>
    public const long FightingWithin = 2000;

    public static bool Is(bool fighting, bool hidden, bool dead, bool drawn, bool modelled, bool active) =>
        fighting && !hidden && !dead && (!drawn || !modelled || !active);

    /// <summary>A tower on the board in a build phase (<paramref name="building"/>) that the game does not draw.</summary>
    public static bool Tower(bool building, bool hidden, bool dead, bool drawn, bool modelled, bool active) =>
        building && active && !hidden && !dead && (!drawn || !modelled);
}
