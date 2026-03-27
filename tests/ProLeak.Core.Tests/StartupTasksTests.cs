using System;
using ProLeak.Core.Runtime;
using Xunit;

namespace ProLeak.Core.Tests;

public class StartupTasksTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    [Fact]
    public void TheStartIsBusyUntilEveryTaskIsOver()
    {
        var tasks = new StartupTasks();
        Assert.False(tasks.Busy);
        tasks.Begin("data", "game data", StartupSeverity.Feature, Limit, 0);
        tasks.Begin("updates", "ProLeak", StartupSeverity.Update, Limit, 0);
        Assert.True(tasks.Busy);
        tasks.Done("data");
        Assert.True(tasks.Busy);
        tasks.Fail("updates", "GitHub did not answer");
        Assert.False(tasks.Busy);
    }

    [Fact]
    public void AFailureIsToldOnceInTheOrderTheTasksBegan()
    {
        var tasks = new StartupTasks();
        tasks.Begin("a", "A", StartupSeverity.Plugin, Limit, 0);
        tasks.Begin("b", "B", StartupSeverity.Feature, Limit, 0);
        tasks.Fail("b", "broke");
        tasks.Fail("a", "broke too");
        var told = tasks.Update(1);
        Assert.Equal(new[] { "a", "b" }, new[] { told[0].Id, told[1].Id });
        Assert.Empty(tasks.Update(2));
    }

    [Fact]
    public void ATaskPastItsLimitFails()
    {
        var tasks = new StartupTasks();
        tasks.Begin("data", "game data", StartupSeverity.Feature, Limit, 10);
        Assert.Empty(tasks.Update(39));
        Assert.True(tasks.Busy);
        var failed = Assert.Single(tasks.Update(40));
        Assert.Equal("it did not finish within 30 seconds", failed.Reason);
        Assert.False(tasks.Busy);
    }

    [Fact]
    public void ATaskDoneInTimeNeverFails()
    {
        var tasks = new StartupTasks();
        tasks.Begin("data", "game data", StartupSeverity.Feature, Limit, 0);
        tasks.Done("data");
        tasks.Fail("data", "late");
        Assert.Empty(tasks.Update(100));
    }

    [Fact]
    public void ATaskBegunTwiceIsRefused()
    {
        var tasks = new StartupTasks();
        tasks.Begin("data", "game data", StartupSeverity.Feature, Limit, 0);
        Assert.Throws<InvalidOperationException>(() => tasks.Begin("data", "game data", StartupSeverity.Feature, Limit, 0));
    }

    [Theory]
    [InlineData(StartupSeverity.Core, "ProLeak failed to load", "Python is missing. The game runs without ProLeak.")]
    [InlineData(StartupSeverity.Feature, "ProLeak's game data failed to load", "Python is missing. ProLeak runs without it.")]
    [InlineData(StartupSeverity.Plugin, "game data failed to load", "Python is missing. The plugin is off.")]
    [InlineData(StartupSeverity.Update, "game data could not be checked for updates", "Python is missing.")]
    public void EachSeverityHasItsCard(StartupSeverity severity, string header, string text)
    {
        Assert.Equal((header, text), new StartupFailure("x", "game data", severity, "Python is missing").Card());
    }
}
