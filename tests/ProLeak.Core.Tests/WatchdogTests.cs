using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using ProLeak.Core.Drift;
using Xunit;

namespace ProLeak.Core.Tests;

public class WatchdogTests
{
    private static Assembly Load(string name) =>
        new AssemblyLoadContext(name + "-watchdog", isCollectible: true).LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, name + ".dll"));

    [Fact]
    public void AnUnknownMessageIsCountedOncePerKind()
    {
        var u = new UnknownMessages();
        var t0 = new DateTime(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);
        Assert.True(u.Seen("NewThingMessage", 2, 371, t0));
        Assert.False(u.Seen("NewThingMessage", 2, 371, t0.AddSeconds(5)));
        u.Seen("", 2, 380, t0.AddSeconds(6));
        var all = u.All;
        Assert.Equal(2, all.Count);
        var first = all.Single(x => x.Subject == 371);
        Assert.Equal(("NewThingMessage", 2, t0), (first.Name, first.Count, first.FirstSeen));
        Assert.Equal("(2, 380)", all.Single(x => x.Subject == 380).Name);
    }

    [Fact]
    public void AShortReadMarksTheMessageOnce()
    {
        var u = new UnknownMessages();
        Assert.True(u.ReadShort("SetWaveNumberMessage", 4));
        Assert.False(u.ReadShort("SetWaveNumberMessage", 4));
        Assert.Equal(new[] { "SetWaveNumberMessage" }, u.Broken);
        Assert.Contains("4 bytes", u.All.Single(x => x.Name == "SetWaveNumberMessage").Detail);
    }

    [Fact]
    public void TheRecorderRunsOnlyWhileTheTicketIsOnTheHandshakeTag()
    {
        Assert.Null(RecorderSecurity.Check(Load("DriftA").GetType("Fixtures.Net.AuthenticateSessionTicketMessage")));
        Assert.Contains("tag 1", RecorderSecurity.Check(Load("DriftB").GetType("Fixtures.Net.AuthenticateSessionTicketMessage")));
        Assert.Contains("missing", RecorderSecurity.Check(null));
    }
}
