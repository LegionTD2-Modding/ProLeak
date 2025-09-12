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

    [Fact]
    public void ANameSuffixPlateDecoratesTheUnitName()
    {
        var reg = new NameplateRegistry();
        var plain = reg.Add("p.a", 5, "hp", "");
        Assert.Equal("Mudman", reg.DecorateName("Mudman", 5, -1));
        var tag = reg.Add("p.a", 5, "kidev", "", nameSuffix: true);
        Assert.Equal("Mudman (kidev)", reg.DecorateName("Mudman", 5, -1));
        reg.SetText(tag, "<b>x</b> & co");
        Assert.Equal("Mudman (&lt;b&gt;x&lt;/b&gt; &amp; co)", reg.DecorateName("Mudman", 5, -1));
        Assert.Equal("Mudman (&lt;b&gt;x&lt;/b&gt; &amp; co)", reg.DecorateName("Mudman", 9, 5));
        reg.Remove(tag);
        Assert.Equal("Mudman", reg.DecorateName("Mudman", 5, -1));
        reg.Remove(plain);
    }

    [Fact]
    public void APlateMadeBeforeItsUnitAppearsSurvivesThatUnitsActivation()
    {
        // tower.built comes before the game activates the tower as a new unit.
        var reg = new NameplateRegistry();
        var early = reg.Add("p.a", 6, "Kidev", "", pending: true);
        Assert.Empty(reg.OnUnitActivated(6, newUnit: true));
        Assert.Equal(new[] { early }, reg.OwnedBy("p.a"));
        // A later new unit on the same id is someone else.
        Assert.Equal(new[] { early }, reg.OnUnitActivated(6, newUnit: true));
    }
}
