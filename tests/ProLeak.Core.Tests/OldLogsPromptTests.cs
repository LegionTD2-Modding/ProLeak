using System;
using System.IO;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class OldLogsPromptTests
{
    private static readonly DateTime Now = new(2026, 11, 18, 21, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TheGameAsksWhenItNeverAsked() => Assert.True(OldLogsPrompt.MayAsk(Now, lastAsked: null));

    [Fact]
    public void TheGameStaysQuietForFourteenDaysAfterAsking()
    {
        Assert.False(OldLogsPrompt.MayAsk(Now, Now));
        Assert.False(OldLogsPrompt.MayAsk(Now, Now.AddDays(-13.9)));
    }

    [Fact]
    public void TheGameAsksAgainFourteenDaysOn()
    {
        Assert.True(OldLogsPrompt.MayAsk(Now, Now.AddDays(-14)));
        Assert.True(OldLogsPrompt.MayAsk(Now, Now.AddDays(-40)));
    }

    [Fact]
    public void AStampFromTheFutureLetsTheGameAsk() => Assert.True(OldLogsPrompt.MayAsk(Now, Now.AddDays(3)));

    [Fact]
    public void OnlyTheOldLogsPromptIsHeldBack()
    {
        Assert.True(OldLogsPrompt.Holds("confirmDeleteLogs"));
        Assert.False(OldLogsPrompt.Holds("confirmsellall"));
        Assert.False(OldLogsPrompt.Holds(null));
    }

    [Fact]
    public void WhenTheGameAskedIsKeptAcrossStarts()
    {
        var dir = Path.Combine(Path.GetTempPath(), "proleak-oldlogs-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(dir, "old-logs-asked.txt");
            Assert.Null(OldLogsPrompt.Read(path));
            OldLogsPrompt.Write(path, Now);
            Assert.Equal(Now, OldLogsPrompt.Read(path));
            Assert.Equal(DateTimeKind.Utc, OldLogsPrompt.Read(path)!.Value.Kind);
        }
        finally
        {
            if (Directory.Exists(dir)) { Directory.Delete(dir, recursive: true); }
        }
    }

    [Fact]
    public void AnUnreadableStampLetsTheGameAsk()
    {
        var path = Path.Combine(Path.GetTempPath(), "proleak-oldlogs-" + Guid.NewGuid().ToString("N") + ".txt");
        try
        {
            File.WriteAllText(path, "not a date");
            Assert.Null(OldLogsPrompt.Read(path));
            Assert.True(OldLogsPrompt.MayAsk(Now, OldLogsPrompt.Read(path)));
        }
        finally { File.Delete(path); }
    }
}
