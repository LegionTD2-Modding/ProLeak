using System;
using System.IO;
using ProLeak.Core.Distribution;
using Xunit;

namespace ProLeak.Core.Tests;

public class DevPluginsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-devplugins-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) { Directory.Delete(_dir, true); }
    }

    [Theory]
    [InlineData("/games/Legion TD 2/ProLeak/plugins/x")]
    [InlineData("/games/Legion TD 2")]
    [InlineData("/games/legion td 2/BepInEx/")]
    [InlineData("/games")]
    [InlineData("/")]
    public void AFolderInOrAroundTheGameIsRefused(string folder) =>
        Assert.NotNull(DevPlugins.Refused(folder, "/games/Legion TD 2"));

    [Theory]
    [InlineData("/home/me/plugins/thing")]
    [InlineData("/games/Legion TD 2 plugins/thing")]
    public void AFolderElsewhereIsAccepted(string folder) => Assert.Null(DevPlugins.Refused(folder, "/games/Legion TD 2"));

    [Fact]
    public void ADevImportIsMarkedAndListed()
    {
        var plugins = Path.Combine(_dir, "plugins");
        Directory.CreateDirectory(Path.Combine(plugins, "dev.one"));
        Directory.CreateDirectory(Path.Combine(plugins, "reg.two"));
        Directory.CreateDirectory(Path.Combine(plugins, "hand.three"));
        PluginFolders.WriteDevSource(Path.Combine(plugins, "dev.one"), "/home/me/one", DateTime.UtcNow);
        PluginFolders.WriteSource(Path.Combine(plugins, "reg.two"), "a/two", new string('1', 40), DateTime.UtcNow);
        Assert.Equal(new[] { "dev.one" }, DevPlugins.Ids(plugins));
        var folders = new PluginFolders(_dir);
        Assert.True(folders.ReadSource("dev.one")!.Dev);
        Assert.False(folders.ReadSource("reg.two")!.Dev);
        Assert.Null(folders.ReadSource("hand.three"));
    }

    [Fact]
    public void ACopyKeepsAPluginsFilesAndLeavesTheRest()
    {
        var from = Path.Combine(_dir, "src");
        Directory.CreateDirectory(Path.Combine(from, ".git"));
        Directory.CreateDirectory(Path.Combine(from, "ui"));
        File.WriteAllText(Path.Combine(from, "plugin.yml"), "id: x");
        File.WriteAllText(Path.Combine(from, "main.py"), "");
        File.WriteAllText(Path.Combine(from, "ui", "page.js"), "");
        File.WriteAllText(Path.Combine(from, "run.exe"), "MZ");
        File.WriteAllText(Path.Combine(from, ".git", "config.py"), "");
        var to = Path.Combine(_dir, "to");
        var (skipped, error) = DevPlugins.Copy(from, to);
        Assert.Null(error);
        Assert.True(File.Exists(Path.Combine(to, "plugin.yml")));
        Assert.True(File.Exists(Path.Combine(to, "main.py")));
        Assert.True(File.Exists(Path.Combine(to, "ui", "page.js")));
        Assert.False(File.Exists(Path.Combine(to, "run.exe")));
        Assert.False(Directory.Exists(Path.Combine(to, ".git")));
        Assert.Contains("run.exe", skipped);
    }

    [Fact]
    public void WithDeveloperModeOffTheImportsAreDisabledAndTheOthersLeftAlone()
    {
        var plugins = Path.Combine(_dir, "plugins");
        Directory.CreateDirectory(Path.Combine(plugins, "dev.one"));
        Directory.CreateDirectory(Path.Combine(plugins, "hand.two"));
        PluginFolders.WriteDevSource(Path.Combine(plugins, "dev.one"), "/home/me/one", DateTime.UtcNow);
        var config = new ProLeak.Core.Config.CoreConfig { Dev = false };
        Assert.True(DevPlugins.DisableWhenOff(config, plugins));
        Assert.Equal(new[] { "dev.one" }, config.Disabled);
        Assert.False(DevPlugins.DisableWhenOff(config, plugins));
    }

    [Fact]
    public void WithDeveloperModeOnTheImportsKeepTheirState()
    {
        var plugins = Path.Combine(_dir, "plugins");
        Directory.CreateDirectory(Path.Combine(plugins, "dev.one"));
        PluginFolders.WriteDevSource(Path.Combine(plugins, "dev.one"), "/home/me/one", DateTime.UtcNow);
        var config = new ProLeak.Core.Config.CoreConfig { Dev = true };
        Assert.False(DevPlugins.DisableWhenOff(config, plugins));
        Assert.Empty(config.Disabled);
    }
}
