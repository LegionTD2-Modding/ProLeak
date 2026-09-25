using System.Collections.Generic;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class FighterLinkTests
{
    private const ushort Me = 1;
    private const ushort Wave = 11;

    private static LinkEnd Tower(short fighter = -1, short tower = -1, ushort owner = Me) => new(tower, fighter, true, owner, "ai_fighter");

    private static LinkEnd Fighter(short tower, short fighter = -1, ushort owner = Me, string cls = "ai_fighter") => new(tower, fighter, false, owner, cls);

    private static short FighterOf(short id, Dictionary<short, LinkEnd> table) =>
        FighterLink.FighterOf(id, s => table.TryGetValue(s, out var e) ? e : null);

    private static short TowerOf(short id, Dictionary<short, LinkEnd> table) =>
        FighterLink.TowerOf(id, s => table.TryGetValue(s, out var e) ? e : null);

    [Fact]
    public void ATowerAndTheFighterTheServerMadeForItAreLinked()
    {
        var table = new Dictionary<short, LinkEnd> { [4] = Tower(fighter: 9), [9] = Fighter(tower: 4) };
        Assert.Equal(9, FighterOf(4, table));
        Assert.Equal(4, TowerOf(9, table));
    }

    // A load builds a tower on slot 6, which held the wave fighter of tower 2 in an earlier wave:
    // slot 6 still names tower 2, and slot 2 still names fighter 6.
    [Fact]
    public void ANewTowerOnASlotThatHeldAFighterIsNoFighter()
    {
        var table = new Dictionary<short, LinkEnd> { [2] = Tower(fighter: 6), [6] = Tower(tower: 2) };
        Assert.Equal(FighterLink.NoUnit, TowerOf(6, table));
        Assert.Equal(FighterLink.NoUnit, FighterOf(2, table));
    }

    [Fact]
    public void AFighterNamingATowerThatNamesAnotherIsNoFighterOfIt()
    {
        var table = new Dictionary<short, LinkEnd> { [4] = Tower(fighter: 12), [9] = Fighter(tower: 4), [12] = Fighter(tower: 4) };
        Assert.Equal(FighterLink.NoUnit, TowerOf(9, table));
        Assert.Equal(4, TowerOf(12, table));
    }

    [Fact]
    public void AWaveUnitOrAWorkerOnAStaleSlotIsNoFighter()
    {
        var wave = new Dictionary<short, LinkEnd> { [4] = Tower(fighter: 9), [9] = Fighter(tower: 4, owner: Wave) };
        Assert.Equal(FighterLink.NoUnit, FighterOf(4, wave));
        Assert.Equal(FighterLink.NoUnit, TowerOf(9, wave));
        var worker = new Dictionary<short, LinkEnd> { [4] = Tower(fighter: 9), [9] = Fighter(tower: 4, cls: "ai_worker") };
        Assert.Equal(FighterLink.NoUnit, FighterOf(4, worker));
        Assert.Equal(FighterLink.NoUnit, TowerOf(9, worker));
    }

    [Fact]
    public void EmptySlotsAndSelfLinksAreNoLink()
    {
        var table = new Dictionary<short, LinkEnd> { [4] = Tower(fighter: 9), [5] = Tower(fighter: 5), [7] = Fighter(tower: 7) };
        Assert.Equal(FighterLink.NoUnit, FighterOf(4, table));
        Assert.Equal(FighterLink.NoUnit, FighterOf(5, table));
        Assert.Equal(FighterLink.NoUnit, TowerOf(7, table));
        Assert.Equal(FighterLink.NoUnit, TowerOf(3, table));
        Assert.Equal(FighterLink.NoUnit, FighterOf(-1, table));
    }
}
