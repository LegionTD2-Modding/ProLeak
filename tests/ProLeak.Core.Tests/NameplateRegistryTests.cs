using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class NameplateRegistryTests
{
    [Fact]
    public void NameplateRemovedOnDeath()
    {
        var r = new NameplateRegistry();
        var a = r.Add("p.a", 12, "kidev", "");
        var b = r.Add("p.b", 12, "other", "");
        var c = r.Add("p.a", 13, "keep", "");
        Assert.Equal(new[] { a, b }, r.OnUnitDied(12).OrderBy(x => x));
        Assert.Equal(new[] { c }, r.OwnedBy("p.a"));
        // The id is reused by a new unit: nothing follows it until a plugin asks again.
        Assert.Empty(r.OnUnitDied(12));
    }

    [Fact]
    public void RemoveIsIdempotent()
    {
        var r = new NameplateRegistry();
        var a = r.Add("p.a", 1, "x", "");
        Assert.True(r.Remove(a));
        Assert.False(r.Remove(a));
    }

    [Fact]
    public void ANewUnitOnAReusedIdDropsTheOldPlates()
    {
        var reg = new NameplateRegistry();
        var h = reg.Add("p.a", 7, "old", "");
        Assert.Empty(reg.OnUnitActivated(7, newUnit: false));
        Assert.Equal(new[] { h }, reg.OnUnitActivated(7, newUnit: true));
        Assert.Empty(reg.OwnedBy("p.a"));
    }
}
