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
    public void APluginsIconIsSharedForTheMenuAndAMissingOneIsLeftOut()
    {
        var withIcon = PluginKit.UniqueId("icon");
        var without = PluginKit.UniqueId("noicon");
        var dir = PluginKit.Write(_f.Runtime.Paths.Plugins, withIcon, "", "icon: art/icon.png\n");
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(dir, "art"));
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "art", "icon.png"), new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        PluginKit.Write(_f.Runtime.Paths.Plugins, without, "", "icon: art/icon.png\n");
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        var json = _f.Runtime.Bridge.PluginsJson();
        Assert.Contains($"\"icon\":\"proleak/icons/{withIcon}/icon.png\"", json);
        Assert.DoesNotContain("icon_path", json);
        var rows = Assert.IsAssignableFrom<System.Collections.Generic.IReadOnlyList<object?>>(ProLeak.Core.Text.JsonTree.Parse(json));
        var row = rows.Cast<System.Collections.Generic.IReadOnlyDictionary<string, object?>>().Single(r => r["id"] as string == without);
        Assert.Null(row["icon"]);
    }

    [Fact]
    public void ModsMenuInstallAddsTheMenuEntries()
    {
        _f.Game.UiSent.Clear();
        // As the start installs it: as the core.
        _f.Main.Run(() => _f.Host.Run(() =>
        {
            using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
            _f.Host.Runtime.InvokeMethod("install_mods_menu").Dispose();
        }));
        Assert.Equal(2, _f.Game.UiSent.Count(j => System.Text.RegularExpressions.Regex.IsMatch(j, "\"label\":\\s*\"Mods\"")));
    }

    // The Mods menu is ProLeak's own: a start that cannot install it fails as a whole.
    [Fact]
    public void AModsMenuThatCannotBeInstalledStopsTheStart()
    {
        _f.Main.Run(() => _f.Host.Run(() =>
        {
            using (Py.GIL()) { PythonEngine.Exec("import proleak._mods as m\nm._real_install = m.install\ndef _broken():\n    raise RuntimeError('no menu')\nm.install = _broken"); }
        }));
        try
        {
            var failed = Assert.Throws<System.InvalidOperationException>(() => _f.Main.Run(() => _f.Runtime.LoadPlugins()));
            Assert.StartsWith("the Mods menu could not be installed", failed.Message);
            Assert.Contains("no menu", failed.Message);
        }
        finally
        {
            _f.Main.Run(() => _f.Host.Run(() =>
            {
                using (Py.GIL()) { PythonEngine.Exec("import proleak._mods as m\nm.install = m._real_install"); }
            }));
        }
    }

    [Fact]
    public void AModsMenuThatInstallsLetsTheStartGoOn()
    {
        _f.Main.Run(() => _f.Runtime.LoadPlugins());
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

    private sealed class Inline : ProLeak.Core.Distribution.IWorker
    {
        public void Run<T>(System.Func<T> work, System.Action<T> done) => done(work());
    }

    private sealed class Offline : ProLeak.Core.Distribution.IFetch
    {
        public void Fetch(string url, long maxBytes, System.Action<byte[]?, string?> done) => done(null, "offline");

        public void FetchIfChanged(string url, long maxBytes, string? etag, System.Action<ProLeak.Core.Distribution.Fetched> done) =>
            done(new ProLeak.Core.Distribution.Fetched(null, null, false, "offline"));

        public void Locate(string url, System.Action<string?, string?> done) => done(null, "offline");
    }

    [Fact]
    public void DistributionCallsAreForTheModsMenuOnly()
    {
        var d = new ProLeak.Core.Distribution.Distributor(new ProLeak.Core.Distribution.DistributorOptions
        {
            GameRoot = System.IO.Path.GetDirectoryName(_f.Runtime.Paths.Root)!,
            CoreVersion = ProLeak.Core.Versioning.SemVer.Parse("0.1.0"),
            CoreRepo = "a/b",
            AuthorityUrl = "https://example.invalid/authority.json",
        }, new Offline(), _f.Runtime.Plugins, new Inline());
        _f.Main.Run(() => _f.Runtime.AttachDistribution(d));
        _f.Main.Run(() => d.Start());
        Assert.Contains("could not be reached", _f.Runtime.Bridge.DistributionJson());
        Assert.Throws<System.ArgumentException>(() => _f.Runtime.Bridge.InstallPlugin("x"));
        Assert.Throws<System.ArgumentException>(() => _f.Runtime.Bridge.UpdatePlugin("x"));
        Assert.Throws<System.ArgumentException>(() => _f.Runtime.Bridge.UpdateProLeak());
        Assert.Throws<System.ArgumentException>(() => _f.Runtime.Bridge.BrowsePlugins());
        var answers = _f.Main.Run(() => _f.Host.Run(() =>
        {
            using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
            _f.Runtime.Bridge.BrowsePlugins();
            return new[] { _f.Runtime.Bridge.InstallPlugin("x"), _f.Runtime.Bridge.UpdatePlugin("x"), _f.Runtime.Bridge.UpdateProLeak() };
        }));
        Assert.Contains("could not be reached", answers[0]);
        Assert.Contains("could not be reached", answers[1]);
        Assert.Contains("no newer", answers[2]);
    }
}
