using ProLeak.Core.Logging;
using Xunit;

namespace ProLeak.Core.Tests;

public class GameLogMarkTests
{
    [Fact]
    public void TheNoteNamesProLeakAndEachRunningPluginWithItsVersion()
    {
        var line = GameLogMark.Line("0.8.0", new[] { ("kidev.gate-breaker", "1.3.0"), ("kidev.unit-tags", "1.0.2") });
        Assert.Equal("TAINTED GAME: ProLeak v0.8.0 is running, with plugins kidev.gate-breaker 1.3.0, kidev.unit-tags 1.0.2. "
            + "Issues in this log may come from ProLeak.", line);
    }

    [Fact]
    public void TheNoteSaysSoWhenNoPluginRuns()
    {
        Assert.Contains("ProLeak v0.8.0 is running, with no plugins.", GameLogMark.Line("0.8.0", new (string, string)[0]));
        Assert.Contains("with plugin kidev.unit-tags 1.0.2.", GameLogMark.Line("0.8.0", new[] { ("kidev.unit-tags", "1.0.2") }));
    }

    [Fact]
    public void TheHtmlNoteIsRedAndEscaped()
    {
        var html = GameLogMark.Html("a <b> & c");
        Assert.StartsWith("<e style=\"", html);
        Assert.Contains("#ff0000", html);
        Assert.Contains("a &lt;b&gt; &amp; c", html);
        Assert.EndsWith("</e>", html);
    }
}
