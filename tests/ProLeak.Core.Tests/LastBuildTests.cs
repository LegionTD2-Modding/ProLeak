using System.Linq;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class LastBuildTests
{
    [Fact]
    public void TheFightersSyncedAsAFightStartsMakeTheBuild()
    {
        var build = new LastBuild();
        build.FightStarted();
        Assert.True(build.Synced(10, "proton_unit_id", 3.5f, 12f, 40000));
        Assert.True(build.Synced(11, "peewee_unit_id", 4.5f, 12f, 40000 + LastBuild.Window));
        Assert.Equal(new[] { 10, 11 }, build.Units.Select(u => System.Convert.ToInt32(u.Unit)));
        Assert.Equal((3.5f, 12f), (build.Units.First().X, build.Units.First().Z));
    }

    [Fact]
    public void AFighterSyncedLaterInTheFightStaysOut()
    {
        var build = new LastBuild();
        build.FightStarted();
        build.Synced(10, "proton_unit_id", 3.5f, 12f, 40000);
        Assert.False(build.Synced(12, "kraken_unit_id", 8f, 30f, 40001 + LastBuild.Window));
        Assert.Single(build.Units);
    }

    [Fact]
    public void ANewFightMakesTheBuildAgain()
    {
        var build = new LastBuild();
        build.FightStarted();
        build.Synced(10, "proton_unit_id", 3.5f, 12f, 40000);
        build.FightStarted();
        Assert.Empty(build.Units);
        Assert.True(build.Synced(20, "peewee_unit_id", 1f, 2f, 90000));
        Assert.Equal(20, System.Convert.ToInt32(build.Units.Single().Unit));
    }

    [Fact]
    public void AFighterSyncedTwiceTakesItsLastSpot()
    {
        var build = new LastBuild();
        build.FightStarted();
        build.Synced(10, "proton_unit_id", 3.5f, 12f, 40000);
        build.Synced(10, "proton_unit_id", 5f, 12f, 40100);
        Assert.Equal(5f, build.Units.Single().X);
    }
}
