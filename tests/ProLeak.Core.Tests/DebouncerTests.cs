using System;
using ProLeak.Core.Runtime;
using Xunit;

namespace ProLeak.Core.Tests;

public class DebouncerTests
{
    [Fact]
    public void FiresOnceAfterTheQuietPeriod()
    {
        var clock = new FakeClock();
        var d = new Debouncer(clock, TimeSpan.FromMilliseconds(300));
        d.Touch("a");
        clock.Now += TimeSpan.FromMilliseconds(200);
        d.Touch("a");
        clock.Now += TimeSpan.FromMilliseconds(200);
        Assert.Empty(d.Due());
        clock.Now += TimeSpan.FromMilliseconds(150);
        Assert.Equal(new[] { "a" }, d.Due());
        Assert.Empty(d.Due());
    }

    [Fact]
    public void KeysAreIndependent()
    {
        var clock = new FakeClock();
        var d = new Debouncer(clock, TimeSpan.FromMilliseconds(300));
        d.Touch("a");
        clock.Now += TimeSpan.FromMilliseconds(250);
        d.Touch("b");
        clock.Now += TimeSpan.FromMilliseconds(100);
        Assert.Equal(new[] { "a" }, d.Due());
    }
}
