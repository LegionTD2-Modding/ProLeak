using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class PaneTuningTests
{
    private static PaneTuning Asked()
    {
        var t = new PaneTuning();
        Assert.True(t.Ask(dev: true));
        return t;
    }

    // The 2v2 overview's two panes (a team's lanes each, a half of the screen) keep settings of
    // their own, apart from the 4v4 quarters, in each view, and the file keeps them.
    [Fact]
    public void The2v2PanesKeepSettingsOfTheirOwn()
    {
        var t = Asked();
        var two = PaneTuning.View(orthographic: false, twoVsTwo: true);
        Assert.True(t.Turn(dev: true, two, "width", 1));
        Assert.Equal(NarrowView.Share + 0.02, t.Of(two).Width, 6);
        Assert.Equal(NarrowView.Share, t.Of(false).Width);
        Assert.Equal(NarrowView.Share, t.Of(PaneTuning.View(orthographic: true, twoVsTwo: true)).Width);
        Assert.StartsWith(two + " width 0.82 ", t.Line(two));
        Assert.Equal(PaneTuning.Perspective, PaneTuning.View(orthographic: false, twoVsTwo: false));
        var dir = Path.Combine(Path.GetTempPath(), "proleak-tuning-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(dir, "cameras.json");
            t.Load(path);
            t.Turn(dev: true, two, "distance", 1);
            var again = new PaneTuning();
            again.Load(path);
            Assert.Equal(1.02, again.Of(two).Distance, 6);
            Assert.Equal(1.0, again.Of(false).Distance, 6);
        }
        finally
        {
            if (Directory.Exists(dir)) { Directory.Delete(dir, true); }
        }
    }

    [Fact]
    public void OutsideDeveloperModeNothingTurns()
    {
        var t = new PaneTuning();
        Assert.False(t.Ask(dev: false));
        Assert.False(t.Turn(dev: false, orthographic: false, "width", 1));
        Assert.False(t.Turn(dev: false, orthographic: false, "reset", 0));
        Assert.Equal(NarrowView.Share, t.Of(false).Width);
    }

    [Fact]
    public void BeforeTheCamerasCommandNothingTurnsAndTheToolStaysHidden()
    {
        var t = new PaneTuning();
        Assert.False(t.Turn(dev: true, orthographic: false, "width", 1));
        Assert.False(t.Shown(dev: true, panes: true));
        Assert.Equal(NarrowView.Share, t.Of(false).Width);
    }

    [Fact]
    public void TheCamerasCommandShowsTheToolForOneGame()
    {
        var t = Asked();
        Assert.True(t.Shown(dev: true, panes: true));
        Assert.False(t.Shown(dev: true, panes: false));
        Assert.False(t.Shown(dev: false, panes: true));
        t.GameOver();
        Assert.False(t.Shown(dev: true, panes: true));
        Assert.False(t.Turn(dev: true, orthographic: false, "width", 1));
    }

    [Fact]
    public void TheCamerasCommandAgainHidesTheTool()
    {
        var t = Asked();
        Assert.True(t.Ask(dev: true));
        Assert.False(t.Shown(dev: true, panes: true));
    }

    [Fact]
    public void ASettingTurnsOneStepOrTen()
    {
        var t = Asked();
        Assert.True(t.Turn(dev: true, orthographic: false, "width", 1));
        Assert.Equal(NarrowView.Share + 0.02, t.Of(false).Width, 6);
        Assert.True(t.Turn(dev: true, orthographic: false, "king", -10));
        Assert.Equal(-1.5, t.Of(false).TowardKing, 6);
        Assert.True(t.Turn(dev: true, orthographic: false, "yaw", 10));
        Assert.Equal(10.0, t.Of(false).Yaw, 6);
    }

    [Fact]
    public void WidthAndHeightGoPastTheWholeView()
    {
        var t = Asked();
        for (var i = 0; i < 20; i++) { t.Turn(dev: true, orthographic: false, "height", 10); }
        Assert.Equal(2.0, t.Of(false).Height, 6);
        Assert.Equal(2.0 / NarrowView.Share, t.Of(false).Stretch, 6);
    }

    [Fact]
    public void ASettingStaysWithinItsBounds()
    {
        var t = Asked();
        for (var i = 0; i < 100; i++)
        {
            t.Turn(dev: true, orthographic: false, "pitch", 10);
            t.Turn(dev: true, orthographic: false, "lift", -10);
        }
        Assert.Equal(90.0, t.Of(false).Pitch);
        Assert.Equal(-1.0, t.Of(false).Lift, 6);
    }

    [Fact]
    public void AnUnknownKeyOrStepTurnsNothing()
    {
        var t = Asked();
        Assert.False(t.Turn(dev: true, orthographic: false, "fov", 1));
        Assert.False(t.Turn(dev: true, orthographic: false, "width", 5));
        Assert.False(t.Turn(dev: true, orthographic: false, "width", 0));
        Assert.Equal(NarrowView.Share, t.Of(false).Width);
    }

    [Fact]
    public void EachViewKeepsItsOwnSettings()
    {
        var t = Asked();
        t.Turn(dev: true, orthographic: true, "x", 1);
        Assert.Equal(0.25, t.Of(true).X, 6);
        Assert.Equal(0.0, t.Of(false).X);
        Assert.True(t.Of(true).Posed);
        Assert.False(t.Of(false).Posed);
    }

    [Fact]
    public void ResetTakesEverySettingOfItsViewBackToItsStart()
    {
        var t = Asked();
        t.Turn(dev: true, orthographic: false, "width", -1);
        t.Turn(dev: true, orthographic: true, "distance", 1);
        Assert.True(t.Turn(dev: true, orthographic: false, "reset", 0));
        Assert.All(PaneTuning.Knobs, k => Assert.Equal(k.Start, t.Of(false)[k.Key]));
        Assert.Equal(1.02, t.Of(true).Distance, 6);
    }

    [Fact]
    public void TheStartsAreTheOverviewsOwnView()
    {
        var t = new PaneTuning();
        var s = t.Of(false);
        Assert.Equal((NarrowView.Share, 1.0, 0.0, 1.0, 1.0), (s.Width, s.Height, s.Lift, s.Distance, s.TowardKing));
        Assert.False(s.Posed);
        Assert.Equal(1.25, s.Stretch, 6);
    }

    [Fact]
    public void TheToolListsEachSettingAndTheLogHasThemOnOneLine()
    {
        var t = Asked();
        t.Turn(dev: true, orthographic: false, "lift", 1);
        var listed = t.Listed(false).Cast<Dictionary<string, object?>>().ToList();
        Assert.Equal(new[] { "width", "height", "lift", "distance", "zoom", "king", "x", "y", "z", "pitch", "yaw", "roll" }, listed.Select(k => k["key"] as string));
        Assert.Equal("+0.02", listed[2]["value"]);
        Assert.Equal("1.19", listed[4]["value"]);
        Assert.Equal("perspective width 0.80 height 1.00 lift +0.02 distance 1.00 zoom 1.19 king +1.00 x 0.00 y 0.00 z 0.00 pitch 0 yaw 0 roll 0 stretch 1.25",
            t.Line(false));
    }

    [Fact]
    public void TheWheelZoomsThePanesAndTheToolReadsIt()
    {
        // The wheel works in every game, without the tool: three notches out to start, a notch in
        // takes 6% off.
        var t = new PaneTuning();
        Assert.Equal(1.06 * 1.06 * 1.06, t.Zoom, 6);
        t.Wheel(1);
        Assert.Equal(1.06 * 1.06 * 1.06 * 0.94, t.Zoom, 6);
        Assert.Contains(" zoom 1.12 ", t.Line(false));
        Assert.Contains(t.Listed(true).Cast<Dictionary<string, object?>>(), k => k["key"] as string == "zoom" && k["value"] as string == "1.12");
    }

    [Fact]
    public void TheWheelZoomStaysWithinItsBounds()
    {
        var t = new PaneTuning();
        for (var i = 0; i < 40; i++) { t.Wheel(1); }
        Assert.Equal(PaneTuning.Closest, t.Zoom, 6);
        for (var i = 0; i < 40; i++) { t.Wheel(-1); }
        Assert.Equal(PaneTuning.Farthest, t.Zoom, 6);
    }

    [Fact]
    public void TheToolTurnsTheZoomAsTheWheelDoesOnlyOnceAsked()
    {
        var t = new PaneTuning();
        Assert.False(t.Turn(dev: true, orthographic: false, "zoom", 1));
        Assert.Equal(1.06 * 1.06 * 1.06, t.Zoom, 6);
        Assert.True(t.Ask(dev: true));
        // Its plus goes a notch farther, as the wheel turned down; its double ones ten notches.
        Assert.True(t.Turn(dev: true, orthographic: false, "zoom", 1));
        Assert.Equal(1.06 * 1.06 * 1.06 * 1.06, t.Zoom, 6);
        Assert.True(t.Turn(dev: true, orthographic: true, "zoom", -10));
        Assert.Equal(Math.Pow(1.06, 4) * Math.Pow(0.94, 10), t.Zoom, 6);
        Assert.True(t.Turn(dev: true, orthographic: false, "reset", 0));
        Assert.Equal(1.06 * 1.06 * 1.06, t.Zoom, 6);
    }

    [Fact]
    public void BothViewsAreKeptInTheFileAndReadBack()
    {
        var dir = Path.Combine(Path.GetTempPath(), "proleak-tuning-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "cameras.json");
        try
        {
            var t = Asked();
            t.Load(path);
            t.Turn(dev: true, orthographic: true, "roll", 10);
            t.Turn(dev: true, orthographic: false, "width", 1);
            var again = new PaneTuning();
            again.Load(path);
            Assert.Equal(10.0, again.Of(true).Roll, 6);
            Assert.Equal(NarrowView.Share + 0.02, again.Of(false).Width, 6);
            Assert.Equal(0.0, again.Of(false).Roll);
            // The wheel's zoom lasts the session only.
            t.Wheel(1);
            Assert.DoesNotContain("zoom", File.ReadAllText(path));
        }
        finally
        {
            if (Directory.Exists(dir)) { Directory.Delete(dir, recursive: true); }
        }
    }

    [Fact]
    public void AFileOutOfBoundsOrUnreadableKeepsTheToolWithinItsBounds()
    {
        var dir = Path.Combine(Path.GetTempPath(), "proleak-tuning-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "cameras.json");
        try
        {
            File.WriteAllText(path, "{\"perspective\": {\"pitch\": 500, \"width\": \"wide\", \"fov\": 3}}");
            var t = new PaneTuning();
            t.Load(path);
            Assert.Equal(90.0, t.Of(false).Pitch);
            Assert.Equal(NarrowView.Share, t.Of(false).Width);
            File.WriteAllText(path, "not json");
            var broken = new PaneTuning();
            broken.Load(path);
            Assert.Equal(0.0, broken.Of(false).Pitch);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
