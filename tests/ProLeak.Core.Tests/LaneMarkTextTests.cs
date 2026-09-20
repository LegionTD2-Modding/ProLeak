using ProLeak.Core.Config;
using ProLeak.Core.Recording;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class LaneMarkTextTests
{
    private static LaneLeak Leak(float percent) => new(1, 5, percent);

    // The result alone: LEAK or the pro leak over the percent, CLEARED alone.
    [Fact]
    public void TheResultAloneReadsAsBefore()
    {
        Assert.Equal(("LEAK", "40%"), LaneMarkText.Of(Leak(40f), LaneMarks.Result, 42f, null));
        Assert.Equal(("PRO", "12%"), LaneMarkText.Of(Leak(12f), LaneMarks.Result, 42f, null));
        string? none = null;
        Assert.Equal(("CLEARED", none), LaneMarkText.Of(Leak(0f), LaneMarks.Result, 42f, 75));
    }

    // Time and survivors add to the line under the result: how long into the fight the lane leaked
    // or cleared, and on a clear the share of its fighters still standing.
    [Fact]
    public void TimeAndSurvivorsAddToTheLineUnderTheResult()
    {
        var all = LaneMarks.Result | LaneMarks.Time | LaneMarks.Survivors;
        Assert.Equal(("LEAK", "40%  1:05"), LaneMarkText.Of(Leak(40f), all, 65.4f, null));
        Assert.Equal(("CLEARED", "75%  0:42"), LaneMarkText.Of(Leak(0f), all, 42f, 75));
        // Survivors are a clear's only.
        Assert.Equal(("PRO", "12%"), LaneMarkText.Of(Leak(12f), LaneMarks.Result | LaneMarks.Survivors, 42f, 90));
        // Without the result, the line alone.
        string? noResult = null;
        Assert.Equal((noResult, "75%  0:42"), LaneMarkText.Of(Leak(0f), LaneMarks.Time | LaneMarks.Survivors, 42f, 75));
    }

    // Nothing ticked: no mark.
    [Fact]
    public void OffMarksNothing()
    {
        Assert.Null(LaneMarkText.Mark(Leak(40f), LaneMarks.None, 42f, null));
        Assert.Null(LaneMarkText.Mark(Leak(40f), LaneMarks.Survivors, 42f, null));
        Assert.NotNull(LaneMarkText.Mark(Leak(40f), LaneMarks.Time, 42f, null));
    }

    [Fact]
    public void TheSettingReadsAndWritesItsTicks()
    {
        var config = new CoreConfig();
        Assert.Equal(LaneMarks.Result | LaneMarks.Time | LaneMarks.Survivors, config.ReplayLaneMarks);
        Assert.True(ReplayViews.IsDefault(config, ReplayViews.LaneMarksKey));
        Assert.Null(ReplayViews.Set(config, ReplayViews.LaneMarksKey, "time, result"));
        Assert.Equal(LaneMarks.Result | LaneMarks.Time, config.ReplayLaneMarks);
        Assert.Equal("result, time", ReplayViews.Get(config, ReplayViews.LaneMarksKey));
        Assert.Null(ReplayViews.Set(config, ReplayViews.LaneMarksKey, "off"));
        Assert.Equal(LaneMarks.None, config.ReplayLaneMarks);
        Assert.Equal("off", ReplayViews.Get(config, ReplayViews.LaneMarksKey));
        Assert.NotNull(ReplayViews.Set(config, ReplayViews.LaneMarksKey, "result, colours"));
        Assert.Equal(LaneMarks.None, config.ReplayLaneMarks);
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "lane-marks-" + System.Guid.NewGuid().ToString("N") + ".yml");
        System.IO.File.WriteAllText(path, "replay_lane_marks: result, survivors\n");
        var read = CoreConfig.Load(path);
        System.IO.File.Delete(path);
        Assert.Empty(read.Warnings);
        Assert.Equal(LaneMarks.Result | LaneMarks.Survivors, read.ReplayLaneMarks);
    }
}
