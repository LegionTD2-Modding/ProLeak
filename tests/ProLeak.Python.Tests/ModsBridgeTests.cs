using System.Linq;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class ModsBridgeTests
{
    private readonly PythonFixture _f;
    public ModsBridgeTests(PythonFixture f) => _f = f;

    [Fact]
    public void PluginsJsonListsLoadedAndRefusedPlugins()
    {
        var good = PluginKit.UniqueId("listed");
        var bad = PluginKit.UniqueId("refused");
        PluginKit.Write(_f.Runtime.Paths.Plugins, good, "", "settings:\n  n: {type: int, default: 3, min: 1, max: 9}\n");
        PluginKit.Write(_f.Runtime.Paths.Plugins, bad, "", version: "one");
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        var json = _f.Runtime.Bridge.PluginsJson();
        Assert.Contains($"\"id\":\"{good}\"", json);
        Assert.Contains("\"state\":\"Loaded\"", json);
        Assert.Contains("\"key\":\"n\"", json);
        Assert.Contains($"\"id\":\"{bad}\"", json);
        Assert.Contains("\"state\":\"Refused\"", json);
    }

    [Fact]
    public void ModsMenuInstallAddsTheMenuEntries()
    {
        _f.Game.UiSent.Clear();
        _f.Main.Run(() => _f.Host.Run(() => _f.Host.Runtime.InvokeMethod("install_mods_menu").Dispose()));
        Assert.Equal(2, _f.Game.UiSent.Count(j => System.Text.RegularExpressions.Regex.IsMatch(j, "\"label\":\\s*\"Mods\"")));
    }
}
