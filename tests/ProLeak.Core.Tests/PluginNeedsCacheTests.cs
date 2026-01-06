using System;
using System.IO;
using ProLeak.Core.Manifest;
using Xunit;

namespace ProLeak.Core.Tests;

public class PluginNeedsCacheTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-needs-" + Guid.NewGuid().ToString("N"));

    public PluginNeedsCacheTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string Plugin(string name, string code)
    {
        var dir = Path.Combine(_dir, name);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "main.py"), code);
        return dir;
    }

    [Fact]
    public void TheSourceHashFollowsThePluginsOwnPythonOnly()
    {
        var dir = Plugin("p", "import proleak\n");
        var first = PluginNeedsCache.SourceHash(dir);
        Directory.CreateDirectory(Path.Combine(dir, "vendor"));
        File.WriteAllText(Path.Combine(dir, "vendor", "lib.py"), "x = 1\n");
        File.WriteAllText(Path.Combine(dir, "notes.txt"), "not code\n");
        Assert.Equal(first, PluginNeedsCache.SourceHash(dir));
        File.WriteAllText(Path.Combine(dir, "main.py"), "import proleak\nproleak.chat.say('x')\n");
        Assert.NotEqual(first, PluginNeedsCache.SourceHash(dir));
        File.WriteAllText(Path.Combine(dir, "main.py"), "import proleak\n");
        File.WriteAllText(Path.Combine(dir, "other.py"), "");
        Assert.NotEqual(first, PluginNeedsCache.SourceHash(dir));
    }

    [Fact]
    public void NeedsAreKeptUnderTheirKeyAcrossStarts()
    {
        var file = Path.Combine(_dir, "plugin-needs.json");
        var cache = new PluginNeedsCache(file);
        Assert.Null(cache.Get("a.b", "k1"));
        cache.Put("a.b", "k1", new[] { ("chat", "proleak.chat.say") });
        cache.Save();
        var again = new PluginNeedsCache(file);
        Assert.Equal(new[] { ("chat", "proleak.chat.say") }, again.Get("a.b", "k1"));
        // Another key (the plugin or ProLeak changed) is a miss.
        Assert.Null(again.Get("a.b", "k2"));
    }

    [Fact]
    public void ADamagedFileIsAnEmptyCache()
    {
        var file = Path.Combine(_dir, "plugin-needs.json");
        File.WriteAllText(file, "{ not json");
        var cache = new PluginNeedsCache(file);
        Assert.Null(cache.Get("a.b", "k1"));
        cache.Put("a.b", "k1", Array.Empty<(string, string)>());
        cache.Save();
        Assert.NotNull(new PluginNeedsCache(file).Get("a.b", "k1"));
    }
}
