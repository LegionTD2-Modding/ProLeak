using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class PaneTuningTests
{
    [Fact]
    public void OutsideDeveloperModeNothingTurns()
    {
        var t = new PaneTuning();
        Assert.False(t.Turn(dev: false, "width", 1));
        Assert.False(t.Turn(dev: false, "reset", 0));
        Assert.Equal(NarrowView.Share, t.Width);
    }

    [Fact]
    public void InDeveloperModeASettingTurnsOneStep()
    {
        var t = new PaneTuning();
        Assert.True(t.Turn(dev: true, "width", 1));
        Assert.Equal(NarrowView.Share + 0.02, t.Width, 6);
        Assert.True(t.Turn(dev: true, "king", -1));
        Assert.Equal(0.75, t.TowardKing, 6);
    }

    [Fact]
    public void ASettingStaysWithinItsBounds()
    {
        var t = new PaneTuning();
        for (var i = 0; i < 100; i++)
        {
            t.Turn(dev: true, "height", 1);
            t.Turn(dev: true, "lift", -1);
        }
        Assert.Equal(1.0, t.Height);
        Assert.Equal(-0.5, t.Lift, 6);
    }

    [Fact]
    public void AnUnknownKeyOrStepTurnsNothing()
    {
        var t = new PaneTuning();
        Assert.False(t.Turn(dev: true, "fov", 1));
        Assert.False(t.Turn(dev: true, "width", 5));
        Assert.False(t.Turn(dev: true, "width", 0));
        Assert.Equal(NarrowView.Share, t.Width);
    }

    [Fact]
    public void ResetTakesEverySettingBackToItsStart()
    {
        var t = new PaneTuning();
        t.Turn(dev: true, "width", -1);
        t.Turn(dev: true, "distance", 1);
        Assert.True(t.Turn(dev: true, "reset", 0));
        Assert.All(PaneTuning.Knobs, k => Assert.Equal(k.Start, t[k.Key]));
    }

    [Fact]
    public void TheStartsAreTheOverviewsOwnView()
    {
        var t = new PaneTuning();
        Assert.Equal((NarrowView.Share, 1.0, 0.0, 1.0, 1.0), (t.Width, t.Height, t.Lift, t.Distance, t.TowardKing));
        Assert.Equal(1.25, t.Stretch, 6);
    }

    [Fact]
    public void TheToolListsEachSettingAndTheLogHasThemOnOneLine()
    {
        var t = new PaneTuning();
        t.Turn(dev: true, "lift", 1);
        var listed = t.Listed().Cast<Dictionary<string, object?>>().ToList();
        Assert.Equal(new[] { "width", "height", "lift", "distance", "king" }, listed.Select(k => k["key"] as string));
        Assert.Equal("+0.02", listed[2]["value"]);
        Assert.Equal("width 0.80 height 1.00 lift +0.02 distance 1.00 king +1.00 stretch 1.25", t.Line());
    }
}
