using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class LaneCardsTests
{
    private static string Shown(IReadOnlyList<(string Region, IReadOnlyList<ushort> Players)> lanes) =>
        string.Join(" ", lanes.Select(l => l.Region + ":" + string.Join(",", l.Players)));

    // Players 3 and 4 build together.
    private static ushort? Partner(ushort p) => p is 3 or 4 ? System.Convert.ToUInt16(p == 3 ? 4 : 3) : null;

    [Fact]
    public void EachPlayerStandsAtTheirOwnLane()
    {
        Assert.Equal("Lane1:1 Lane2:2 Lane5:5", Shown(LaneCards.Of(new ushort[] { 5, 1, 2 }, _ => null)));
    }

    [Fact]
    public void APairBuildingTogetherStandsSideBySideAtTheirMiddle()
    {
        Assert.Equal("Lane1:1 Mid34:3,4 Lane5:5", Shown(LaneCards.Of(new ushort[] { 5, 4, 1, 3 }, Partner)));
        Assert.Equal("Mid34", LaneCards.RegionOf(4, Partner));
        Assert.Equal("Mid34", LaneCards.RegionOf(3, Partner));
        Assert.Equal("Lane5", LaneCards.RegionOf(5, Partner));
    }

    [Fact]
    public void APlayerWhosePartnerLeftStillBuildsInTheMiddle()
    {
        Assert.Equal("Lane1:1 Mid34:4", Shown(LaneCards.Of(new ushort[] { 4, 1 }, Partner)));
    }

    [Fact]
    public void APartnerOfItselfBuildsOnItsOwnLane()
    {
        Assert.Equal("Lane7:7", Shown(LaneCards.Of(new ushort[] { 7 }, p => p)));
        Assert.Equal("Lane7", LaneCards.RegionOf(7, p => p));
    }
}
