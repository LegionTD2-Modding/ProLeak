using System.Collections.Generic;
using ProLeak.Core.Logging;
using Xunit;

namespace ProLeak.Core.Tests;

public class LogLevelGateTests
{
    private sealed class Lines : ILogSink
    {
        public List<LogLevel> Seen { get; } = new();
        public void Write(in LogRecord r) => Seen.Add(r.Level);
    }

    [Fact]
    public void OutsideDeveloperModeOnlyErrorsReachTheSinks()
    {
        var hub = new LogHub();
        var sink = new Lines();
        hub.AddSink(sink);
        hub.Least = LogHub.LeastFor(dev: false);
        foreach (var level in new[] { LogLevel.Debug, LogLevel.Info, LogLevel.Warning, LogLevel.Error }) { hub.Log("p.a", level, "x"); }
        Assert.Equal(new[] { LogLevel.Error }, sink.Seen);
        hub.Least = LogHub.LeastFor(dev: true);
        hub.Log("p.a", LogLevel.Debug, "x");
        Assert.Equal(new[] { LogLevel.Error, LogLevel.Debug }, sink.Seen);
    }

    [Fact]
    public void BeforeTheConfigIsReadWarningsAreWrittenWithTheErrors()
    {
        var hub = new LogHub { Least = LogHub.BeforeConfig };
        var sink = new Lines();
        hub.AddSink(sink);
        foreach (var level in new[] { LogLevel.Debug, LogLevel.Info, LogLevel.Warning, LogLevel.Error }) { hub.Log("core", level, "x"); }
        Assert.Equal(new[] { LogLevel.Warning, LogLevel.Error }, sink.Seen);
    }

    [Fact]
    public void AHubOfItsOwnWritesEveryLine()
    {
        Assert.Equal(LogLevel.Debug, new LogHub().Least);
    }
}
