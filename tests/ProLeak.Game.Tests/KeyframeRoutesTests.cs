using System.Collections.Generic;
using System.Linq;
using ProLeak.Game.LocalServer;
using Xunit;

namespace ProLeak.Game.Tests;

public class KeyframeRoutesTests
{
    [Fact]
    public void EachClientGetsItsOwnKeyframesInTheOrderTheyCame()
    {
        var routed = new List<(string, IReadOnlyList<ushort>)>
        {
            ("king", new ushort[] { 1, 2 }), ("west", new ushort[] { 1 }), ("east", new ushort[] { 2 }), ("wave", new ushort[] { 2, 1 }),
        };
        var shares = KeyframeRoutes.PerClient(routed);
        Assert.Equal(new ushort[] { 1, 2 }, shares.Select(s => s.Connection));
        Assert.Equal(new[] { "king", "west", "wave" }, shares[0].Items);
        Assert.Equal(new[] { "king", "east", "wave" }, shares[1].Items);
    }

    [Fact]
    public void KeyframesForNoClientGoNowhere()
    {
        Assert.Empty(KeyframeRoutes.PerClient(new List<(string, IReadOnlyList<ushort>)> { ("hidden", new ushort[0]) }));
    }
}
