using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ProLeak.Core.Drift;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class RecordingVerdictsTests
{
    [Fact]
    public async Task ARecordingIsCheckedAwayFromTheCallerThenKnownWithoutCheckingAgain()
    {
        var checkedPaths = new List<string>();
        using var release = new ManualResetEventSlim(false);
        var verdicts = new RecordingVerdicts(p =>
        {
            release.Wait();
            lock (checkedPaths) { checkedPaths.Add(p); }
            return p.EndsWith("old") ? ReplayKind.Refused : ReplayKind.Translated;
        });
        Assert.Null(verdicts.Of("a", "a|1"));
        Assert.Null(verdicts.Of("old", "old|1"));
        Assert.False(verdicts.ChangedNow());
        release.Set();
        await verdicts.Idle.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(verdicts.ChangedNow());
        Assert.False(verdicts.ChangedNow());
        Assert.Equal(ReplayKind.Translated, verdicts.Of("a", "a|1"));
        Assert.Equal(ReplayKind.Refused, verdicts.Of("old", "old|1"));
        Assert.Equal(new[] { "a", "old" }, checkedPaths);
    }

    [Fact]
    public async Task ANewVersionOfTheFileIsCheckedAgainAndTheOldOneForgotten()
    {
        var runs = 0;
        var verdicts = new RecordingVerdicts(_ => ++runs == 1 ? ReplayKind.Translated : ReplayKind.Refused);
        verdicts.Of("a", "a|1");
        await verdicts.Idle.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(ReplayKind.Translated, verdicts.Of("a", "a|1"));
        Assert.Null(verdicts.Of("a", "a|2"));
        await verdicts.Idle.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(ReplayKind.Refused, verdicts.Of("a", "a|2"));
        Assert.Equal(2, runs);
        // The first key is gone: asking for it checks once more.
        Assert.Null(verdicts.Of("a", "a|1"));
    }

    [Fact]
    public async Task ACheckThatFailsRefusesTheRecording()
    {
        var verdicts = new RecordingVerdicts(_ => throw new InvalidOperationException("unreadable"));
        verdicts.Of("a", "a|1");
        await verdicts.Idle.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(ReplayKind.Refused, verdicts.Of("a", "a|1"));
    }
}
