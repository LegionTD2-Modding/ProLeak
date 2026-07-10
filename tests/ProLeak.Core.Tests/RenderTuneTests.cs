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
        Assert.Equal("tuned:lights", RenderTunes.Tag(RenderTune.Lights));
        Assert.Equal("tuned:lights+panes", RenderTunes.Tag(RenderTune.Lights | RenderTune.Panes));
        Assert.Equal("tuned:panes+shadows", RenderTunes.Tag(RenderTune.Panes | RenderTune.Shadows));
    }

    [Fact]
    public void EachChangeHasItsOwnFlagAndDigit()
    {
        Assert.Equal(RenderTunes.All.Count, RenderTunes.All.Select(t => t.Tune).Distinct().Count());
        Assert.Equal(RenderTunes.All.Count, RenderTunes.All.Select(t => t.Digit).Distinct().Count());
        Assert.All(RenderTunes.All, t => Assert.Equal(1, System.Numerics.BitOperations.PopCount(System.Convert.ToUInt32(t.Tune))));
    }

    [Fact]
    public void EveryRealtimeLightButTheSunLightsPerVertex()
    {
        var lights = new[]
        {
            (Directional: true, Realtime: true, Shadows: false, Intensity: 2f),
            (Directional: true, Realtime: true, Shadows: true, Intensity: 1f),
            (Directional: false, Realtime: true, Shadows: false, Intensity: 5f),
            (Directional: false, Realtime: false, Shadows: false, Intensity: 5f),
        };
        // The shadowed directional light is the sun, however bright the other one; the baked light stays.
        Assert.Equal(new[] { 0, 2 }, RenderTunes.VertexLit(lights));
    }

    [Fact]
    public void WithoutShadowsTheBrightestDirectionalLightIsTheSun()
    {
        var lights = new[] { (true, true, false, 1f), (true, true, false, 3f) };
        Assert.Equal(new[] { 0 }, RenderTunes.VertexLit(lights));
    }

    [Fact]
    public void WithoutADirectionalLightEveryRealtimeLightLightsPerVertex()
    {
        var lights = new[] { (false, true, false, 1f), (false, true, false, 3f) };
        Assert.Equal(new[] { 0, 1 }, RenderTunes.VertexLit(lights));
    }
}
