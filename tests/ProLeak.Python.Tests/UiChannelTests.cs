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
}
