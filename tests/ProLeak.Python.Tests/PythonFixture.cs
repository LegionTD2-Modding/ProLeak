using System;
using System.Collections.Generic;
using System.IO;
using ProLeak.Core.Config;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Logging;
using ProLeak.Core.Manifest;
using ProLeak.Core.Ownership;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

public sealed class Conn : IConnectionSource
{
    public ConnectionSnapshot Current { get; set; } = ConnectionSnapshot.Menu;
}

public sealed class FakeGame : IGameServices
{
    public readonly List<string> Said = new();
    public readonly List<string> Sent = new();
    public long Frame { get; set; } = 1;
    public void ChatSay(string text) => Said.Add(text);
    public void ChatSend(string text) => Sent.Add(text);
    public string AdvancedType(string owner, string name) => "System.Text.StringBuilder";
    public long AdvancedPatch(string owner, string target, PyObject? pre, PyObject? post) => 1;
}

/// <summary>The game's single main thread, as a test double: one thread, run-and-wait.</summary>
public sealed class MainThreadRunner
{
    private readonly System.Collections.Concurrent.BlockingCollection<Action> _work = new();

    public MainThreadRunner()
    {
        var t = new System.Threading.Thread(() => { foreach (var a in _work.GetConsumingEnumerable()) { a(); } })
        {
            IsBackground = true,
            Name = "fake-unity-main",
        };
        t.Start();
    }

    public T Run<T>(Func<T> f)
    {
        T result = default!;
        Exception? error = null;
        using var done = new System.Threading.ManualResetEventSlim();
        _work.Add(() =>
        {
            try { result = f(); }
            catch (Exception e) { error = e; }
            finally { done.Set(); }
        });
        done.Wait();
        if (error != null) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw(); }
        return result;
    }

    public void Run(Action a) => Run(() => { a(); return true; });
}

/// <summary>
/// Starts ProLeak once, the way the game does: on the main thread, Python first, then the
/// bridge; plugins are discovered and loaded by each test after it writes their folders.
/// </summary>
public sealed class PythonFixture : IDisposable
{
    public PythonFixture()
    {
        var dll = Environment.GetEnvironmentVariable("PROLEAK_TEST_PYDLL")
            ?? throw new InvalidOperationException("run tools/py-env.sh and export PROLEAK_TEST_PYDLL");
        Main = new MainThreadRunner();
        Conn = new Conn();
        Game = new FakeGame();
        Ring = new MemoryRingSink(10000);
        Log = new LogHub();
        Log.AddSink(Ring);
        Registry = new EventRegistry();
        Registry.Register(new EventSpec("chat.send", EventOrigin.Curated, new[]
        {
            new FieldSpec("text", FieldType.String, typeof(string), editable: true),
            new FieldSpec("all_chat", FieldType.Bool, typeof(bool), editable: true),
        }, cancellable: true));
        Registry.Register(new EventSpec("test.tick", EventOrigin.Curated,
            new[] { new FieldSpec("n", FieldType.Integer, typeof(int), editable: true) }, cancellable: true));
        Faults = new List<(string, string, Exception)>();
        Gate = Gate.From(Conn);
        Bus = new EventBus(Registry, Gate, new FaultSink(this), _ => 0);
        Owners = new OwnershipRegistry();
        Config = new CoreConfig();
        DataRoot = Path.Combine(Path.GetTempPath(), "proleak-data-" + Guid.NewGuid().ToString("N"));
        Host = Main.Run(() => PythonHost.Start(new PythonOptions
        {
            PythonDll = dll,
            PythonHome = Environment.GetEnvironmentVariable("PROLEAK_TEST_PYHOME"),
            ExtraPaths = new[] { Path.Combine(AppContext.BaseDirectory, "python") },
            RouteStdio = true,
        }));
        Services = new CoreServices(Registry, Bus, Gate, Owners, Log, Config, DataRoot, Game,
            _ => Array.Empty<SettingSpec>(), _ => new Dictionary<string, object?>(), _ => { },
            (_, _) => { }, (owner, where, tb, timeout) => Errors.Add((owner, where, tb, timeout)), _ => true, "0.1.0");
        Bridge = new Bridge(Services, Host);
        Main.Run(() => Host.Install(Bridge));
    }

    public MainThreadRunner Main { get; }
    public PythonHost Host { get; }
    public Conn Conn { get; }
    public FakeGame Game { get; }
    public MemoryRingSink Ring { get; }
    public LogHub Log { get; }
    public EventRegistry Registry { get; }
    public EventBus Bus { get; }
    public Gate Gate { get; }
    public OwnershipRegistry Owners { get; }
    public CoreConfig Config { get; }
    public string DataRoot { get; }
    public CoreServices Services { get; }
    public Bridge Bridge { get; }
    public List<(string Owner, string Event, Exception Error)> Faults { get; }
    public List<(string Owner, string Where, string Tb, bool Timeout)> Errors { get; } = new();

    public void Dispose() { }   // CPython cannot be restarted in-process; the test host exits instead

    private sealed class FaultSink : IHandlerFaults
    {
        private readonly PythonFixture _f;
        public FaultSink(PythonFixture f) => _f = f;
        public void OnHandlerException(string owner, string eventName, Exception error) => _f.Faults.Add((owner, eventName, error));
    }
}

[CollectionDefinition("python")]
public sealed class PythonCollection : ICollectionFixture<PythonFixture> { }
