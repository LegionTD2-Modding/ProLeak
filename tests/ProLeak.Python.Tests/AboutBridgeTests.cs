using System;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class AboutBridgeTests
{
    private readonly PythonFixture _f;

    public AboutBridgeTests(PythonFixture f) => _f = f;

    private string? AsCore(Func<string?> call) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
        return call();
    }));

    [Fact]
    public void TheModsMenuOpensProLeaksOwnPages()
    {
        _f.Game.Opened.Clear();
        Assert.Null(AsCore(() => _f.Runtime.Bridge.OpenLink("github")));
        Assert.Null(AsCore(() => _f.Runtime.Bridge.OpenLink("website")));
        Assert.Null(AsCore(() => _f.Runtime.Bridge.OpenLink("kofi")));
        Assert.Equal(new[] { "https://github.com/LegionTD2-Modding/ProLeak", "https://proleak.kidev.org/", "https://ko-fi.com/I0H3297ZTK" },
            _f.Game.Opened);
    }

    [Fact]
    public void NoOtherAddressAndNoPluginOpensAPage()
    {
        _f.Game.Opened.Clear();
        Assert.Equal("no link named https://example.com/", AsCore(() => _f.Runtime.Bridge.OpenLink("https://example.com/")));
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.OpenLink("github"));
        Assert.Empty(_f.Game.Opened);
    }
}
