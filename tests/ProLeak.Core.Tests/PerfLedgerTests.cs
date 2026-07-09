using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Diagnostics;
using Xunit;

namespace ProLeak.Core.Tests;

public class PerfLedgerTests
{
    private static Dictionary<string, double> F(double frameMs, double batches) => new() { ["frame_ms"] = frameMs, ["batches"] = batches };

    [Fact]
    public void AGroupSumsUpItsTimesAsPercentilesAndItsCountsAsAverageAndMaximum()
    {
        var ledger = new PerfLedger();
        foreach (var ms in Enumerable.Range(1, 100)) { ledger.Frame("wave 19 fight overview", F(ms, ms % 2 == 0 ? 400 : 200)); }
        var line = ledger.Summary("wave 19 fight overview");
        Assert.StartsWith("wave 19 fight overview: 100 frames, frame_ms 50.0/95.0/99.0, batches 300/400", line);
        // A metric no frame measured is left out.
        Assert.DoesNotContain("gpu_ms", line);
    }

    [Fact]
    public void EachFrameBecomesACsvRowUnderTheMetricsHeader()
    {
        var ledger = new PerfLedger();
        ledger.Frame("wave 20 build standard", F(16.6667, 120));
        var row = ledger.TakeRows().TrimEnd('\n').Split(',');
        Assert.Equal(PerfLedger.Header.Split(',').Length, row.Length);
        Assert.Equal(new[] { "wave 20 build standard", "16.667", "", "", "", "120" }, row.Take(6));
        Assert.Equal("", ledger.TakeRows());
    }

    [Fact]
    public void GroupsKeepTheOrderTheyBegan()
    {
        var ledger = new PerfLedger();
        ledger.Frame("b", F(1, 1));
        ledger.Frame("a", F(1, 1));
        ledger.Frame("b", F(1, 1));
        Assert.Equal(new[] { "b", "a" }, ledger.Groups);
    }

    [Fact]
    public void ThePercentileIsTheNearestRank()
    {
        var sorted = new List<double> { 10, 20, 30, 40 };
        Assert.Equal(20, PerfLedger.Percentile(sorted, 50));
        Assert.Equal(40, PerfLedger.Percentile(sorted, 99));
        Assert.Equal(10, PerfLedger.Percentile(sorted, 0));
    }
}
