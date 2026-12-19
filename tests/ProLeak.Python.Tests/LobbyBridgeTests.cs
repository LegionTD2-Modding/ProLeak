using System.Linq;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

// The lobby's members and the player's Steam friends are the Mods menu's to read.
[Collection("python")]
public class LobbyBridgeTests
{
    private readonly PythonFixture _f;

    public LobbyBridgeTests(PythonFixture f) => _f = f;

    private string Plugin(string stem, string main)
    {
        var id = PluginKit.UniqueId(stem);
        PluginKit.Write(_f.Runtime.Paths.Plugins, id, "import proleak._runtime as r\nb = r.bridge()\nseen = r._lobby_seen = []\n" + main);
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        Assert.True(_f.Runtime.Plugins.IsRunning(id), string.Join("\n", _f.Errors.Select(e => e.Tb)));
        return id;
    }

    private string Seen() => _f.Main.Run(() =>
    {
        using (Py.GIL()) { return PythonEngine.Eval("','.join(__import__('proleak._runtime').__dict__['_runtime']._lobby_seen)").ToString() ?? ""; }
    });

    [Fact]
    public void APluginCannotReadTheLobbyOrTheFriendsList()
    {
        Plugin("lobbyread", @"
for name in ('LobbyJson', 'FriendsPickerJson', 'LobbyInstallJson'):
    try:
        getattr(b, name)()
        seen.append(name + ':read')
    except Exception as e:
        seen.append(name + ':' + type(e).__name__)
");
        Assert.Equal("LobbyJson:ArgumentException,FriendsPickerJson:ArgumentException,LobbyInstallJson:ArgumentException", Seen());
    }

    [Fact]
    public void TheModsMenuReadsThem()
    {
        var (lobby, picker, install) = _f.Main.Run(() => _f.Host.Run(() =>
        {
            using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
            return (_f.Runtime.Bridge.LobbyJson(), _f.Runtime.Bridge.FriendsPickerJson(), _f.Runtime.Bridge.LobbyInstallJson());
        }));
        Assert.Equal(("{\"available\": false}", "[]", "null"), (lobby, picker, install));
    }
}
