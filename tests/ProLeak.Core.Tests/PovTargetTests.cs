using System.Collections.Generic;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class PovTargetTests
{
    private const short Placed = 10;
    private const short Copy = 20;          // the unit that fights for Placed during a wave
    private const short Hold = PovTarget.Hold;
    private const short None = -1;

    private static short Ride(short viewed, bool waveOn, ISet<short> usable) => PovTarget.Ride(viewed,
        id => id == Copy ? Placed : None,
        id => id == Placed && waveOn ? Copy : None,
        usable.Contains);

    [Fact]
    public void APlacedFighterIsRiddenBetweenWaves() =>
        Assert.Equal(Placed, Ride(Placed, false, new HashSet<short> { Placed }));

    [Fact]
    public void DuringAWaveTheCopyIsRidden() =>
        Assert.Equal(Copy, Ride(Placed, true, new HashSet<short> { Placed, Copy }));

    [Fact]
    public void AViewStartedOnTheCopyFollowsThePlacedUnitAfterTheWave()
    {
        Assert.Equal(Copy, Ride(Copy, true, new HashSet<short> { Copy }));
        Assert.Equal(Placed, Ride(Copy, false, new HashSet<short> { Placed }));
    }

    [Fact]
    public void ADeadCopyHoldsTheCameraUntilTheWaveEnds()
    {
        Assert.Equal(Hold, Ride(Placed, true, new HashSet<short> { Placed }));
        Assert.Equal(Placed, Ride(Placed, false, new HashSet<short> { Placed }));
    }

    [Fact]
    public void AnotherUnitIsRiddenUntilItDies()
    {
        const short Creature = 40;
        Assert.Equal(Creature, Ride(Creature, false, new HashSet<short> { Creature }));
        Assert.Equal(Hold, Ride(Creature, false, new HashSet<short>()));
    }
}
