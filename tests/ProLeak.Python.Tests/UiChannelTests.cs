using System.Linq;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class UiChannelTests
{
    private readonly PythonFixture _f;

    public UiChannelTests(PythonFixture f)
    {
        _f = f;
        _f.Game.UiSent.Clear();
    }

    [Fact]
    public void PluginMessagesReachTheGameAndForeignIdsAreRefused()
    {
        Assert.Null(_f.Runtime.Ui.Send("t.ui", "{\"op\":\"toast\",\"header\":\"h\",\"text\":\"t\",\"seconds\":1}"));
        Assert.NotNull(_f.Runtime.Ui.Send("t.ui", "{\"op\":\"page.open\",\"id\":\"core/mods\"}"));
        Assert.Single(_f.Game.UiSent);
    }

    [Fact]
    public void GameMessagesAreRoutedToTheOwnersPython()
    {
        var id = PluginKit.UniqueId("uiroute");
        PluginKit.Write(_f.Runtime.Paths.Plugins, id,
            "from proleak import ui, log\n" +
            "def go():\n    log.info('clicked')\n" +
            "item = ui.main_menu.add('X', on_click=go)\n");
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        var add = _f.Game.UiSent.Single(j => j.Contains("menu.add") && j.Contains(id + "/menu/"));
        var itemId = System.Text.RegularExpressions.Regex.Match(add, "\"id\":\\s*\"([^\"]+)\"").Groups[1].Value;
        _f.Main.Run(() => _f.Runtime.Ui.FromGame("{\"op\":\"menu.click\",\"id\":\"" + itemId + "\"}"));
        Assert.True(_f.Ring.Snapshot(id).Any(r => r.Message == "clicked"), string.Join(" / ", _f.Ring.Snapshot().TakeLast(6).Select(r => r.Source + ": " + r.Message)));
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Unload, id));
        _f.Main.Run(() => _f.Runtime.Tick(_f.Runtime.Frame + 1));
        Assert.Contains(_f.Game.UiSent, j => j.Contains("menu.remove"));
    }

    [Fact]
    public void HostileGameMessagesNeverReachPython()
    {
        _f.Main.Run(() => _f.Runtime.Ui.FromGame("{\"op\":\"eval\",\"code\":\"x\"}"));
        _f.Main.Run(() => _f.Runtime.Ui.FromGame("{\"op\":\"menu.click\",\"id\":\"../../etc\"}"));
        Assert.Contains(_f.Ring.Snapshot("core"), r => r.Message.StartsWith("UI message dropped"));
    }

    [Fact]
    public void MessagesForUnknownOwnersNeverReachPython()
    {
        _f.Main.Run(() =>
        {
            using (Py.GIL())
            {
                PythonEngine.Exec("import proleak._runtime as r\nr._ui_calls = []\nr._real_ui_event = r.ui_event\n" +
                                  "r.ui_event = lambda owner, message: r._ui_calls.append(owner)");
            }
        });
        try
        {
            _f.Main.Run(() => _f.Runtime.Ui.FromGame("{\"op\":\"menu.click\",\"id\":\"nosuch.plugin/menu/1\"}"));
            _f.Main.Run(() => _f.Runtime.Ui.FromGame("{\"op\":\"menu.click\",\"id\":\"core/menu/1\"}"));
            var calls = _f.Main.Run(() =>
            {
                using (Py.GIL()) { return PythonEngine.Eval("','.join(__import__('proleak._runtime').__dict__['_runtime']._ui_calls)").ToString(); }
            });
            Assert.Equal("core", calls);
            Assert.Contains(_f.Ring.Snapshot("core"), r => r.Message.Contains("nosuch.plugin"));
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
