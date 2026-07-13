using System.Linq;
using ProLeak.Core.Diagnostics;
using Xunit;

namespace ProLeak.Core.Tests;

public class RenderTuneTests
{
    [Fact]
    public void AGroupIsTaggedWithTheChangesOn()
    {
        Assert.Equal("", RenderTunes.Tag(RenderTune.None));
        Assert.Equal("tuned:panes", RenderTunes.Tag(RenderTune.Panes));
    }

    [Fact]
    public void EachChangeHasItsOwnFlagAndDigit()
    {
        Assert.Equal(RenderTunes.All.Count, RenderTunes.All.Select(t => t.Tune).Distinct().Count());
        Assert.Equal(RenderTunes.All.Count, RenderTunes.All.Select(t => t.Digit).Distinct().Count());
        Assert.All(RenderTunes.All, t => Assert.Equal(1, System.Numerics.BitOperations.PopCount(System.Convert.ToUInt32(t.Tune))));
    }
}
