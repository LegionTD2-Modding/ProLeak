using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class StreamBridgeTests : IDisposable
{
    private readonly PythonFixture _f;

    public StreamBridgeTests(PythonFixture f)
    {
        _f = f;
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        _f.Runtime.Config.StreamPort = (probe.LocalEndpoint as IPEndPoint)!.Port;
        probe.Stop();
    }

    public void Dispose()
    {
        _f.Runtime.Stream.Set(false);
    }

    private string TokenFile => Path.Combine(_f.Runtime.Paths.Data, "stream.json");

    private string? AsCore(Func<string?> call) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
        return call();
    }));

    [Fact]
    public void OnlyTheModsMenuTurnsTheStreamOnAndOff()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.SetStream(true));
        Assert.False(File.Exists(TokenFile));
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetStream(true)));
        Assert.True(File.Exists(TokenFile));
        Assert.True(_f.Runtime.Config.Stream);
        Assert.Contains("\"running\":true", _f.Runtime.Bridge.StreamStatusJson());
        Assert.Contains($"\"port\":{_f.Runtime.Config.StreamPort}", _f.Runtime.Bridge.StreamStatusJson());
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetStream(false)));
        Assert.False(File.Exists(TokenFile));
        Assert.Contains("\"running\":false", _f.Runtime.Bridge.StreamStatusJson());
        Assert.DoesNotContain("stream: true", File.ReadAllText(_f.Runtime.Paths.CoreConfigPath));
    }

    [Fact]
    public void ABusyPortIsReportedInTheStatus()
    {
        var busy = new TcpListener(IPAddress.Loopback, _f.Runtime.Config.StreamPort);
        busy.Start();
        try
        {
            Assert.Contains("in use", AsCore(() => _f.Runtime.Bridge.SetStream(true)));
            Assert.Contains("in use", _f.Runtime.Bridge.StreamStatusJson());
            Assert.False(File.Exists(TokenFile));
        }
        finally
        {
            busy.Stop();
        }
    }

    [Fact]
    public void EventsReachTheRingOnlyForSubscribers()
    {
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetStream(true)));
        Assert.False(_f.Runtime.Stream.Wants("chat.send"));
    }

    private string TokenNow() =>
        Assert.IsType<string>(Assert.IsAssignableFrom<System.Collections.Generic.IReadOnlyDictionary<string, object?>>(
            ProLeak.Core.Text.JsonTree.Parse(File.ReadAllText(TokenFile)))["token"]);

    [Fact]
    public void TheTokenIsKeptAcrossRestartsOfTheStream()
    {
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetStream(true)));
        var first = TokenNow();
        Assert.Equal(first, _f.Runtime.Config.StreamToken);
        Assert.Contains($"stream_token: {first}", File.ReadAllText(_f.Runtime.Paths.CoreConfigPath));
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetStream(false)));
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetStream(true)));
        Assert.Equal(first, TokenNow());
    }

    [Fact]
    public void OnlyTheModsMenuRenewsTheToken()
    {
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetStream(true)));
        var first = TokenNow();
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.RenewStreamToken());
        Assert.Equal(first, TokenNow());
        Assert.Null(AsCore(() => _f.Runtime.Bridge.RenewStreamToken()));
        var second = TokenNow();
        Assert.NotEqual(first, second);
        Assert.Equal(second, _f.Runtime.Config.StreamToken);
        Assert.Contains($"stream_token: {second}", File.ReadAllText(_f.Runtime.Paths.CoreConfigPath));
    }
}
