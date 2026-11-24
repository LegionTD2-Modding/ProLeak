using System;

namespace ProLeak.Core.World;

/// <summary>What the game's unit table holds on one slot, for <see cref="FighterLink"/>.</summary>
public readonly struct LinkEnd
{
    public LinkEnd(short towerUnit, short fighterUnit, bool building, ushort owner, string unitClass, bool held = true)
    {
        TowerUnit = towerUnit;
        FighterUnit = fighterUnit;
        Building = building;
        Owner = owner;
        UnitClass = unitClass;
        Held = held;
    }

    /// <summary>The slot's TowerUnit: for a wave fighter, the placed fighter it fights for.</summary>
    public short TowerUnit { get; }

    /// <summary>The slot's FighterUnit: for a placed fighter, the unit that fights for it.</summary>
    public short FighterUnit { get; }

    /// <summary>True when the game flags the unit a building (a placed fighter is one).</summary>
    public bool Building { get; }

    public ushort Owner { get; }

    public string UnitClass { get; }

    /// <summary>True when the client holds a living unit on the slot (one it was sent, not dead).</summary>
    public bool Held { get; }
}

/// <summary>
/// The link between a placed fighter (the game's tower) and the unit that fights for it in a wave.
/// The server names each in the other (TowerUnit, FighterUnit) when the wave starts. The client
/// keeps both on a slot when the game puts a new unit there, so a slot can still name the tower or
/// fighter of an earlier unit. A link holds only when both slots name each other, the tower is a
/// building and the fighter is not, and both have one owner and one unit class.
/// </summary>
public static class FighterLink
{
    public const short NoUnit = -1;

    // The unit class of fighters, placed or fighting in a wave.
    private const string FighterClass = "ai_fighter";

    /// <summary>The unit that fights for <paramref name="tower"/>, or <see cref="NoUnit"/>.</summary>
    /// <param name="slot">The unit table's slot by id; null for an id outside it or an empty slot.</param>
    public static short FighterOf(short tower, Func<short, LinkEnd?> slot)
    {
        if (slot(tower) is not { } t) { return NoUnit; }
        return Holds(tower, t, t.FighterUnit, slot) ? t.FighterUnit : NoUnit;
    }

    /// <summary>The placed fighter <paramref name="fighter"/> fights for, or <see cref="NoUnit"/>.</summary>
    /// <param name="slot">The unit table's slot by id; null for an id outside it or an empty slot.</param>
    public static short TowerOf(short fighter, Func<short, LinkEnd?> slot)
    {
        if (slot(fighter) is not { } f) { return NoUnit; }
        var tower = f.TowerUnit;
        return tower >= 0 && slot(tower) is { } t && Holds(tower, t, fighter, slot) ? tower : NoUnit;
    }

    /// <summary>
    /// Whether <paramref name="fighter"/> fights for a placed fighter: linked to it (<see cref="TowerOf"/>),
    /// or naming one on a slot where the client holds no unit. The fog keeps an enemy's placed
    /// fighters from the client, which then gets their wave fighters alone, each naming its placed
    /// fighter in its own sync.
    /// </summary>
    /// <param name="slot">The unit table's slot by id; null for an id outside it or an empty slot.</param>
    public static bool Fights(short fighter, Func<short, LinkEnd?> slot)
    {
        if (TowerOf(fighter, slot) != NoUnit) { return true; }
        if (slot(fighter) is not { } f) { return false; }
        var tower = f.TowerUnit;
        return tower >= 0 && tower != fighter && f.Held && !f.Building && f.UnitClass == FighterClass
            && slot(tower) is not { Held: true };
    }

    private static bool Holds(short towerId, LinkEnd tower, short fighterId, Func<short, LinkEnd?> slot) =>
        towerId >= 0 && fighterId >= 0 && towerId != fighterId
        && slot(fighterId) is { } fighter
        && tower.FighterUnit == fighterId && fighter.TowerUnit == towerId
        && tower.Building && !fighter.Building
        && tower.Owner == fighter.Owner
        && tower.UnitClass.Length > 0 && tower.UnitClass == fighter.UnitClass;
}
