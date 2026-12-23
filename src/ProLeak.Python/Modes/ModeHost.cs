using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Lobby;
using ProLeak.Core.Logging;
using ProLeak.Core.Modes;
using ProLeak.Core.Text;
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
    private readonly Dictionary<ModeEntry, (ModeSeats? Seats, string? Problem)> _seats = new();

    public ModeHost(PythonHost host, Gate gate, LogHub log, Func<string, int> handlerMs, Func<string, int> loadMs)
    {
        _host = host;
        _gate = gate;
        _log = log;
        _handlerMs = handlerMs;
        _loadMs = loadMs;
    }

    public ModeCatalog Catalog { get; } = new();

    /// <summary>The lobby the mode cards are decided for.</summary>
    public Func<LobbyView> LobbyView { get; set; } = () => ProLeak.Core.Lobby.LobbyView.None;

    /// <summary>The plugin a mode belongs to as this player holds it, by plugin id; null when the registry has no word on it.</summary>
    public Func<string, ModePlugin?> PluginOf { get; set; } = _ => null;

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
        foreach (var gone in _seats.Keys.Where(e => e.Owner == owner).ToList()) { _seats.Remove(gone); }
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

    /// <summary>The values of the running mode's options (none before a mode is set up).</summary>
    public IReadOnlyDictionary<string, object?> RunningOptions { get; private set; } = NoOptions;

    private static readonly IReadOnlyDictionary<string, object?> NoOptions = new Dictionary<string, object?>();

    /// <summary>A mode's options' values as saved for its next game.</summary>
    public Func<ModeEntry, IReadOnlyDictionary<string, object?>> SavedOptions { get; set; } = _ => NoOptions;

    /// <summary>The name of the player at this computer, for a seat function's player alone.</summary>
    public Func<string> MyName { get; set; } = () => "Player";

    /// <summary>
    /// Sets up <paramref name="options"/> to play the mode: the lanes a seat function placed
    /// (<paramref name="seated"/>) first, then the setup. Null, or why it cannot start.
    /// </summary>
    public string? Prepare(ModeEntry entry, MatchOptions options, SeatPlan? seated = null, IReadOnlyDictionary<string, object?>? values = null)
    {
        if (seated?.Lanes != null && options.Place(seated.Lanes, seated.Host) is { } unplaced)
        {
            return $"the mode {entry.Id} could not seat the lobby: {unplaced}";
        }
        var mode = new ModeRuntime(entry.Id, Guard, _gate, _handlerMs(entry.Owner));
        mode.Stopped += reason => _log.Log(entry.Owner, LogLevel.Warning,
            $"the mode {entry.Id} stopped: {reason}" + (mode.FaultDetail is { } detail ? "\n" + detail : ""));
        mode.Overran += (what, ms) => _log.Log(entry.Owner, LogLevel.Warning,
            $"the mode {entry.Id} ran {ms:0} ms in one tick, past its {mode.TickBudgetMs} ms ({what} ran last); it stops after {ModeRuntime.Overruns} within {ModeRuntime.OverrunWindowMs / 1000} s");
        var game = new ServerGame(mode, options);
        var previous = (_running, _runningOwner, RunningOptions);
        _running = mode;
        _runningOwner = entry.Owner;
        RunningOptions = values ?? SavedOptions(entry);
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
                (_running, _runningOwner, RunningOptions) = previous;
                return $"the mode {entry.Id} could not be set up: {e.Message}";
            }
        }
        options.Mode = mode;
        return null;
    }

    /// <summary>
    /// The seats the mode gives players: its setup runs once on a game that never starts, and its
    /// lanes are read. Null when the setup fails. Setups return the same lanes every run, so the
    /// result is kept until the plugin goes away.
    /// </summary>
    public ModeSeats? Seats(ModeEntry entry) => Seated(entry).Seats;

    /// <summary>Why the mode's setup gives no seats; null when it does.</summary>
    public string? SeatsProblem(ModeEntry entry) => Seated(entry).Problem;

    private (ModeSeats? Seats, string? Problem) Seated(ModeEntry entry)
    {
        if (_seats.TryGetValue(entry, out var known)) { return known; }
        var o = new MatchOptions();
        var running = (_running, _runningOwner, RunningOptions);
        (ModeSeats?, string?) seated;
        try
        {
            var problem = Prepare(entry, o);
            if (problem != null) { _log.Log(entry.Owner, LogLevel.Warning, $"the mode {entry.Id} has no seats: {problem}"); }
            seated = problem == null ? (SeatsOf(o.Slots), null) : (null, problem);
        }
        finally { (_running, _runningOwner, RunningOptions) = running; }
        _seats[entry] = seated;
        return seated;
    }

    /// <summary>The seats of a table of lanes: human and open lanes on each side (no lanes: the player alone in slot 1).</summary>
    public static ModeSeats SeatsOf(IReadOnlyList<SlotOption> slots)
    {
        var raw = slots.Count == 0 ? new[] { new SlotOption(SlotOption.FirstSlot, SlotKind.Human) } : slots;
        int Count(SlotKind kind, bool west) => raw.Count(s => s.Kind == kind && s.West == west);
        return new ModeSeats(Count(SlotKind.Human, true), Count(SlotKind.Open, true), Count(SlotKind.Human, false), Count(SlotKind.Open, false));
    }

    /// <summary>The card of a mode for the lobby, or the reason its setup gives no seats.</summary>
    public CardState Card(ModeEntry entry)
    {
        if (entry.Seat != null) { return SeatCard(entry); }
        if (Seats(entry) is not { } seats) { return new CardState(false, "This mode could not be prepared.", Array.Empty<ulong>(), false); }
        return CardStates.For(LobbyView(), entry.Title, seats, PluginOf(entry.Owner));
    }

    /// <summary>What a mode's seat function made of the lobby: the lanes and the host's account, or why not.</summary>
    public sealed class SeatPlan
    {
        public SeatPlan(IReadOnlyDictionary<int, Placed>? lanes, string host, string? refusal)
        {
            Lanes = lanes;
            Host = host;
            Refusal = refusal;
        }

        /// <summary>Each lane's player or bot; null when the mode refused or its function failed.</summary>
        public IReadOnlyDictionary<int, Placed>? Lanes { get; }

        /// <summary>The account of the player at this computer; empty when they play alone.</summary>
        public string Host { get; }

        /// <summary>The mode's own refusal; null when it placed the lobby or its function failed.</summary>
        public string? Refusal { get; }
    }

    /// <summary>The card's reason when a seat function fails or returns what cannot be played.</summary>
    public const string SeatBroken = "This mode could not seat the lobby.";

    // A seat mode's card: everyone signed in, the mode's own verdict on the lobby (drawn with a
    // fixed seed, as a refusal does not depend on the draw), then the members' checks.
    private CardState SeatCard(ModeEntry entry)
    {
        var view = LobbyView();
        // This player's own account is the one signed in here, written down a moment later.
        if (view.Members.FirstOrDefault(m => m.Steam != view.Me && m.PlayFabId.Length != AccountLength) is { } unsigned)
        {
            return new CardState(false, $"{unsigned.Name} is not signed in to Legion TD 2 yet.", Array.Empty<ulong>(), false);
        }
        var seated = Seating(entry, view, 0);
        if (seated.Lanes == null) { return new CardState(false, seated.Refusal ?? SeatBroken, Array.Empty<ulong>(), false); }
        return CardStates.Members(view, PluginOf(entry.Owner)) ?? CardState.Playable;
    }

    private const int AccountLength = 16;

    /// <summary>
    /// Runs the mode's seat function on <paramref name="view"/> (the player alone without a lobby),
    /// drawing from <paramref name="seed"/>, and checks what it returns: lanes 1 to 8, each player
    /// on exactly one. A failure is logged and gives neither lanes nor a refusal.
    /// </summary>
    public SeatPlan Seating(ModeEntry entry, LobbyView view, int seed, IReadOnlyDictionary<string, object?>? values = null)
    {
        if (entry.Seat == null) { throw new ArgumentException($"the mode {entry.Id} has no seat function"); }
        var alone = view.Role == LobbyRole.None || view.Members.Count == 0;
        // Each player by a key the function hands back: their Steam id, or "me" alone.
        var players = alone
            ? new Dictionary<string, (string Account, string Name, bool Leader, bool Me)> { ["me"] = ("", MyName(), true, true) }
            : view.Members.ToDictionary(m => m.Steam.ToString(CultureInfo.InvariantCulture),
                m => (Account: m.PlayFabId, m.Name, m.Leader, Me: m.Steam == view.Me));
        object? Place(int slot)
        {
            if (view.Bots.Contains(slot)) { return new Dictionary<string, object?> { ["bot"] = true }; }
            return view.Members.FirstOrDefault(m => m.Slot == slot) is { } m ? Player(m.Steam.ToString(CultureInfo.InvariantCulture)) : null;
        }
        Dictionary<string, object?> Player(string key) => new()
        {
            ["key"] = key, ["name"] = players[key].Name, ["leader"] = players[key].Leader, ["me"] = players[key].Me,
        };
        var lobby = new Dictionary<string, object?>
        {
            ["west"] = Enumerable.Range(MemberData.FirstSlot, MemberData.LastWestSlot).Select(Place).ToList(),
            ["east"] = Enumerable.Range(MemberData.LastWestSlot + 1, MemberData.LastSlot - MemberData.LastWestSlot).Select(Place).ToList(),
            ["others"] = alone ? new List<object?> { Player("me") }
                : view.Members.Where(m => m.Slot == 0).Select<LobbyMember, object?>(m => Player(m.Steam.ToString(CultureInfo.InvariantCulture))).ToList(),
            ["solo"] = alone,
            ["seed"] = seed,
            ["options"] = values ?? SavedOptions(entry),
        };
        var host = players.Values.First(p => p.Me).Account;
        string answer;
        try
        {
            using (Py.GIL())
            {
                using var result = Call(entry.Owner, _handlerMs(entry.Owner), entry.Seat, Json.Write(lobby));
                answer = result.ToString() ?? "";
            }
        }
        catch (Exception e) { return Broken(entry, e.Message); }
        if (JsonTree.Parse(answer) is not IReadOnlyDictionary<string, object?> reply) { return Broken(entry, "the answer is not a table"); }
        if (JsonTree.Str(reply, "refuse") is { } refusal) { return new SeatPlan(null, host, refusal); }
        if (!reply.TryGetValue("lanes", out var raw) || raw is not IReadOnlyDictionary<string, object?> table) { return Broken(entry, "the answer has no lanes"); }
        var lanes = new Dictionary<int, Placed>();
        var seen = new HashSet<string>();
        foreach (var pair in table)
        {
            var (laneText, who) = (pair.Key, pair.Value);
            if (!int.TryParse(laneText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var lane) || lane < SlotOption.FirstSlot || lane > SlotOption.LastSlot)
            {
                return Broken(entry, $"lane {laneText} is no lane (lanes are 1 to 8)");
            }
            if (who is not IReadOnlyDictionary<string, object?> spec) { return Broken(entry, $"lane {lane} holds nothing"); }
            if (JsonTree.Str(spec, "key") is { } key)
            {
                if (!players.TryGetValue(key, out var p)) { return Broken(entry, $"lane {lane} holds a player who is not in the lobby"); }
                if (!seen.Add(key)) { return Broken(entry, $"{p.Name} has two lanes"); }
                lanes[lane] = Placed.Player(p.Account, p.Name);
            }
            else if (JsonTree.Str(spec, "bot") is { } heal && float.TryParse(heal, NumberStyles.Float, CultureInfo.InvariantCulture, out var kingHeal))
            {
                var flexible = JsonTree.Str(spec, "flexible") == "true";
                lanes[lane] = Placed.Bot(flexible ? BotSpec.Flexible(kingHeal) : BotSpec.Basic(kingHeal));
            }
            else { return Broken(entry, $"lane {lane} holds neither a player nor a bot"); }
        }
        if (players.FirstOrDefault(p => !seen.Contains(p.Key)) is { Key: not null } left) { return Broken(entry, $"{left.Value.Name} has no lane"); }
        return new SeatPlan(lanes, host, null);
    }

    private SeatPlan Broken(ModeEntry entry, string why)
    {
        _log.Log(entry.Owner, LogLevel.Warning, $"the mode {entry.Id} could not seat the lobby: {why}");
        return new SeatPlan(null, "", null);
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
                throw Failed(owner, e);
            }
            finally { _scope.Pop(); }
        }
    }

    internal int HandlerMs(string owner) => _handlerMs(owner);

    // A failed mode call, its Python traceback kept within: a call cut for time says so.
    private static InvalidOperationException Failed(string owner, PythonException e) =>
        new(PythonHandler.Translate(owner, e) is PluginTimeoutException t ? t.Message : e.Message, e);

    // The longest one call of a running mode may take before it is cut. The plugin's handler budget
    // is the mode's budget for a whole tick, which ModeRuntime counts: a slow tick only warns.
    private const int InGameMs = ModeRuntime.StopAtOnceMs;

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
                using var result = Call(owner, InGameMs, fn!, args);
                return result.IsNone() ? null : result.As<T>();
            }
        }
        switch (name)
        {
            case "income": p.Income = clear ? null : (slot, d) => Ask<int>(slot, d); break;
            case "bounty": p.Bounty = clear ? null : (unit, killer, d) => Ask<int>(unit, killer, d); break;
            case "workers": p.Workers = clear ? null : (slot, d) => Ask<float>(slot, d); break;
            case "mythium_rate": p.MythiumRate = clear ? null : (slot, d) => Ask<float>(slot, d); break;
            case "can_build": p.CanBuild = clear ? null : (slot, type, x, z) => Ask<bool>(slot, type, x, z); break;
            case "cost": p.Cost = clear ? null : (slot, type, d) => Ask<int>(slot, type, d); break;
            case "sell_value": p.SellValue = clear ? null : (slot, unit, d) => Ask<int>(slot, unit, d); break;
            case "units": p.WaveUnits = clear ? null : (wave, lane) => Strings(owner, fn!, wave, lane); break;
            case "build_seconds": p.BuildSeconds = clear ? null : (wave, d) => Ask<int>(wave, d); break;
            case "next_wave": p.NextWave = clear ? null : (wave, d) => Ask<int>(wave, d); break;
            case "route": p.Route = clear ? null : unit => Points(owner, fn!, unit); break;
            case "warps": p.Warps = clear ? null : lane => Ask<bool>(lane); break;
            case "leaks": p.LeakNotice = clear ? null : lane => Ask<bool>(lane); break;
            case "clears": p.ClearNotice = clear ? null : lane => Ask<bool>(lane); break;
            case "versus": p.VersusScreen = clear ? null : () => Ask<bool>(); break;
            case "damage": p.Damage = clear ? null : (a, t, d) => Ask<float>(a, t, d); break;
            case "target": p.Target = clear ? null : (unit, candidates) => Ask<short>(unit, candidates.Select(c => Convert.ToInt32(c)).ToList()); break;
            case "stock": p.Stock = clear ? null : (slot, type, d) => Ask<int>(slot, type, d); break;
            case "delivery": p.Delivery = clear ? null : (slot, d) => Ask<int>(slot, d); break;
            case "holds": p.GateHolds = clear ? null : unit => Ask<bool>(unit); break;
            case "opens": p.GateOpens = clear ? null : (west, units) => Ask<bool>(west, units.Select(u => Convert.ToInt32(u)).ToList()); break;
            case "damage_share": p.GateDamageShare = clear ? null : wave => Ask<float>(wave); break;
            case "target_value": p.BotTargetValue = clear ? null : (slot, wave, d) => Ask<int>(slot, wave, d); break;
            case "king_upgrade": p.BotKingUpgrade = clear ? null : (slot, offers) => Text(owner, fn!, slot, offers.ToList()); break;
            case "sends": p.BotSends = clear ? null : (slot, offers) => Strings(owner, fn!, slot, offers.ToList()); break;
            case "plan": p.BotPlan = clear ? null : (slot, plan) => Text(owner, fn!, slot, plan); break;
            case "offer": p.SpellOffer = clear ? null : (slot, spells) => Strings(owner, fn!, slot, spells.ToList()); break;
            case "cheats_allowed": mode.Commands.Allowed = clear ? null : slot => Ask<bool>(slot); break;
            default: throw new ArgumentException($"there is no policy '{name}'; the policies are {string.Join(", ", ModePolicies.BySystem.SelectMany(kv => kv.Value))}", nameof(name));
        }
    }

    private string? Text(string owner, PyObject fn, params object?[] args)
    {
        using (Py.GIL())
        {
            using var result = Call(owner, InGameMs, fn, args);
            return result.IsNone() ? null : result.As<string>();
        }
    }

    private IReadOnlyList<string>? Strings(string owner, PyObject fn, params object?[] args)
    {
        using (Py.GIL())
        {
            using var result = Call(owner, InGameMs, fn, args);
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
            using var result = Call(owner, InGameMs, fn, args);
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
            using (Py.GIL()) { Call(owner, InGameMs, fn).Dispose(); }
        }
        return repeat ? game.Every(ms, Run) : game.After(ms, Run);
    }

    /// <summary>
    /// The running mode sells a spell on the units of a player's side. <paramref name="cast"/> and
    /// <paramref name="ready"/> (or None) are asked with the player's slot and the unit's id.
    /// </summary>
    public void AddUnitSpell(string key, string title, string text, string image, int gold, PyObject cast, PyObject? ready)
    {
        Guard();
        var owner = _runningOwner!;
        Func<int, short, bool?> Asked(PyObject fn) => (slot, unit) =>
        {
            using (Py.GIL())
            {
                using var result = Call(owner, InGameMs, fn, slot, unit);
                return result.IsTrue();
            }
        };
        _running!.Game!.AddUnitSpell(new UnitSpell
        {
            Key = key, Title = title, Text = text, Image = image, Gold = gold, Cast = Asked(cast),
            Ready = ready == null || ready.IsNone() ? null : Asked(ready),
        });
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
                    _modes._host.Runtime.InvokeMethod("handle_server_event", _h.Owner.ToPython(), InGameMs.ToPython(), _h.Fn, ev.ToPython()).Dispose();
                }
                catch (PythonException e)
                {
                    throw Failed(_h.Owner, e);
                }
                finally { _modes._scope.Pop(); }
            }
        }
    }
}
