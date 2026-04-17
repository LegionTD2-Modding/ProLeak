using System.Collections.Generic;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class FeedOrderTests
{
    private static List<string> Run(long[] records, (long, string)[] filled, long? clock, long stopAt = -1)
    {
        var sent = new List<string>();
        var queue = new Queue<(long Tick, string Output)>(filled);
        FeedOrder.Send(records, t => t, queue, clock, t =>
        {
            sent.Add("r" + t);
            return t != stopAt;
        }, o => sent.Add(o));
        return sent;
    }

    [Fact]
    public void AFilledInMessageGoesAfterTheRecordsBeforeItsTickAndBeforeThoseAfter()
    {
        // The wave's sends, a tick after the build phase began: after the wave number's record.
        Assert.Equal(new[] { "tower", "r1300", "sends", "r1350", "late" },
            Run(new long[] { 1300, 1350 }, new[] { (1300L, "tower"), (1301L, "sends"), (1400L, "late") }, clock: 1400));
    }

    [Fact]
    public void WhatIsFilledInWaitsForTheRecordedClock()
    {
        Assert.Equal(new[] { "r1300", "r1350" }, Run(new long[] { 1300, 1350 }, new[] { (1301L, "sends") }, clock: null));
        Assert.Equal(new[] { "sends", "r1350" }, Run(new long[] { 1350 }, new[] { (1301L, "sends"), (1500L, "later") }, clock: 1360));
    }

    [Fact]
    public void ARecordThatEndsPlaybackStopsTheFrame()
    {
        Assert.Equal(new[] { "r1300" }, Run(new long[] { 1300, 1350 }, new[] { (1340L, "sends") }, clock: 1400, stopAt: 1300));
    }
}
