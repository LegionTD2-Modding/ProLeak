using System;
using System.IO;
using System.Text.RegularExpressions;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class PaneGapTests
{
    [Fact]
    public void PanesMeetingAtTheMiddleStopShortOfItByHalfTheGapEach()
    {
        var (lx, lw) = PaneGap.Inset(0f, 0.5f, 2000);
        var (rx, rw) = PaneGap.Inset(0.5f, 0.25f, 2000);
        Assert.Equal(0f, lx, 6);
        Assert.Equal(0.499f, lw, 6);
        Assert.Equal(0.501f, rx, 6);
        Assert.Equal(0.249f, rw, 6);
        Assert.Equal(PaneGap.Pixels, (rx - (lx + lw)) * 2000, 3);
    }

    [Fact]
    public void APaneAwayFromTheMiddleKeepsItsArea()
    {
        Assert.Equal((0.75f, 0.25f), PaneGap.Inset(0.75f, 0.25f, 2000));
        Assert.Equal((0f, 1f), PaneGap.Inset(0f, 1f, 2000));
    }

    [Fact]
    public void TheGapShowsOnlyWithPanesEitherSideOfTheMiddle()
    {
        Assert.True(PaneGap.Parted(new[] { (0f, 0.5f), (0.5f, 0.25f), (0.75f, 0.25f) }));
        Assert.False(PaneGap.Parted(new[] { (0f, 1f) }));
        Assert.False(PaneGap.Parted(new[] { (0f, 0.5f) }));
        Assert.False(PaneGap.Parted(new[] { (0f, 0.4f), (0.4f, 0.6f) }));
    }

    [Fact]
    public void TheGapIsTheBoardsTitleColour()
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "versions.yml"))) { dir = Path.GetDirectoryName(dir)!; }
        var css = File.ReadAllText(Path.Combine(dir, "ui", "proleak.css"));
        var m = Regex.Match(css, @"\.proleak-board-head \.proleak-board-in \{ background: rgb\((\d+), (\d+), (\d+)\);");
        Assert.True(m.Success);
        Assert.Equal(int.Parse(m.Groups[1].Value), Convert.ToInt32(Math.Round(PaneGap.Red * 255f)));
        Assert.Equal(int.Parse(m.Groups[2].Value), Convert.ToInt32(Math.Round(PaneGap.Green * 255f)));
        Assert.Equal(int.Parse(m.Groups[3].Value), Convert.ToInt32(Math.Round(PaneGap.Blue * 255f)));
    }
}
