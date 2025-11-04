using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Config;
using ProLeak.Core.Manifest;
using Xunit;

namespace ProLeak.Core.Tests;

public class SettingKindsTests
{
    private static readonly SettingSpec Lanes = new("lanes", SettingType.Multi, "Lanes", new[] { "left" },
        values: new[] { "left", "middle", "right" });

    private static readonly SettingSpec ViewKey = new("view_key", SettingType.Key, "View key", "V");

    private static ManifestResult Parse(string settings) => ManifestParser.Parse(
        "id: a.b\nname: A\nversion: 1.0.0\nauthor: x\nproleak: \">=0.1\"\nsettings:\n" + settings, "a.b");

    [Fact]
    public void AMultiSelectTakesAListOfItsChoicesInTheirOrder()
    {
        Assert.True(Lanes.TryCoerce(new List<object?> { "right", "left", "right" }, out var v, out _));
        Assert.Equal(new[] { "left", "right" }, Assert.IsAssignableFrom<IReadOnlyList<string>>(v));
    }

    [Fact]
    public void AMultiSelectReadsItsSavedLine()
    {
        Assert.True(Lanes.TryCoerce("middle,left", out var v, out _));
        Assert.Equal(new[] { "left", "middle" }, Assert.IsAssignableFrom<IReadOnlyList<string>>(v));
        Assert.True(Lanes.TryCoerce("", out var none, out _));
        Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<string>>(none));
    }

    [Fact]
    public void AMultiSelectRefusesAnUnknownItem()
    {
        Assert.False(Lanes.TryCoerce(new List<object?> { "left", "top" }, out _, out var reason));
        Assert.Contains("left, middle, right", reason);
        Assert.False(Lanes.TryCoerce(true, out _, out _));
    }

    [Fact]
    public void AKeyTakesAKeyName()
    {
        Assert.True(ViewKey.TryCoerce("F12", out var v, out _));
        Assert.Equal("F12", v);
        Assert.True(ViewKey.TryCoerce("Alpha1", out _, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Page Up")]
    [InlineData("1x")]
    public void AKeyRefusesWhatIsNotAKeyName(string name)
    {
        Assert.False(ViewKey.TryCoerce(name, out _, out var reason));
        Assert.Contains("key name", reason);
    }

    [Fact]
    public void AMultiSelectSurvivesASaveAndALoad()
    {
        var path = Path.Combine(Path.GetTempPath(), "proleak-multi-" + Guid.NewGuid().ToString("N") + ".yml");
        try
        {
            var values = new Dictionary<string, object?> { ["lanes"] = new[] { "left", "right" } };
            PluginSettingsStore.Save(path, values);
            var loaded = PluginSettingsStore.Load(path, new[] { Lanes });
            Assert.Empty(loaded.Warnings);
            Assert.Equal(new[] { "left", "right" }, Assert.IsAssignableFrom<IReadOnlyList<string>>(loaded.Values["lanes"]));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void TheManifestDeclaresMultiAndKeySettings()
    {
        var r = Parse("  lanes: {type: multi, values: [left, right], default: [right]}\n  view: {type: key, default: V}\n");
        Assert.Empty(r.Errors);
        Assert.Equal(new[] { "right" }, Assert.IsAssignableFrom<IReadOnlyList<string>>(r.Manifest!.Settings[0].Default));
        Assert.Equal(("V", SettingType.Key), (r.Manifest.Settings[1].Default, r.Manifest.Settings[1].Type));
    }

    [Theory]
    [InlineData("  lanes: {type: multi, default: []}\n", "multi needs values")]
    [InlineData("  lanes: {type: multi, values: [\"a,b\", c], default: []}\n", "comma")]
    public void TheManifestRefusesABadMultiSelect(string settings, string reason)
    {
        var r = Parse(settings);
        Assert.Contains(r.Errors, e => e.Reason.Contains(reason));
    }

    [Fact]
    public void DifferentDefaultListsAreDifferentSettings()
    {
        var other = new SettingSpec("lanes", SettingType.Multi, "Lanes", new[] { "right" }, values: new[] { "left", "middle", "right" });
        Assert.False(Lanes.SameAs(other));
        Assert.True(Lanes.SameAs(new SettingSpec("lanes", SettingType.Multi, "Lanes", new[] { "left" }, values: new[] { "left", "middle", "right" })));
    }
}
