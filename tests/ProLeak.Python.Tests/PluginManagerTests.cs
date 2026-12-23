using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Config;
using ProLeak.Core.Events;
using ProLeak.Core.Manifest;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class PluginManagerTests : System.IDisposable
{
    private readonly PythonFixture _f;
    private string Plugins => _f.Runtime.Paths.Plugins;

    public PluginManagerTests(PythonFixture f)
    {
        _f = f;
        _f.Faults.Clear();
        _f.Errors.Clear();
    }

    private PluginInfo Load(string id)
    {
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        return _f.Runtime.Plugins.Find(id)!;
    }

    // Dispatches the way the network tap does: pre, then post unless cancelled.
    private EventContext? Chat(string text) => _f.Main.Run(() =>
    {
        var payload = new DictionaryPayload(new Dictionary<string, object?> { ["text"] = text, ["all_chat"] = false });
        var ctx = _f.Bus.Pre("chat.send", payload, 1);
        if (ctx?.Cancelled != true) { _f.Bus.Post("chat.send", payload, 1); }
        return ctx;
    });

    // Plugins never outlive their test, so later tests see only their own handlers.
    public void Dispose() => _f.Main.Run(() =>
    {
        foreach (var p in _f.Runtime.Plugins.Plugins.Where(p => p.State == PluginState.Loaded))
        {
            _f.Runtime.Plugins.Request(PluginRequestKind.Unload, p.Id);
        }
        _f.Runtime.Tick(_f.Runtime.Frame + 1);
    });

    private void Frame() => _f.Main.Run(() => _f.Runtime.Tick(_f.Runtime.Frame + 1));

    private bool PyModuleLoaded(string prefix) => _f.Main.Run(() => _f.Host.Run(() =>
        PythonEngine.Eval($"any(k.startswith('{prefix}') for k in __import__('sys').modules)").As<bool>()));

    [Fact]
    public void LoadsWithContextAndLogsUnderThePluginId()
    {
        var id = PluginKit.UniqueId("ctx");
        PluginKit.Write(Plugins, id, "def on_load(ctx):\n    ctx.log.info('hello ' + ctx.id + ' ' + str(ctx.settings.n))\n",
            "settings:\n  n: {type: int, default: 3}\n");
        Assert.Equal(PluginState.Loaded, Load(id).State);
        Assert.Contains(_f.Ring.Snapshot(id), r => r.Message == $"hello {id} 3");
    }

    [Fact]
    public void ASettingDeclaredInCodeIsListedSavedAndReloaded()
    {
        var id = PluginKit.UniqueId("decl");
        PluginKit.Write(Plugins, id,
            "from proleak import settings\n" +
            "tint = settings.add('tint', '#33ff33', type='color', label='Tint')\n" +
            "size = settings.add('size', 2, min=1, max=9)\n");
        Load(id);
        var specs = _f.Runtime.Plugins.SettingSpecs(id).Select(s => s.Key).ToList();
        Assert.Equal(new[] { "tint", "size" }, specs);
        Assert.Contains(_f.Runtime.Plugins.PluginList(), p => p["id"] as string == id && (p["settings"] as System.Collections.IList)!.Count == 2);
        _f.Main.Run(() => _f.Runtime.Bridge.SetSettingJson(id, "size", "7"));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.SetSettingJson(id, "size", "12")));
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Reload, id));
        Frame();
        Assert.Equal(7L, _f.Runtime.Plugins.SettingValues(id)["size"]);     // kept across the reload
    }

    [Fact]
    public void MultiSelectAndKeySettingsAreSetFromPython()
    {
        var id = PluginKit.UniqueId("kinds");
        PluginKit.Write(Plugins, id,
            "from proleak import settings\n" +
            "lanes = settings.add('lanes', ['left'], type='multi', choices=['left', 'right'], label='Lanes',\n" +
            "                     subtitle='Where tags show', help='Pick any number of lanes')\n" +
            "key = settings.add('view_key', 'V', type='key', label='View key')\n");
        Load(id);
        var lanes = _f.Runtime.Plugins.SettingSpecs(id).Single(s => s.Key == "lanes");
        Assert.Equal((SettingType.Multi, "Where tags show", "Pick any number of lanes"), (lanes.Type, lanes.Subtitle, lanes.Help));
        _f.Main.Run(() => _f.Runtime.Bridge.SetSettingJson(id, "lanes", "[\"right\", \"left\"]"));
        Assert.Equal(new[] { "left", "right" }, Assert.IsAssignableFrom<IReadOnlyList<string>>(_f.Runtime.Plugins.SettingValues(id)["lanes"]));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.SetSettingJson(id, "lanes", "[\"up\"]")));
        _f.Main.Run(() => _f.Runtime.Bridge.SetSettingJson(id, "view_key", "\"F12\""));
        Assert.Throws<ArgumentException>(() => _f.Main.Run(() => _f.Runtime.Bridge.SetSettingJson(id, "view_key", "\"Page Up\"")));
        Assert.Contains("[\"left\",\"right\"]", _f.Runtime.Bridge.SettingsJson(id).Replace(" ", ""));
    }

    [Fact]
    public void APluginWithoutSettingsListsNone()
    {
        var id = PluginKit.UniqueId("bare");
        PluginKit.Write(Plugins, id, "");
        Load(id);
        Assert.Contains(_f.Runtime.Plugins.PluginList(), p => p["id"] as string == id && (p["settings"] as System.Collections.IList)!.Count == 0);
    }

    [Fact]
    public void InvalidManifestIsRefusedWithFieldAndReason()
    {
        var id = PluginKit.UniqueId("bad");
        PluginKit.Write(Plugins, id, "", version: "one");
        var p = Load(id);
        Assert.Equal(PluginState.Refused, p.State);
        Assert.Contains("version", p.Reason);
    }

    private static ProLeak.Core.Drift.FeatureStates HireChanged() =>
        new(new ProLeak.Core.Drift.DriftReport("26.10a", "26.10b", true, new[]
        {
            new ProLeak.Core.Drift.DriftItem("Assets.Api.HudApi::TryHireUnit", "method", ProLeak.Core.Drift.ItemStatus.Changed, "its code or signature changed",
                new[] { "actions.hire" }),
        }), name => new[] { name });

    [Fact]
    public void APluginImportingWhatChangedWaitsUntilItRunsAnyway()
    {
        var id = PluginKit.UniqueId("whole");
        PluginKit.Write(Plugins, id, "from proleak import actions\n\ndef go():\n    getattr(actions, 'hire')(1, 'kraken_unit_id')\n");
        var states = HireChanged();
        _f.Game.Features = states;
        try
        {
            var p = Load(id);
            Assert.True(p.State == PluginState.Unavailable, p.Reason);
            Assert.Equal("proleak.actions needs actions.hire, which changed in game 26.10b", p.Reason);
            Assert.Null(states.Force("actions.hire"));
            _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Reload, id));
            Frame();
            Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(id)!.State);
        }
        finally { _f.Game.Features = null; }
    }

    [Fact]
    public void APluginImportingOnlyWhatStillWorksLoads()
    {
        var id = PluginKit.UniqueId("precise");
        PluginKit.Write(Plugins, id, "from proleak import actions\n\ndef go():\n    actions.train(1, 'kraken_unit_id')\n");
        _f.Game.Features = HireChanged();
        try { Assert.Equal(PluginState.Loaded, Load(id).State); }
        finally { _f.Game.Features = null; }
    }

    [Fact]
    public void APluginsNeedsAreWorkedOutOnceUntilItsSourceChanges()
    {
        var id = PluginKit.UniqueId("cached");
        PluginKit.Write(Plugins, id, "import proleak\n\ndef go():\n    proleak.chat.say('hi')\n");
        var before = _f.Runtime.Plugins.NeedsAnalysed;
        Assert.Equal(PluginState.Loaded, Load(id).State);
        Assert.Equal(before + 1, _f.Runtime.Plugins.NeedsAnalysed);
        Assert.Contains(id, File.ReadAllText(Path.Combine(_f.Runtime.Paths.Cache, "plugin-needs.json")));
        // While the game differs, every load checks the plugin's needs: unchanged, from the cache.
        _f.Game.Features = HireChanged();
        try
        {
            _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Reload, id));
            Frame();
            Assert.Equal(before + 1, _f.Runtime.Plugins.NeedsAnalysed);
            File.WriteAllText(Path.Combine(Plugins, id, "main.py"), "import proleak\n\ndef go():\n    proleak.actions.hire(1, 'x')\n");
            _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Reload, id));
            Frame();
            Assert.Equal(before + 2, _f.Runtime.Plugins.NeedsAnalysed);
            var p = _f.Runtime.Plugins.Find(id)!;
            Assert.Equal((PluginState.Unavailable, "proleak.actions.hire needs actions.hire, which changed in game 26.10b"), (p.State, p.Reason));
        }
        finally { _f.Game.Features = null; }
    }

    [Fact]
    public void CoreRangeMismatchIsUnavailable()
    {
        var id = PluginKit.UniqueId("old");
        PluginKit.Write(Plugins, id, "", core: ">=9.0");
        var p = Load(id);
        Assert.Equal(PluginState.Unavailable, p.State);
        Assert.Contains("9.0", p.Reason);
    }

    [Fact]
    public void ImportClrFaultsTheLoadAndOrdinaryImportsPass()
    {
        var bad = PluginKit.UniqueId("clr");
        var good = PluginKit.UniqueId("json");
        PluginKit.Write(Plugins, bad, "import clr\n");
        PluginKit.Write(Plugins, good, "import json, collections\n");
        var p = Load(bad);
        Assert.Equal(PluginState.Faulted, p.State);
        Assert.Contains("proleak.advanced", p.Reason);
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(good)!.State);
    }

    [Fact]
    public void AGameExceptionThroughTheBridgeFaultsOnlyThatPlugin()
    {
        // The game's own exception (a static constructor run too early), which Python leaves as it is.
        _f.Game.SoundNamesThrow = new System.TypeInitializationException("Assets.Features.Hud.HudSounds", new System.NullReferenceException());
        try
        {
            var bad = PluginKit.UniqueId("game");
            var good = PluginKit.UniqueId("after");
            PluginKit.Write(Plugins, bad, "from proleak import sfx\nsfx.names()\n");
            PluginKit.Write(Plugins, good, "import json\n");
            var p = Load(bad);
            Assert.Equal(PluginState.Faulted, p.State);
            Assert.Contains("TypeInitializationException", p.Reason);
            Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(good)!.State);
        }
        finally { _f.Game.SoundNamesThrow = null; }
    }

    [Fact]
    public void ExceptionInOnLoadFaultsAndReleasesEverything()
    {
        var id = PluginKit.UniqueId("boom");
        PluginKit.Write(Plugins, id,
            "from proleak import on, timers\n" +
            "@on('chat.send')\ndef h(ev):\n    pass\n" +
            "timers.every(1, lambda: None)\n" +
            "def on_load(ctx):\n    raise RuntimeError('load broke')\n");
        var p = Load(id);
        Assert.Equal(PluginState.Faulted, p.State);
        Assert.Contains("load broke", p.Reason);
        Assert.Equal(0, _f.Owners.Count(id));
        Assert.False(PyModuleLoaded(p.ModuleName));
    }

    [Fact]
    public void SlowOnLoadIsInterruptedAndFaulted()
    {
        var id = PluginKit.UniqueId("slow");
        PluginKit.Write(Plugins, id, "def on_load(ctx):\n    while True:\n        pass\n",
            null);
        _f.Runtime.Config.Disabled.Remove(id);
        var p = Load(id);
        Assert.Equal(PluginState.Faulted, p.State);
        Assert.Contains("budget", p.Reason);
    }

    [Fact]
    public void FiveErrorsInTenSecondsFaultAtTheFrameBoundary()
    {
        var id = PluginKit.UniqueId("err");
        PluginKit.Write(Plugins, id, "from proleak import on\n@on('chat.send')\ndef h(ev):\n    raise ValueError('again')\n");
        Load(id);
        for (var i = 0; i < 5; i++) { Chat("x"); }
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(id)!.State);
        Frame();
        var p = _f.Runtime.Plugins.Find(id)!;
        Assert.Equal(PluginState.Faulted, p.State);
        Assert.Contains("again", p.Reason);
        Assert.Equal(0, _f.Owners.Count(id));
    }

    [Fact]
    public void FourErrorsDoNotFault()
    {
        var id = PluginKit.UniqueId("err4");
        PluginKit.Write(Plugins, id, "from proleak import on\n@on('chat.send')\ndef h(ev):\n    raise ValueError('x')\n");
        Load(id);
        for (var i = 0; i < 4; i++) { Chat("x"); }
        Frame();
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(id)!.State);
    }

    [Fact]
    public void ATimeoutStopsThePluginForTheFrameThenItResumes()
    {
        var id = PluginKit.UniqueId("spin");
        PluginKit.Write(Plugins, id, "from proleak import on\n@on('chat.send', pre=True)\ndef h(ev):\n    while True:\n        pass\n");
        Load(id);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Chat("a");
        Chat("b");   // same frame: the plugin is already inactive, so no second stall
        Assert.InRange(sw.ElapsedMilliseconds, Budget.LeastStopMs - 50, 2 * Budget.LeastStopMs - 100);
        Assert.Single(_f.Faults, x => x.Owner == id);   // the second dispatch skipped the plugin
        Assert.False(_f.Runtime.Plugins.IsRunning(id));
        Frame();
        // One slow call costs that call only.
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(id)!.State);
        Assert.True(_f.Runtime.Plugins.IsRunning(id));
    }

    [Fact]
    public void ATimedOutPluginsOnTimeoutLearnsWhereAsItResumes()
    {
        var id = PluginKit.UniqueId("late");
        PluginKit.Write(Plugins, id, "from proleak import log, on\n@on('chat.send', pre=True)\ndef h(ev):\n    while True:\n        pass\n"
            + "def on_timeout(where):\n    log.info('timed out in ' + where)\n");
        Load(id);
        Chat("a");
        // The plugin stays out for the rest of the frame, its hook with it.
        Assert.DoesNotContain(_f.Ring.Snapshot(id), r => r.Message.StartsWith("timed out", StringComparison.Ordinal));
        Frame();
        Assert.Single(_f.Ring.Snapshot(id), r => r.Message == "timed out in chat.send");
        Assert.True(_f.Runtime.Plugins.IsRunning(id));
    }

    [Fact]
    public void AnOnTimeoutThatRunsPastItsBudgetIsNotCalledForItself()
    {
        var id = PluginKit.UniqueId("later");
        PluginKit.Write(Plugins, id, "from proleak import on\n@on('chat.send', pre=True)\ndef h(ev):\n    while True:\n        pass\n"
            + "def on_timeout(where):\n    while True:\n        pass\n");
        Load(id);
        Chat("a");
        Frame();
        Frame();
        Frame();
        Assert.Single(_f.Faults, x => x.Owner == id && x.Event == "on_timeout");
        Assert.True(_f.Runtime.Plugins.IsRunning(id));
    }

    [Fact]
    public void OnUnloadLearnsADisableAndAReload()
    {
        var id = PluginKit.UniqueId("why");
        PluginKit.Write(Plugins, id, "from proleak import log\ndef on_unload(reason):\n    log.info('unloaded ' + reason)\n");
        Load(id);
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Reload, id));
        Frame();
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Disable, id));
        Frame();
        Assert.Equal(new[] { "unloaded reload", "unloaded disabled" },
            _f.Ring.Snapshot(id).Select(r => r.Message).Where(m => m.StartsWith("unloaded", StringComparison.Ordinal)));
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Enable, id));
        Frame();
    }

    [Fact]
    public void TheThirdTimeoutWithinTenSecondsFaultsThePlugin()
    {
        var id = PluginKit.UniqueId("spin3");
        PluginKit.Write(Plugins, id, "from proleak import on\n@on('chat.send', pre=True)\ndef h(ev):\n    while True:\n        pass\n");
        Load(id);
        for (var i = 0; i < PluginManager.Overruns - 1; i++)
        {
            Chat("x");
            Frame();
            Assert.True(_f.Runtime.Plugins.IsRunning(id));
        }
        Chat("x");
        Frame();
        var p = _f.Runtime.Plugins.Find(id)!;
        Assert.Equal(PluginState.Faulted, p.State);
        Assert.Contains("ran past its time budget 3 times within 10 s", p.Reason);
    }

    // The start of a first game on a slow computer: every handler is past 50 ms, and each finishes.
    [Fact]
    public void SlowHandlersFinishAndThePluginStays()
    {
        var id = PluginKit.UniqueId("slowpc");
        PluginKit.Write(Plugins, id, "import time\nfrom proleak import log, on\n@on('chat.send', pre=True)\ndef started(ev):\n"
            + "    end = time.perf_counter() + 0.15\n    while time.perf_counter() < end:\n        pass\n    log.info('finished')\n");
        Load(id);
        for (var i = 0; i < 2 * PluginManager.Overruns; i++) { Chat("x"); Frame(); }
        Assert.Equal(2 * PluginManager.Overruns, _f.Ring.Snapshot(id).Count(r => r.Message == "finished"));
        Assert.DoesNotContain(_f.Faults, x => x.Owner == id);
        Assert.True(_f.Runtime.Plugins.IsRunning(id));
        var warning = Assert.Single(_f.Ring.Snapshot(id), r => r.Level == ProLeak.Core.Logging.LogLevel.Warning && r.Message.Contains(" took "));
        Assert.StartsWith("main.started took 1", warning.Message);
    }

    [Fact]
    public void APluginWhoseSlowCallsTakeHalfTheTimeFaults()
    {
        var id = PluginKit.UniqueId("hog");
        PluginKit.Write(Plugins, id, "x = 1\n");
        Load(id);
        for (var i = 0; i < 4; i++) { _f.Main.Run(() => _f.Runtime.Plugins.CallTook(id, "main.tick", 1000)); }
        Frame();
        Assert.True(_f.Runtime.Plugins.IsRunning(id));
        _f.Main.Run(() => _f.Runtime.Plugins.CallTook(id, "main.tick", 1000));
        Frame();
        var p = _f.Runtime.Plugins.Find(id)!;
        Assert.Equal(PluginState.Faulted, p.State);
        Assert.Equal("its slow calls took half of the last 10 s; last: main.tick, 1000 ms", p.Reason);
    }

    [Fact]
    public void AHandlerCutShortByItsCallersBudgetIsNeverCounted()
    {
        var id = PluginKit.UniqueId("cut");
        PluginKit.Write(Plugins, id, "from proleak import log\ndef on_timeout(where):\n    log.info('timed out in ' + where)\n");
        Load(id);
        for (var i = 0; i < PluginManager.Overruns; i++)
        {
            _f.Main.Run(() => _f.Runtime.Plugins.OnHandlerException(id, "chat.send", new PluginTimeoutException(id, byCaller: true)));
            Assert.True(_f.Runtime.Plugins.IsRunning(id));
            Frame();
        }
        Assert.Equal(PluginManager.Overruns, _f.Ring.Snapshot(id).Count(r => r.Message == "timed out in chat.send"));
        Assert.DoesNotContain(_f.Ring.Snapshot(id), r => r.Level == ProLeak.Core.Logging.LogLevel.Error);
    }

    [Fact]
    public void BlockingCallInAHandlerIsRefusedAndCounted()
    {
        var id = PluginKit.UniqueId("sleep");
        PluginKit.Write(Plugins, id, "import time\nfrom proleak import on\n@on('chat.send')\ndef h(ev):\n    time.sleep(1)\n");
        Load(id);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Chat("x");
        Assert.True(sw.ElapsedMilliseconds < 300);
        Assert.Contains("BlockingCallOnMainThread", Assert.IsType<PluginErrorException>(_f.Faults.Single(x => x.Owner == id).Error).PythonTraceback);
    }

    [Fact]
    public void ChatCommandEndToEnd()
    {
        var id = PluginKit.UniqueId("cmd");
        PluginKit.Write(Plugins, id, "from proleak import chat\n@chat.command('ping')\ndef ping(cmd):\n    cmd.reply('pong ' + ' '.join(cmd.args))\n");
        Load(id);
        var ctx = Chat("!ping a b")!;
        Assert.True(ctx.Cancelled);
        Assert.Contains("pong a b", _f.Game.Said);
        Assert.False(Chat("gg")?.Cancelled ?? false);
    }

    [Fact]
    public void ReloadRequestedFromOwnHandlerWaitsForTheFrameBoundary()
    {
        var id = PluginKit.UniqueId("rel");
        PluginKit.Write(Plugins, id,
            "from proleak import chat, plugins, log\n" +
            "def on_load(ctx):\n    log.info('loaded')\n" +
            "@chat.command('reloadme')\ndef r(cmd):\n    plugins.reload()\n    log.info('handler finished')\n");
        Load(id);
        Chat("!reloadme");
        var lines = _f.Ring.Snapshot(id).Select(r => r.Message).ToList();
        Assert.Equal(new[] { "loaded", "handler finished" }, lines);
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(id)!.State);
        Frame();
        Assert.Equal(2, _f.Ring.Snapshot(id).Count(r => r.Message == "loaded"));
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(id)!.State);
    }

    [Fact]
    public void ModuleNameCollisionRefusesTheLaterOne()
    {
        var stem = "c" + System.Guid.NewGuid().ToString("N").Substring(0, 6);
        PluginKit.Write(Plugins, $"{stem}.x", "");
        PluginKit.Write(Plugins, $"{stem}-x", "");
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        var first = _f.Runtime.Plugins.Find($"{stem}-x")!;      // '-' sorts before '.'
        var second = _f.Runtime.Plugins.Find($"{stem}.x")!;
        Assert.Equal(PluginState.Loaded, first.State);
        Assert.Equal(PluginState.Refused, second.State);
        Assert.Contains($"{stem}-x", second.Reason);
    }

    [Fact]
    public void DependentsUnloadFirstAndReloadAfter()
    {
        var a = PluginKit.UniqueId("base");
        var b = PluginKit.UniqueId("user");
        PluginKit.Write(Plugins, a, "from proleak import log\ndef on_unload(reason):\n    log.info('unload ' + reason)\ndef on_load(ctx):\n    log.info('load')\n");
        PluginKit.Write(Plugins, b, "from proleak import log\ndef on_unload(reason):\n    log.info('unload ' + reason)\ndef on_load(ctx):\n    log.info('load')\n",
            $"depends:\n  - {a} >=1.0\n");
        Load(b);
        var mark = _f.Ring.Snapshot().Count;
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Reload, a));
        Frame();
        var seq = _f.Ring.Snapshot().Skip(mark).Where(r => r.Source == a || r.Source == b)
            .Select(r => $"{(r.Source == a ? "a" : "b")}:{r.Message}").ToList();
        Assert.Equal(new[] { "b:unload dependency", "a:unload reload", "a:load", "b:load" }, seq);
    }

    // Stages a version beside plugins/ the way the distributor does, then replaces through the manager.
    private string? Replace(string id, string main, string version)
    {
        var folders = new ProLeak.Core.Distribution.PluginFolders(_f.Runtime.Paths.Root);
        var staging = folders.PrepareStaging(id);
        PluginKit.Write(Path.GetDirectoryName(staging)!, id, main, version: version);
        string? result = "not called";
        _f.Main.Run(() => _f.Runtime.Plugins.Replace(id, () => folders.Swap(id), () => folders.Rollback(id), r => result = r));
        Assert.Equal("not called", result);   // applied at the frame boundary
        Frame();
        if (result == null) { folders.Commit(id); }
        return result;
    }

    [Fact]
    public void ReplaceInstallsAndLoadsANewPlugin()
    {
        var id = PluginKit.UniqueId("fresh");
        Assert.Null(Replace(id, "from proleak import log\ndef on_load(ctx):\n    log.info('v2')\n", "2.0.0"));
        var p = _f.Runtime.Plugins.Find(id)!;
        Assert.Equal(PluginState.Loaded, p.State);
        Assert.Equal("2.0.0", p.Manifest!.Version.ToString());
    }

    [Fact]
    public void ReplaceUpdatesALoadedPlugin()
    {
        var id = PluginKit.UniqueId("upd");
        PluginKit.Write(Plugins, id, "");
        Load(id);
        Assert.Null(Replace(id, "", "1.1.0"));
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(id)!.State);
        Assert.Equal("1.1.0", _f.Runtime.Plugins.Find(id)!.Manifest!.Version.ToString());
    }

    [Fact]
    public void AReplacementThatFaultsRollsBackAndTheOldVersionLoadsAgain()
    {
        var id = PluginKit.UniqueId("rb");
        PluginKit.Write(Plugins, id, "from proleak import log\ndef on_load(ctx):\n    log.info('old loaded')\n");
        Load(id);
        var reason = Replace(id, "def on_load(ctx):\n    raise RuntimeError('new broke')\n", "2.0.0");
        Assert.Contains("new broke", reason);
        var p = _f.Runtime.Plugins.Find(id)!;
        Assert.Equal(PluginState.Loaded, p.State);
        Assert.Equal("1.0.0", p.Manifest!.Version.ToString());
        Assert.Contains("old loaded", File.ReadAllText(Path.Combine(Plugins, id, "main.py")));
        Assert.Equal(2, _f.Ring.Snapshot(id).Count(r => r.Message == "old loaded"));
    }

    [Fact]
    public void AFreshInstallThatFaultsLeavesNoPlugin()
    {
        var id = PluginKit.UniqueId("gone");
        Assert.Contains("broke", Replace(id, "raise RuntimeError('broke')\n", "1.0.0"));
        Assert.Null(_f.Runtime.Plugins.Find(id));
        Assert.False(Directory.Exists(Path.Combine(Plugins, id)));
    }

    [Fact]
    public void AFailingDoneCallbackDoesNotStopTheNextReplacement()
    {
        var a = PluginKit.UniqueId("cb1");
        var b = PluginKit.UniqueId("cb2");
        var folders = new ProLeak.Core.Distribution.PluginFolders(_f.Runtime.Paths.Root);
        foreach (var id in new[] { a, b })
        {
            PluginKit.Write(Path.GetDirectoryName(folders.PrepareStaging(id))!, id, "");
        }
        string? second = "not called";
        _f.Main.Run(() =>
        {
            _f.Runtime.Plugins.Replace(a, () => folders.Swap(a), () => folders.Rollback(a), _ => throw new InvalidOperationException("callback broke"));
            _f.Runtime.Plugins.Replace(b, () => folders.Swap(b), () => folders.Rollback(b), r => second = r);
        });
        Frame();
        Assert.Null(second);
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(b)!.State);
    }

    [Fact]
    public void ADependentThatNoLongerLoadsIsReported()
    {
        var a = PluginKit.UniqueId("dep");
        var b = PluginKit.UniqueId("user");
        PluginKit.Write(Plugins, a, "");
        PluginKit.Write(Plugins, b, "", $"depends:\n  - {a} >=1.0\n");
        Load(b);
        Assert.Null(Replace(a, "", "0.5.0"));
        Assert.NotEqual(PluginState.Loaded, _f.Runtime.Plugins.Find(b)!.State);
        Assert.Contains(_f.Ring.Snapshot(ProLeak.Core.Logging.LogHub.CoreSource),
            r => r.Message.Contains(b) && r.Message.Contains($"after {a} was replaced"));
    }

    [Fact]
    public void AReplacementForAnotherCoreVersionRollsBack()
    {
        var id = PluginKit.UniqueId("core");
        PluginKit.Write(Plugins, id, "");
        Load(id);
        var folders = new ProLeak.Core.Distribution.PluginFolders(_f.Runtime.Paths.Root);
        var staging = folders.PrepareStaging(id);
        PluginKit.Write(Path.GetDirectoryName(staging)!, id, "", version: "3.0.0", core: ">=9.0");
        string? result = "not called";
        _f.Main.Run(() => _f.Runtime.Plugins.Replace(id, () => folders.Swap(id), () => folders.Rollback(id), r => result = r));
        Frame();
        Assert.Contains("9.0", result);
        Assert.Equal("1.0.0", _f.Runtime.Plugins.Find(id)!.Manifest!.Version.ToString());
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(id)!.State);
    }

    [Fact]
    public void DisableIsSavedAndEnableLoadsAgain()
    {
        var id = PluginKit.UniqueId("tog");
        PluginKit.Write(Plugins, id, "");
        Load(id);
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Disable, id));
        Frame();
        Assert.Equal(PluginState.Disabled, _f.Runtime.Plugins.Find(id)!.State);
        Assert.Contains(id, File.ReadAllText(_f.Runtime.Paths.CoreConfigPath));
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Enable, id));
        Frame();
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(id)!.State);
        Assert.DoesNotContain(id, File.ReadAllText(_f.Runtime.Paths.CoreConfigPath));
    }

    [Fact]
    public void AStateChangeTellsTheModsMenuOnce()
    {
        var id = PluginKit.UniqueId("seen");
        PluginKit.Write(Plugins, id, "");
        Load(id);
        Frame();                            // the load itself is a change; let it land first
        int Calls() => _f.Main.Run(() => _f.Host.Run(() => PythonEngine.Eval("__import__('sys').modules['proleak._runtime']._mods_calls").As<int>()));
        _f.Main.Run(() => _f.Host.Run(() => PythonEngine.Exec(
            "import proleak._runtime as r\nr._mods_calls = 0\nr._mods_real = r.mods_changed\n" +
            "def _count():\n    r._mods_calls += 1\nr.mods_changed = _count\n")));
        try
        {
            Frame();
            Assert.Equal(0, Calls());
            _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Disable, id));
            Frame();
            Assert.Equal(1, Calls());
            Frame();
            Assert.Equal(1, Calls());
        }
        finally
        {
            _f.Main.Run(() => _f.Host.Run(() => PythonEngine.Exec(
                "import proleak._runtime as r\nr.mods_changed = r._mods_real\n")));
            _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Enable, id));
            Frame();
        }
    }

    // Steam's lobby callbacks come between frames: the next frame rebuilds the Mods menu and resends
    // the mode cards once, a join opens the menu, and the leader's install request asks the player.
    // Each hook runs as the core, which alone reads the lobby.
    [Fact]
    public void AFriendsLobbyChangeTellsTheModsMenuOnceAndAJoinOpensIt()
    {
        string Calls() => _f.Main.Run(() => _f.Host.Run(() => PythonEngine.Eval("','.join(__import__('sys').modules['proleak._runtime']._hook_calls)").ToString() ?? ""));
        const string Hooks = "mods_changed lobby_changed friends_joined install_asked people_changed";
        _f.Main.Run(() => _f.Host.Run(() => PythonEngine.Exec(
            "import proleak._runtime as r\nr._hook_calls = []\nr._hook_real = {}\n" +
            $"for name in '{Hooks}'.split():\n" +
            "    r._hook_real[name] = getattr(r, name)\n" +
            "    def hook(name=name):\n" +
            "        r.bridge().LobbyJson()\n" +
            "        r._hook_calls.append(name)\n" +
            "    setattr(r, name, hook)\n")));
        try
        {
            Frame();
            _f.Runtime.Bridge.FriendsChanged();
            _f.Runtime.Bridge.FriendsChanged();
            Frame();
            Frame();
            Assert.Equal("lobby_changed,mods_changed", Calls());
            _f.Runtime.Bridge.FriendsJoined();
            _f.Runtime.Bridge.InstallAsked();
            Frame();
            Assert.Equal("lobby_changed,mods_changed,install_asked,friends_joined", Calls());
            // A friend's Steam state leaves the cards and the party bar alone.
            _f.Runtime.Bridge.PeopleChanged();
            _f.Runtime.Bridge.PeopleChanged();
            Frame();
            Frame();
            Assert.Equal("lobby_changed,mods_changed,install_asked,friends_joined,people_changed", Calls());
        }
        finally
        {
            _f.Main.Run(() => _f.Host.Run(() => PythonEngine.Exec(
                "import proleak._runtime as r\nfor name, fn in r._hook_real.items():\n    setattr(r, name, fn)\n")));
        }
    }

    [Fact]
    public void TheModsMenuRebuildsAsTheModsMenuAfterAStateChange()
    {
        // The rebuild calls Mods-menu-only bridge methods: refused, a plugin stayed "Disabling..." until the page reopened.
        var id = PluginKit.UniqueId("rebuild");
        PluginKit.Write(Plugins, id, "");
        Load(id);
        Frame();
        string Outcome() => _f.Main.Run(() => _f.Host.Run(() => PythonEngine.Eval("__import__('sys').modules['proleak._runtime']._mods_outcome").As<string>()));
        _f.Main.Run(() => _f.Host.Run(() => PythonEngine.Exec(
            "import proleak._runtime as r\nr._mods_outcome = 'none'\nr._mods_real = r.mods_changed\n" +
            "def _rebuild():\n    try:\n        r.bridge().RecordingsJson(20)\n        r._mods_outcome = 'ok'\n" +
            "    except Exception as e:\n        r._mods_outcome = str(e)\nr.mods_changed = _rebuild\n")));
        try
        {
            _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Disable, id));
            Frame();
            Assert.Equal("ok", Outcome());
        }
        finally
        {
            _f.Main.Run(() => _f.Host.Run(() => PythonEngine.Exec(
                "import proleak._runtime as r\nr.mods_changed = r._mods_real\n")));
            _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Enable, id));
            Frame();
        }
    }

    [Fact]
    public void UnloadReleasesEveryRegistrationKind()
    {
        var id = PluginKit.UniqueId("own");
        PluginKit.Write(Plugins, id,
            "import asyncio\n" +
            "from proleak import on, chat, timers, tasks\n" +
            "@on('chat.send')\ndef h(ev):\n    pass\n" +
            "@chat.command('ownme')\ndef c(cmd):\n    pass\n" +
            "timers.every(5, lambda: None)\n" +
            "timers.on_frame(lambda: None)\n" +
            "tasks.run_in_thread(lambda: None)\n" +
            "async def forever():\n    await asyncio.sleep(3600)\n" +
            "tasks.spawn(forever())\n");
        Load(id);
        var kinds = _f.Owners.CountByKind(id);
        foreach (var k in new[] { "handler", "chat_command", "timer", "thread_pool", "async_task" })
        {
            Assert.True(kinds.ContainsKey(k), $"no {k} registered");
        }
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Unload, id));
        Frame();
        Assert.Equal(0, _f.Owners.Count(id));
        Assert.False(Chat("!ownme")?.Cancelled ?? false);
        Frame();
        Assert.False(_f.Runtime.Bridge.NeedsTick);
    }

    [Fact]
    public void DevWatcherReloadsAfterQuietPeriod()
    {
        var id = PluginKit.UniqueId("dev");
        var dir = PluginKit.Write(Plugins, id, "from proleak import log\ndef on_load(ctx):\n    log.info('v1')\n");
        Load(id);
        var clock = new ProLeak.Core.Runtime.SystemClock();
        var deb = new ProLeak.Core.Runtime.Debouncer(clock, System.TimeSpan.FromMilliseconds(300));
        using var w = new DevWatcher(Plugins, deb);
        w.Start();
        File.WriteAllText(Path.Combine(dir, "main.py"), "from proleak import log\ndef on_load(ctx):\n    log.info('v2')\n");
        var deadline = System.DateTime.UtcNow.AddSeconds(5);
        while (System.DateTime.UtcNow < deadline && !_f.Ring.Snapshot(id).Any(r => r.Message == "v2"))
        {
            foreach (var due in deb.Due()) { _f.Runtime.Plugins.Request(PluginRequestKind.Reload, due); }
            Frame();
            System.Threading.Thread.Sleep(50);
        }
        Assert.Contains(_f.Ring.Snapshot(id), r => r.Message == "v2");
    }

    [Fact]
    public void ChangedFilesReloadAFaultedPluginOnceFixed()
    {
        var id = PluginKit.UniqueId("fix");
        var dir = PluginKit.Write(Plugins, id, "this is not python\n");
        Assert.Equal(PluginState.Faulted, Load(id).State);
        File.WriteAllText(Path.Combine(dir, "main.py"), "from proleak import log\ndef on_load(ctx):\n    log.info('fixed')\n");
        _f.Main.Run(() => _f.Runtime.Plugins.ReloadChanged(new[] { id }));
        Frame();
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(id)!.State);
        Assert.Contains(_f.Ring.Snapshot(id), r => r.Message == "fixed");
    }

    [Fact]
    public void ChangedFilesLeaveADisabledPluginAlone()
    {
        var id = PluginKit.UniqueId("off");
        PluginKit.Write(Plugins, id, "");
        Load(id);
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Disable, id));
        Frame();
        _f.Main.Run(() => _f.Runtime.Plugins.ReloadChanged(new[] { id }));
        Frame();
        Assert.Equal(PluginState.Disabled, _f.Runtime.Plugins.Find(id)!.State);
        _f.Main.Run(() => _f.Runtime.Plugins.Request(PluginRequestKind.Enable, id));
        Frame();
    }

    [Fact]
    [System.Runtime.Versioning.SupportedOSPlatform("linux")]   // integration tests run on Linux only
    public void UnreadableManifestRefusesOnlyThatPlugin()
    {
        var bad = PluginKit.UniqueId("unread");
        var good = PluginKit.UniqueId("fine");
        var dir = PluginKit.Write(Plugins, bad, "");
        File.SetUnixFileMode(Path.Combine(dir, "plugin.yml"), UnixFileMode.None);   // present but unreadable
        PluginKit.Write(Plugins, good, "");
        var p = Load(bad);
        Assert.Equal(PluginState.Refused, p.State);
        Assert.Contains("plugin.yml", p.Reason);
        Assert.Equal(PluginState.Loaded, _f.Runtime.Plugins.Find(good)!.State);
        File.SetUnixFileMode(Path.Combine(dir, "plugin.yml"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
}
