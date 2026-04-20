using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class LaneCardsTests
{
    private static string Shown(IReadOnlyDictionary<ushort, IReadOnlyList<ushort>> lanes) =>
        string.Join(" ", lanes.OrderBy(kv => kv.Key).Select(kv => kv.Key + ":" + string.Join(",", kv.Value)));

    [Fact]
    public void EachPlayerStandsAtTheirOwnLane()
    {
        Assert.Equal("1:1 2:2 5:5", Shown(LaneCards.Of(new ushort[] { 5, 1, 2 }, _ => null, (_, _, _) => false)));
    }

    [Fact]
    public void APairBuildingTogetherStandsSideBySideAtTheLaneTheyBuildOn()
    {
        ushort? Partner(ushort p) => p is 3 or 4 ? System.Convert.ToUInt16(p == 3 ? 4 : 3) : null;
        // They build on lane 4.
        Assert.Equal("1:1 4:3,4", Shown(LaneCards.Of(new ushort[] { 1, 3, 4 }, Partner, (lane, _, _) => lane == 4)));
        // Not built yet, or on both: the lower-numbered player's lane.
        Assert.Equal("1:1 3:3,4", Shown(LaneCards.Of(new ushort[] { 1, 3, 4 }, Partner, (_, _, _) => false)));
        Assert.Equal("1:1 3:3,4", Shown(LaneCards.Of(new ushort[] { 1, 3, 4 }, Partner, (_, _, _) => true)));
    }
}
