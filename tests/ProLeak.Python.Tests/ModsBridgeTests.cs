using System.Linq;
using Python.Runtime;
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

    [Fact]
    public void OnlyTheModsMenuMayChangeOtherPlugins()
    {
        var id = PluginKit.UniqueId("caller");
        PluginKit.Write(_f.Runtime.Paths.Plugins, id, "");
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        _f.Main.Run(() =>
        {
            using (Py.GIL())
            {
                PythonEngine.Exec(
                    "import proleak._runtime as r\nr._caller_results = []\nr._real_ui_event = r.ui_event\n" +
                    "def probe(owner, message):\n" +
                    "    try:\n        r.bridge().ReloadPlugin('" + id + "')\n        r._caller_results.append(owner + ':ok')\n" +
                    "    except Exception as e:\n        r._caller_results.append(owner + ':refused')\n" +
                    "r.ui_event = probe");
            }
        });
        try
        {
            _f.Main.Run(() => _f.Runtime.Ui.FromGame("{\"op\":\"menu.click\",\"id\":\"core/menu/1\"}"));
            _f.Main.Run(() => _f.Runtime.Ui.FromGame("{\"op\":\"menu.click\",\"id\":\"" + id + "/menu/1\"}"));
            var results = _f.Main.Run(() =>
            {
                using (Py.GIL())
                {
                    return PythonEngine.Eval("','.join(__import__('proleak._runtime').__dict__['_runtime']._caller_results)").ToString();
                }
            });
            Assert.Equal($"core:ok,{id}:refused", results);
            Assert.Throws<System.ArgumentException>(() => _f.Runtime.Bridge.ReloadPlugin(id));   // no caller at all
        }
        finally
        {
            _f.Main.Run(() =>
            {
                using (Py.GIL()) { PythonEngine.Exec("import proleak._runtime as r\nr.ui_event = r._real_ui_event"); }
            });
        }
    }
}
