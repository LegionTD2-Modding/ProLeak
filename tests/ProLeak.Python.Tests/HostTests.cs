using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using ProLeak.Core.Events;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class HostTests
{
    private readonly PythonFixture _f;

    public HostTests(PythonFixture f)
    {
        _f = f;
        _f.Faults.Clear();
        _f.Errors.Clear();
    }

    private PyObject Def(string code, string name) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var scope = Py.CreateScope();
        scope.Exec(code);
        return scope.Get(name);
    }));

    private static DictionaryPayload Chat(string text = "x") =>
        new(new Dictionary<string, object?> { ["text"] = text, ["all_chat"] = false });

    [Fact]
    public void PythonVersionIsThePin() =>
        Assert.StartsWith("3.12.", _f.Main.Run(() => _f.Host.Run(() =>
            PythonEngine.Eval("__import__('platform').python_version()").As<string>())));

    [Fact]
    public void HandlerEditsReachThePayload()
    {
        var fn = Def("def h(ev):\n    ev.text = ev.text.upper()\n", "h");
        using var sub = _f.Bus.Subscribe("chat.send", Phase.Pre, new PythonHandler(_f.Host, "t.edit", 0, fn, () => 50));
        var payload = Chat("gg");
        _f.Main.Run(() => _f.Bus.Pre("chat.send", payload, 1));
        Assert.Equal("GG", payload.Get("text"));
        Assert.Empty(_f.Faults);
    }

    [Fact]
    public void PythonListsReachTheListSetters()
    {
        var fn = Def(
            "from proleak import world\n" +
            "def h(ev):\n    ev.units = [world.Unit(7, 0), 8]\n    ev.types = ('imp_unit_id',)\n", "h");
        using var sub = _f.Bus.Subscribe("test.lists", Phase.Pre, new PythonHandler(_f.Host, "t.lists", 0, fn, () => 50));
        var payload = new DictionaryPayload(new Dictionary<string, object?> { ["units"] = new[] { 1 }, ["types"] = new[] { "a" } });
        _f.Main.Run(() => _f.Bus.Pre("test.lists", payload, 1));
        Assert.Empty(_f.Faults);
        Assert.Equal(new[] { 7, 8 }, payload.Get("units"));
        Assert.Equal(new[] { "imp_unit_id" }, payload.Get("types"));
    }

    [Fact]
    public void PythonExceptionBecomesAFaultWithTraceback()
    {
        var fn = Def("def h(ev):\n    raise ValueError('nope')\n", "h");
        using var sub = _f.Bus.Subscribe("chat.send", Phase.Pre, new PythonHandler(_f.Host, "t.err", 0, fn, () => 50));
        _f.Main.Run(() => _f.Bus.Pre("chat.send", Chat(), 1));
        var fault = Assert.Single(_f.Faults);
        var err = Assert.IsType<PluginErrorException>(fault.Error);
        Assert.Contains("ValueError: nope", err.PythonTraceback);
    }

    [Fact]
    public void RunawayHandlerIsInterruptedAndTheEventProceedsUnmodified()
    {
        var fn = Def("def h(ev):\n    while True:\n        pass\n", "h");
        using var sub = _f.Bus.Subscribe("chat.send", Phase.Pre, new PythonHandler(_f.Host, "t.spin", 0, fn, () => 50));
        var payload = Chat();
        var sw = Stopwatch.StartNew();
        var ctx = _f.Main.Run(() => _f.Bus.Pre("chat.send", payload, 1))!;
        Assert.True(sw.ElapsedMilliseconds < 500, $"took {sw.ElapsedMilliseconds} ms");
        Assert.IsType<PluginTimeoutException>(Assert.Single(_f.Faults).Error);
        Assert.False(ctx.Cancelled);
        Assert.Equal("x", payload.Get("text"));
        Assert.Equal(2, _f.Main.Run(() => _f.Host.Run(() => PythonEngine.Eval("1 + 1").As<int>())));
    }

    [Fact]
    public void AHandlerCutShortByItsCallersBudgetIsNotTheOneCharged()
    {
        var inner = Def("def h(ev):\n    while True:\n        pass\n", "h");
        using var innerSub = _f.Bus.Subscribe("chat.send", Phase.Pre, new PythonHandler(_f.Host, "t.inner", 0, inner, () => 10_000));
        Action send = () => _f.Bus.Pre("chat.send", Chat(), 1);
        var outer = _f.Main.Run(() => _f.Host.Run(() =>
        {
            using var scope = Py.CreateScope();
            scope.Set("send", send.ToPython());
            scope.Exec("def h(ev):\n    send()\n");
            return scope.Get("h");
        }));
        using var outerSub = _f.Bus.Subscribe("chat.send", Phase.Post, new PythonHandler(_f.Host, "t.outer", 0, outer, () => 50));
        _f.Main.Run(() => _f.Bus.Post("chat.send", Chat(), 1));
        Assert.True(Assert.IsType<PluginTimeoutException>(_f.Faults.Single(x => x.Owner == "t.inner").Error).ByCaller);
        Assert.False(Assert.IsType<PluginTimeoutException>(_f.Faults.Single(x => x.Owner == "t.outer").Error).ByCaller);
    }

    [Fact]
    public void ReadOnlyEditMapsToProLeakError()
    {
        var fn = Def(
            "from proleak.errors import ReadOnlyField\n" +
            "def h(ev):\n    try:\n        ev.text = 'x'\n    except ReadOnlyField:\n        print('mapped ok')\n", "h");
        using var sub = _f.Bus.Subscribe("chat.send", Phase.Post, new PythonHandler(_f.Host, "t.ro", 0, fn, () => 50));
        _f.Main.Run(() => _f.Bus.Post("chat.send", Chat(), 1));
        Assert.Empty(_f.Faults);
        Assert.Contains(_f.Ring.Snapshot("t.ro"), r => r.Message == "mapped ok");
    }

    [Fact]
    public void PrintIsRoutedToTheLogHubUnderTheCurrentOwner()
    {
        var fn = Def("def h(ev):\n    print('hello from py')\n", "h");
        using var sub = _f.Bus.Subscribe("chat.send", Phase.Pre, new PythonHandler(_f.Host, "t.print", 0, fn, () => 50));
        _f.Main.Run(() => _f.Bus.Pre("chat.send", Chat(), 1));
        Assert.Contains(_f.Ring.Snapshot("t.print"), r => r.Message == "hello from py");
    }

    [Fact]
    public void HandlerOffTheMainThreadRunsWithoutTheWatchdog()
    {
        var fn = Def("def h(ev):\n    ev.text = 'worker'\n", "h");
        using var sub = _f.Bus.Subscribe("chat.send", Phase.Pre, new PythonHandler(_f.Host, "t.worker", 0, fn, () => 50));
        var payload = Chat();
        _f.Bus.Pre("chat.send", payload, 1);   // xUnit pool thread, the way a network thread would call
        Assert.Equal("worker", payload.Get("text"));
    }

    [Fact]
    public void AdvancedTypeWorksOnlyOnLocalServers()
    {
        var casual = new ProLeak.Core.Gating.ConnectionStateMachine();
        casual.OnWelcome("MediumBots", false, null);
        _f.Conn.Current = casual.Current;
        Assert.Throws<ProLeak.Core.Gating.NotAllowedHereException>(() =>
            _f.Main.Run(() => _f.Runtime.Bridge.AdvancedType("t.adv", "System.Text.StringBuilder")));
        var local = new ProLeak.Core.Gating.ConnectionStateMachine();
        local.OnWelcome("Custom", true, "proleak-local:1");
        _f.Conn.Current = local.Current;
        Assert.Equal("System.Text.StringBuilder", _f.Main.Run(() => _f.Runtime.Bridge.AdvancedType("t.adv", "System.Text.StringBuilder")));
        _f.Conn.Current = ProLeak.Core.Gating.ConnectionSnapshot.Menu;
    }

    [Fact]
    public void InvokeCalledDirectlyFromCSharpRuns()
    {
        // The advanced API calls _runtime.invoke with no Python frame above it.
        var fn = Def("def h(x):\n    return x + 1\n", "h");
        var result = _f.Main.Run(() => _f.Host.Run(() =>
            _f.Host.Runtime.InvokeMethod("invoke", "t.direct".ToPython(), 50.ToPython(), fn, 41.ToPython()).As<int>()));
        Assert.Equal(42, result);
    }

    [Fact]
    public void PythonNoneReachesTheGameAsNoCallback()
    {
        var local = new ProLeak.Core.Gating.ConnectionStateMachine();
        local.OnWelcome("Custom", true, "proleak-local:1");
        _f.Conn.Current = local.Current;
        var post = Def("def h(i, a, r):\n    pass\n", "h");
        _f.Main.Run(() => _f.Host.Run(() => _f.Runtime.Bridge.AdvancedPatch("t.none", "A:B", PyObject.None, post)));
        Assert.Null(_f.Game.LastPatch.Pre);
        Assert.NotNull(_f.Game.LastPatch.Post);
        _f.Conn.Current = ProLeak.Core.Gating.ConnectionSnapshot.Menu;
    }

    // The engine's handler on the process-exit event (the AppDomain keeps the delegate).
    private static bool EngineHandlesProcessExit()
    {
        var field = typeof(AppDomain).GetField("ProcessExit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var handlers = (field?.GetValue(AppDomain.CurrentDomain) as Delegate)?.GetInvocationList() ?? Array.Empty<Delegate>();
        return handlers.Any(d => d.Method.DeclaringType == typeof(PythonEngine) && d.Method.Name == "OnProcessExit");
    }

    [Fact]
    public void ProcessExitSkipsTheEnginesShutdownOnceAsked()
    {
        // The test process then exits without the engine's shutdown, which nothing in it needs.
        Assert.True(EngineHandlesProcessExit());
        Assert.True(PythonHost.SkipShutdownAtExit());
        Assert.False(EngineHandlesProcessExit());
        Assert.False(PythonHost.SkipShutdownAtExit());          // nothing left to remove
    }
}
