using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ProLeak.Core.World;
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
    public void EventsReachTheRingOnlyWhileAClientIsConnected()
    {
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetStream(true)));
        Assert.False(_f.Runtime.Stream.Wants("chat.send"));
    }

    [Fact]
    public void OnlyTheModsMenuSetsTheSharesAndTheyAreSavedAndShown()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.SetStreamShares(false, true, true, 20));
        AsCore(() =>
        {
            _f.Runtime.Bridge.SetStreamShares(false, true, true, 20);
            return null;
        });
        var status = _f.Runtime.Bridge.StreamStatusJson();
        Assert.Contains("\"events\":false", status);
        Assert.Contains("\"log\":true", status);
        Assert.Contains("\"world\":true", status);
        Assert.Contains("\"rate\":20", status);
        Assert.Contains("stream_world_rate: 20", File.ReadAllText(_f.Runtime.Paths.CoreConfigPath));
        Assert.ThrowsAny<Exception>(() => AsCore(() =>
        {
            _f.Runtime.Bridge.SetStreamShares(true, false, true, 31);
            return null;
        }));
        AsCore(() =>
        {
            _f.Runtime.Bridge.SetStreamShares(true, false, true, 10);
            return null;
        });
    }

    private static WorldFrame World(float x) => new()
    {
        Frame = 1, Wave = 3, Phase = "fight",
        Units = new[] { new UnitState { Id = 5, Type = "mudman_unit_id", Class = "ai_fighter", X = x, Z = 80f, Hp = 10f, MaxHp = 10f, Alive = true } },
    };

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<float>> NoRegions = new Dictionary<string, IReadOnlyList<float>>();

    private async Task<ClientWebSocket> Client()
    {
        var ws = new ClientWebSocket();
        await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{_f.Runtime.Config.StreamPort}/?token={TokenNow()}"), CancellationToken.None);
        return ws;
    }

    private static async Task<string?> Receive(ClientWebSocket ws, int timeoutMs = 3000)
    {
        using var cts = new CancellationTokenSource(timeoutMs);
        var buffer = new byte[1 << 20];
        try
        {
            var r = await ws.ReceiveAsync(buffer, cts.Token);
            return Encoding.UTF8.GetString(buffer, 0, r.Count);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    [Fact]
    public async Task TheWorldGoesOutAtItsRateWholeFirst()
    {
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetStream(true)));
        using var ws = await Client();
        Assert.Contains("\"world\":10", await Receive(ws));
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!_f.Runtime.Stream.Wants("chat.send") && DateTime.UtcNow < deadline) { await Task.Delay(10); }
        // A second of frames 40 ms apart, the unit moving each frame: ten world messages.
        for (var ms = 0; ms < 1000; ms += 40) { _f.Runtime.Stream.Tick(() => World(ms / 100f), () => NoRegions, ms); }
        var types = new List<string>();
        while (await Receive(ws, 500) is { } m) { types.Add(m); }
        Assert.Equal(10, types.Count);
        Assert.StartsWith("{\"type\":\"world\"", types[0]);
        Assert.All(types.Skip(1), m => Assert.StartsWith("{\"type\":\"world.update\"", m));
    }

    [Fact]
    public void TheWorldIsNotReadWithoutAClient()
    {
        Assert.Null(AsCore(() => _f.Runtime.Bridge.SetStream(true)));
        var reads = 0;
        for (var ms = 0; ms < 1000; ms += 40) { _f.Runtime.Stream.Tick(() => { reads++; return World(1f); }, () => NoRegions, ms); }
        Assert.Equal(0, reads);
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
