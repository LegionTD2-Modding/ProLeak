using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Logging;
using ProLeak.Core.Modes;
using ProLeak.Server;
using Python.Runtime;

namespace ProLeak.Python.Modes;

/// <summary>
/// Runs a plugin's mode on the local server: builds its <see cref="ModeRuntime"/>, runs its setup,
/// subscribes its server handlers, and turns its Python policies and timers into the server's.
/// Server scope is the mode's own code called from here; every server-scope call checks it.
/// </summary>
public sealed class ModeHost
{
    private readonly PythonHost _host;
    private readonly Gate _gate;
    private readonly LogHub _log;
    private readonly Func<string, int> _handlerMs;
    private readonly Func<string, int> _loadMs;
    private readonly Stack<string> _scope = new();
    private ModeRuntime? _running;
    private string? _runningOwner;

    public ModeHost(PythonHost host, Gate gate, LogHub log, Func<string, int> handlerMs, Func<string, int> loadMs)
    {
        _host = host;
        _gate = gate;
        _log = log;
        _handlerMs = handlerMs;
        _loadMs = loadMs;
    }

    public ModeCatalog Catalog { get; } = new();

    /// <summary>The mode the local server plays, or null.</summary>
    public ModeRuntime? Running => _running;

    /// <summary>Refuses unless the code calling is the running mode's own server scope.</summary>
    public void Guard()
    {
        if (_running == null || _running.Fault != null || _scope.Count == 0 || _scope.Peek() != _runningOwner)
        {
            throw new NotAllowedHereException(Capability.ServerModify, _gate.Kind);
        }
    }

    /// <summary>The mode's plugin is going away: its mode stops.</summary>
    public void Released(string owner)
    {
        if (_runningOwner != owner || _running == null) { return; }
        _running.Fail("the mode's plugin was turned off");
        _running = null;
        _runningOwner = null;
    }

    /// <summary>The local server's game ended: no mode plays until the next one is set up.</summary>
    public void Ended()
    {
        _running = null;
        _runningOwner = null;
    }

    /// <summary>Sets up <paramref name="options"/> to play the mode: null, or why it cannot start.</summary>
    public string? Prepare(ModeEntry entry, MatchOptions options)
    {
        var mode = new ModeRuntime(entry.Id, Guard, _gate, _handlerMs(entry.Owner));
        mode.Stopped += reason => _log.Log(entry.Owner, LogLevel.Warning,
            $"the mode {entry.Id} stopped: {reason}" + (mode.FaultDetail is { } detail ? "\n" + detail : ""));
        mode.Overran += (what, ms) => _log.Log(entry.Owner, LogLevel.Warning,
            $"the mode {entry.Id} ran {ms:0} ms in one tick, past its {mode.TickBudgetMs} ms ({what} ran last); it stops after {ModeRuntime.Overruns} within {ModeRuntime.OverrunWindowMs / 1000} s");
        var game = new ServerGame(mode, options);
        var previous = (_running, _runningOwner);
        _running = mode;
        _runningOwner = entry.Owner;
        foreach (var h in Catalog.HandlersOf(entry.Owner))
        {
            mode.Events.Subscribe(h.Event, h.Pre ? Phase.Pre : Phase.Post, new ServerHandler(this, h));
        }
        if (entry.Setup != null)
        {
            try
            {
                using (Py.GIL()) { Call(entry.Owner, _loadMs(entry.Owner), entry.Setup, game).Dispose(); }
            }
            catch (Exception e)
            {
                (_running, _runningOwner) = previous;
                return $"the mode {entry.Id} could not be set up: {e.Message}";
            }
        }
        options.Mode = mode;
        return null;
    }

    /// <summary>Calls mode code as the mode's server scope, under its plugin's budget.</summary>
    internal PyObject Call(string owner, int budgetMs, PyObject fn, params object?[] args)
    {
        using (Py.GIL())
        {
            using var caller = _host.Caller.Enter(owner);
            _scope.Push(owner);
            try
            {
                var all = new List<PyObject> { owner.ToPython(), budgetMs.ToPython(), fn };
                all.AddRange(args.Select(a => a.ToPython()));
                return _host.Runtime.InvokeMethod("call_mode", all.ToArray());
            }
            catch (PythonException e)
            {
                throw new InvalidOperationException(e.Message, e);
            }
            finally { _scope.Pop(); }
        }
    }

    internal int HandlerMs(string owner) => _handlerMs(owner);

    /// <summary>Replaces one policy of the running mode with a Python function (None: the official rule).</summary>
    public void SetPolicy(string name, PyObject? fn)
    {
        Guard();
        var mode = _running!;
        var owner = _runningOwner!;
        var p = mode.Policies;
        var clear = fn == null || fn.IsNone();
        // The result is a Python object: it is read and let go while this thread holds the GIL.
        T? Ask<T>(params object?[] args) where T : struct
        {
            using (Py.GIL())
            {
                using var result = Call(owner, _handlerMs(owner), fn!, args);
                return result.IsNone() ? null : result.As<T>();
            }
        }
        switch (name)
        {
            case "income": p.Income = clear ? null : (slot, d) => Ask<int>(slot, d); break;
            case "bounty": p.Bounty = clear ? null : (unit, killer, d) => Ask<int>(unit, killer, d); break;
            case "mythium_rate": p.MythiumRate = clear ? null : (slot, d) => Ask<float>(slot, d); break;
            case "can_build": p.CanBuild = clear ? null : (slot, type, x, z) => Ask<bool>(slot, type, x, z); break;
            case "cost": p.Cost = clear ? null : (slot, type, d) => Ask<int>(slot, type, d); break;
            case "units": p.WaveUnits = clear ? null : (wave, lane) => Strings(owner, fn!, wave, lane); break;
            case "build_seconds": p.BuildSeconds = clear ? null : (wave, d) => Ask<int>(wave, d); break;
            case "next_wave": p.NextWave = clear ? null : (wave, d) => Ask<int>(wave, d); break;
            case "route": p.Route = clear ? null : unit => Points(owner, fn!, unit); break;
            case "warps": p.Warps = clear ? null : lane => Ask<bool>(lane); break;
            case "damage": p.Damage = clear ? null : (a, t, d) => Ask<float>(a, t, d); break;
            case "target": p.Target = clear ? null : (unit, candidates) => Ask<short>(unit, candidates.Select(c => Convert.ToInt32(c)).ToList()); break;
            case "stock": p.Stock = clear ? null : (slot, type, d) => Ask<int>(slot, type, d); break;
            case "delivery": p.Delivery = clear ? null : (slot, d) => Ask<int>(slot, d); break;
            case "holds": p.GateHolds = clear ? null : unit => Ask<bool>(unit); break;
            case "opens": p.GateOpens = clear ? null : (west, units) => Ask<bool>(west, units.Select(u => Convert.ToInt32(u)).ToList()); break;
            case "offer": p.SpellOffer = clear ? null : (slot, spells) => Strings(owner, fn!, slot, spells.ToList()); break;
            case "cheats_allowed": mode.Commands.Allowed = clear ? null : slot => Ask<bool>(slot); break;
            default: throw new ArgumentException($"there is no policy '{name}'; the policies are {string.Join(", ", ModePolicies.BySystem.SelectMany(kv => kv.Value))}", nameof(name));
        }
    }

    private IReadOnlyList<string>? Strings(string owner, PyObject fn, params object?[] args)
    {
        using (Py.GIL())
        {
            using var result = Call(owner, _handlerMs(owner), fn, args);
            if (result.IsNone()) { return null; }
            var list = new List<string>();
            var n = result.Length();
            for (var i = 0; i < n; i++)
            {
                using var item = result[i];
                list.Add(item.As<string>());
            }
            return list;
        }
    }

    private IReadOnlyList<(float X, float Z)>? Points(string owner, PyObject fn, params object?[] args)
    {
        using (Py.GIL())
        {
            using var result = Call(owner, _handlerMs(owner), fn, args);
            if (result.IsNone()) { return null; }
            var points = new List<(float X, float Z)>();
            var n = result.Length();
            for (var i = 0; i < n; i++)
            {
                using var item = result[i];
                using var x = item[0];
                using var z = item[1];
                points.Add((x.As<float>(), z.As<float>()));
            }
            return points;
        }
    }

    public void SetSystem(string name, bool on)
    {
        Guard();
        _running!.Systems[name] = on;
    }

    public bool System(string name)
    {
        Guard();
        return _running!.Systems[name];
    }

    /// <summary>When the cheats work: <c>off</c>, <c>debug</c> or <c>on</c>.</summary>
    public string CheatRule()
    {
        Guard();
        return _running!.Commands.Rule.ToString().ToLowerInvariant();
    }

    public void SetCheatRule(string rule)
    {
        Guard();
        _running!.Commands.Rule = rule switch
        {
            "off" => ProLeak.Core.Modes.CheatRule.Off,
            "debug" => ProLeak.Core.Modes.CheatRule.Debug,
            "on" => ProLeak.Core.Modes.CheatRule.On,
            _ => throw new ArgumentException($"cheats are 'off', 'debug' or 'on', got '{rule}'", nameof(rule)),
        };
    }

    public bool CommandOn(string name)
    {
        Guard();
        return _running!.Commands.IsOn(name);
    }

    public void SwitchCommand(string name, bool on)
    {
        Guard();
        _running!.Commands.Switch(name, on);
    }

    /// <summary>Client scope: the running mode's own plugin sends its server side a message.</summary>
    public void Tell(string owner, string name, string data)
    {
        if (_running == null || _runningOwner != owner) { throw new ArgumentException("modes.tell: only the running mode's own plugin can tell its server"); }
        _running.Game!.Message(name, data);
    }

    public ServerGame Game()
    {
        Guard();
        return _running!.Game!;
    }

    /// <summary>A timer of the running mode calling a Python function in server scope.</summary>
    public long After(long ms, PyObject fn, bool repeat)
    {
        Guard();
        var owner = _runningOwner!;
        var game = _running!.Game!;
        void Run()
        {
            using (Py.GIL()) { Call(owner, _handlerMs(owner), fn).Dispose(); }
        }
        return repeat ? game.Every(ms, Run) : game.After(ms, Run);
    }

    public void Cancel(long timer)
    {
        Guard();
        _running!.Game!.Cancel(timer);
    }

    // A server event reaches the mode's Python handler, in server scope.
    private sealed class ServerHandler : IHandler
    {
        private readonly ModeHost _modes;
        private readonly ModeHandler _h;

        public ServerHandler(ModeHost modes, ModeHandler h)
        {
            _modes = modes;
            _h = h;
        }

        public string Owner => _h.Owner;
        public int Priority => _h.Priority;

        public void Invoke(EventContext ev)
        {
            if (!_modes.Catalog.HandlersOf(_h.Owner).Contains(_h)) { return; }
            using (Py.GIL())
            {
                using var caller = _modes._host.Caller.Enter(_h.Owner);
                _modes._scope.Push(_h.Owner);
                try
                {
                    _modes._host.Runtime.InvokeMethod("handle_server_event", _h.Owner.ToPython(), _modes._handlerMs(_h.Owner).ToPython(), _h.Fn, ev.ToPython()).Dispose();
                }
                catch (PythonException e)
                {
                    throw new InvalidOperationException(e.Message, e);
                }
                finally { _modes._scope.Pop(); }
            }
        }
    }
}
