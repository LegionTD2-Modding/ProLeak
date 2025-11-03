using System;
using System.IO;
using ProLeak.Core.Config;
using ProLeak.Core.Manifest;
using ProLeak.Core.Text;
using Xunit;

namespace ProLeak.Core.Tests;

// YamlDotNet throws InvalidOperationException, not YamlException, on a comment inside a flow mapping.
public class YamlRobustnessTests
{
    private const string Broken = "a: {b: x #}\nc: {d: e}\n";

    private static string Temp(string text)
    {
        var path = Path.Combine(Path.GetTempPath(), "proleak-yaml-" + Guid.NewGuid().ToString("N") + ".yml");
        File.WriteAllText(path, text);
        return path;
    }

    [Fact]
    public void ABrokenManifestIsAnError()
    {
        var r = ManifestParser.Parse("id: a.b\n" + Broken, "a.b");
        Assert.Null(r.Manifest);
        Assert.NotEmpty(r.Errors);
    }

    [Fact]
    public void BrokenSettingsFallBackToDefaults()
    {
        var path = Temp(Broken);
        try
        {
            var load = PluginSettingsStore.Load(path, Array.Empty<SettingSpec>());
            Assert.Single(load.Warnings);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void ABrokenCoreConfigFallsBackToDefaults()
    {
        var path = Temp(Broken);
        try
        {
            Assert.NotEmpty(CoreConfig.Load(path).Warnings);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void BrokenJsonIsRefused()
    {
        Assert.Throws<ArgumentException>(() => JsonTree.Parse("{\"a\": {\"b\": \"x\" #}\n, \"c\": {\"d\": 1}}"));
    }
}
