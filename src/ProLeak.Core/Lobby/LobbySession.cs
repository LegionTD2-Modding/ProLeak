using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Net;

namespace ProLeak.Core.Lobby;

/// <summary>
/// This player's ProLeak lobby: a Steam lobby whose data holds every rule. The leader (the lobby's
/// owner) writes who may invite, who was invited or removed, and the game start. Each member
/// writes their own version, account, team, plugins and state. A member counts (is shown and can
/// be seated) only with the lobby format, invited, not removed, and among the first
/// <see cref="LobbyKeys.MostPlayers"/>. The leader's ProLeak sends the others away. Main thread:
/// Steam's callbacks mark the lobby changed, and <see cref="Tick"/> (each frame) writes this
/// player's data, enforces the rules and raises <see cref="Changed"/> once per new view.
/// </summary>
public sealed class LobbySession : IDisposable
{
    private const string Yes = "1";
    private const string Leader = "leader";
    private const string All = "all";

    private readonly ILobbyTransport _steam;
    private readonly string _version;
    private readonly Func<string> _account;
    private readonly Func<IReadOnlyList<PluginHeld>> _plugins;
    private readonly Func<MemberState> _state;
    private readonly SavedLobby? _saved;
    private readonly Func<long> _clock;
    private readonly Dictionary<string, string> _written = new();
    private readonly Dictionary<ulong, long> _seen = new();
    private readonly HashSet<string> _sent = new();
    // The members counted in the last view: a new owner is followed only from among them.
    private readonly HashSet<ulong> _trusted = new();
    private ulong _lobby;
    private ulong _pending;
    private bool _creating;
    private bool _dirty = true;
    private bool _owning;
    private ulong _knownOwner;
    private bool _knownRunning;
    private Team _team;
    private InstallRequest? _installing;
    private LobbyView _view = LobbyView.None;
    private string _viewKey = LobbyView.None.Key();
    private bool _disposed;

    /// <param name="account">The player's PlayFab id, once the game has signed in.</param>
    /// <param name="plugins">The plugins the player holds, installed and enabled.</param>
    /// <param name="state">What the player is doing outside the lobby.</param>
    /// <param name="saved">The lobby kept across starts: joined again at start.</param>
    /// <param name="clockMs">Milliseconds, for the grace given to a joiner.</param>
    /// <param name="args">The game's command line: an invite accepted while it was closed joins its lobby.</param>
    public LobbySession(ILobbyTransport steam, string version, Func<string> account, Func<IReadOnlyList<PluginHeld>> plugins, Func<MemberState> state,
        SavedLobby? saved, Func<long> clockMs, IReadOnlyList<string> args)
    {
        _steam = steam;
        _version = version;
        _account = account;
        _plugins = plugins;
        _state = state;
        _saved = saved;
        _clock = clockMs;
        _steam.Created += OnCreated;
        _steam.Entered += OnEntered;
        _steam.Updated += OnUpdated;
        _steam.Line += OnLine;
        _steam.JoinRequested += JoinLobby;
        if ((LobbyLaunch.InvitedLobby(args) ?? _saved?.Read()) is { } kept) { JoinLobby(kept); }
    }

    public LobbyView View => _view;

    /// <summary>The lobby looks different: raised from <see cref="Tick"/>, at most once a frame.</summary>
    public event Action<LobbyView>? Changed;

    /// <summary>This player entered a lobby someone else leads.</summary>
    public event Action? Joined;

    /// <summary>The leader asks this player to install a plugin.</summary>
    public event Action<InstallRequest>? InstallAsked;

    /// <summary>A line to show the player.</summary>
    public event Action<string>? Told;

    /// <summary>A plugin's name for the player, by id; the id when unknown.</summary>
    public Func<string, string> PluginName { get; set; } = id => id;

    /// <summary>Whether the plugin registry approves a plugin. Install requests for any other are dropped.</summary>
    public Func<string, bool> Approved { get; set; } = _ => false;

    private bool InLobby => _lobby != 0;
    private ulong Owner => _steam.Owner(_lobby);
    private bool IsLeader => InLobby && Owner == _steam.Me;
    private string Data(string key) => _steam.LobbyData(_lobby, key);
    private string Data(ulong member, string key) => _steam.MemberData(_lobby, member, key);
    private List<ulong> Ids(string key) => MemberData.ReadIds(Data(key)).ToList();
    private InvitePolicy Policy => Data(LobbyKeys.Invite) == All ? InvitePolicy.All : InvitePolicy.Leader;
    private bool Running => Data(LobbyKeys.Start).Length > 0;

    /// <summary>Opens a lobby this player leads. Null, or why not.</summary>
    public string? Open()
    {
        if (InLobby) { return IsLeader ? null : "leave your lobby first"; }
        if (_creating) { return null; }
        _creating = true;
        _steam.Create(LobbyKeys.SteamMemberLimit);
        return null;
    }

    /// <summary>Leaves the lobby and forgets it: the next start does not join it again.</summary>
    public void Leave()
    {
        LeaveSteam();
        _saved?.Write(null);
        Refresh();
    }

    public string? SetTeam(Team team)
    {
        if (!InLobby) { return "open a lobby first"; }
        _team = team;
        _dirty = true;
        return null;
    }

    /// <summary>Invites a Steam friend: the leader writes them down; a member allowed to invite tells the leader.</summary>
    public string? Invite(ulong friend)
    {
        if (!InLobby) { return "open a lobby first"; }
        var removed = Ids(LobbyKeys.Removed);
        if (IsLeader)
        {
            if (removed.Remove(friend)) { _steam.SetLobbyData(_lobby, LobbyKeys.Removed, MemberData.WriteIds(removed)); }
            AddInvited(friend);
        }
        else
        {
            if (Policy == InvitePolicy.Leader) { return "only the leader can invite"; }
            if (removed.Contains(friend)) { return "Removed by the leader"; }
            Send(LobbyLine.Invited, new[] { Owner }, friend.ToString(CultureInfo.InvariantCulture));
        }
        _steam.Invite(_lobby, friend);
        return null;
    }

    public string? SetPolicy(InvitePolicy policy)
    {
        if (!IsLeader) { return "only the leader can change who invites"; }
        _steam.SetLobbyData(_lobby, LobbyKeys.Invite, policy == InvitePolicy.All ? All : Leader);
        return null;
    }

    public string? MakeLeader(ulong member)
    {
        if (!IsLeader) { return "only the leader can hand over the lead"; }
        if (Running) { return "the leader cannot change during a game"; }
        if (Build().Members.FirstOrDefault(m => m.Steam == member) is not { SameVersion: true } || member == _steam.Me) { return "that player cannot lead"; }
        return _steam.SetOwner(_lobby, member) ? null : "Steam did not hand over the lobby";
    }

    public string? Remove(ulong member)
    {
        if (!IsLeader) { return "only the leader can remove a player"; }
        if (Running) { return "players cannot be removed during a game"; }
        if (member == _steam.Me) { return "the leader cannot remove themselves"; }
        var removed = Ids(LobbyKeys.Removed);
        if (!removed.Contains(member)) { removed.Add(member); }
        _steam.SetLobbyData(_lobby, LobbyKeys.Removed, MemberData.WriteIds(removed));
        var invited = Ids(LobbyKeys.Invited);
        if (invited.Remove(member)) { _steam.SetLobbyData(_lobby, LobbyKeys.Invited, MemberData.WriteIds(invited)); }
        SendLeave(member, LeaveRemoved);
        return null;
    }

    /// <summary>Asks <paramref name="members"/> to install a plugin's version for a mode.</summary>
    public string? AskInstall(string pluginId, string version, string modeId, IReadOnlyList<ulong> members)
    {
        if (!IsLeader) { return "only the leader can ask"; }
        if (members.Count == 0) { return "nobody to ask"; }
        Send(LobbyLine.Install, members, pluginId, version, modeId);
        return null;
    }

    /// <summary>This player's answer: install (shown as installing until the plugin is there), or leave the lobby.</summary>
    public void Answer(InstallRequest request, bool install)
    {
        if (!InLobby) { return; }
        if (install)
        {
            _installing = request;
            _dirty = true;
            return;
        }
        Send(LobbyLine.Declined, Array.Empty<ulong>(), request.PluginId);
        Leave();
        Told?.Invoke("You left the lobby.");
    }

    /// <summary>The install asked for did not finish: this player is no longer shown installing.</summary>
    public void InstallEnded()
    {
        _installing = null;
        _dirty = true;
    }

    /// <summary>The leader's game starts: the members' ProLeak see the new start and come. Null, or why not.</summary>
    public string? Start(string mode, bool record)
    {
        if (!IsLeader) { return "Only the leader starts a game."; }
        _steam.SetLobbyData(_lobby, LobbyKeys.Mode, mode);
        _steam.SetLobbyData(_lobby, LobbyKeys.Record, record ? Yes : "0");
        _steam.SetLobbyData(_lobby, LobbyKeys.Start, Guid.NewGuid().ToString("N"));
        return null;
    }

    /// <summary>The leader's game ended; the lobby stays for the next one.</summary>
    public void Ended()
    {
        if (!IsLeader) { return; }
        _steam.SetLobbyData(_lobby, LobbyKeys.Start, "");
        _steam.SetLobbyData(_lobby, LobbyKeys.Mode, "");
    }

    /// <summary>Each frame: this player's data written, the leader's rules applied, the view raised when it changed.</summary>
    public void Tick()
    {
        if (_disposed) { return; }
        if (InLobby)
        {
            WriteMine();
            var owner = Owner;
            var previous = _knownOwner;
            if (owner != _knownOwner)
            {
                if (!_trusted.Contains(owner))
                {
                    // Steam handed the lobby to a client that never counted: its data and lines are not the lobby's.
                    Leave();
                    Told?.Invoke("The lobby's new leader is not one of its players, so you left it.");
                    return;
                }
                if (_knownRunning && !_steam.Members(_lobby).Contains(_knownOwner)) { Told?.Invoke("The leader's game ended."); }
                _knownOwner = owner;
                _dirty = true;
            }
            if (IsLeader)
            {
                TakeOver(previous);
                Enforce();
            }
            else { _owning = false; }
        }
        if (_dirty) { Refresh(); }
    }

    /// <summary>The game closes: Steam lets go of the lobby, which the next start joins again.</summary>
    public void Dispose()
    {
        if (_disposed) { return; }
        _disposed = true;
        _steam.Created -= OnCreated;
        _steam.Entered -= OnEntered;
        _steam.Updated -= OnUpdated;
        _steam.Line -= OnLine;
        _steam.JoinRequested -= JoinLobby;
        if (InLobby) { _steam.Leave(_lobby); }
        _lobby = 0;
    }

    private void JoinLobby(ulong lobby)
    {
        if (lobby == 0 || lobby == _lobby || lobby == _pending) { return; }
        if (InLobby) { LeaveSteam(); }
        _pending = lobby;
        _steam.Join(lobby);
    }

    private void LeaveSteam()
    {
        if (InLobby) { _steam.Leave(_lobby); }
        _lobby = 0;
        _pending = 0;
        _creating = false;
        _owning = false;
        _knownOwner = 0;
        _knownRunning = false;
        _team = Team.None;
        _installing = null;
        _written.Clear();
        _trusted.Clear();
        _seen.Clear();
        _sent.Clear();
        _dirty = true;
    }

    private void OnCreated(ulong lobby, string? error)
    {
        if (!_creating) { return; }
        _creating = false;
        if (lobby == 0)
        {
            Told?.Invoke("The lobby could not open: " + (error ?? "Steam refused") + ".");
            return;
        }
        _lobby = lobby;
        _knownOwner = _steam.Me;
        _trusted.Add(_steam.Me);
        foreach (var (key, value) in new[]
        {
            (LobbyKeys.Protocol, LobbyKeys.ProtocolValue), (LobbyKeys.Version, _version), (LobbyKeys.Invite, Leader),
            (LobbyKeys.Invited, MemberData.WriteIds(new[] { _steam.Me })),
            (LobbyKeys.Removed, ""), (LobbyKeys.Start, ""), (LobbyKeys.Mode, ""), (LobbyKeys.Record, "0"),
        })
        {
            _steam.SetLobbyData(_lobby, key, value);
        }
        _owning = true;
        _saved?.Write(lobby);
        WriteMine();
        _dirty = true;
    }

    private void OnEntered(ulong lobby, bool ok)
    {
        if (lobby != _pending) { return; }
        _pending = 0;
        if (!ok)
        {
            _saved?.Write(null);
            _dirty = true;
            return;
        }
        if (_steam.LobbyData(lobby, LobbyKeys.Protocol) != LobbyKeys.ProtocolValue)
        {
            // Another game's lobby, or an older ProLeak's.
            _steam.Leave(lobby);
            _saved?.Write(null);
            _dirty = true;
            return;
        }
        _lobby = lobby;
        _knownOwner = Owner;
        _trusted.Add(_knownOwner);
        _saved?.Write(lobby);
        WriteMine();
        _dirty = true;
        if (Owner != _steam.Me) { Joined?.Invoke(); }
    }

    private void OnUpdated(ulong lobby)
    {
        if (lobby == _lobby && InLobby) { _dirty = true; }
    }

    private const string LeaveRemoved = "removed";
    private const string LeaveFull = "full";
    private const string LeaveProtocol = "protocol";

    private void OnLine(ulong lobby, ulong from, string text)
    {
        if (lobby != _lobby || !InLobby || LobbyLine.Parse(text) is not { } line) { return; }
        var me = _steam.Me;
        var fromLeader = from == Owner && _trusted.Contains(from);
        switch (line.Op)
        {
            case LobbyLine.Leave when fromLeader && from != me && line.For(me):
                Leave();
                Told?.Invoke(line.Args[0] switch
                {
                    LeaveFull => "The lobby is full.",
                    LeaveProtocol => "You left the lobby.",
                    _ => "You were removed from the lobby.",
                });
                break;
            case LobbyLine.Install when fromLeader && from != me && line.For(me) && Approved(line.Args[0]):
                InstallAsked?.Invoke(new InstallRequest(line.Args[0], line.Args[1], line.Args[2], from));
                break;
            case LobbyLine.Invited when IsLeader && line.For(me) && Policy == InvitePolicy.All && Build().Members.Any(m => m.Steam == from):
                if (ulong.TryParse(line.Args[0], NumberStyles.None, CultureInfo.InvariantCulture, out var friend) && friend != 0
                    && !Ids(LobbyKeys.Removed).Contains(friend))
                {
                    AddInvited(friend);
                }
                break;
            case LobbyLine.Declined when from != me:
                Told?.Invoke($"{_steam.Name(from)} declined to install {PluginName(line.Args[0])} and left the lobby.");
                break;
        }
    }

    private void AddInvited(ulong friend)
    {
        var invited = Ids(LobbyKeys.Invited);
        if (invited.Contains(friend)) { return; }
        invited.Add(friend);
        _steam.SetLobbyData(_lobby, LobbyKeys.Invited, MemberData.WriteIds(invited));
    }

    private void Send(string op, IReadOnlyList<ulong> to, params string[] args) => _steam.SendLine(_lobby, new LobbyLine(op, to, args).Format());

    private void SendLeave(ulong member, string why)
    {
        if (_sent.Add(member.ToString(CultureInfo.InvariantCulture) + why)) { Send(LobbyLine.Leave, new[] { member }, why); }
    }

    // This player's member data, each value written only when it changed.
    private void WriteMine()
    {
        var plugins = _plugins();
        if (_installing is { } i && plugins.Any(p => p.Id == i.PluginId && p.Version == i.Version && !p.Dev)) { _installing = null; }
        var account = _account();
        var values = new List<(string, string)>
        {
            (LobbyKeys.Protocol, LobbyKeys.ProtocolValue), (LobbyKeys.Version, _version), (LobbyKeys.Team, MemberData.WriteTeam(_team)),
            (LobbyKeys.Plugins, MemberData.WritePlugins(plugins)),
            (LobbyKeys.State, MemberData.WriteState(_installing != null ? MemberState.Installing : _state())),
        };
        if (account.Length == LobbyLaunch.AccountLength) { values.Add((LobbyKeys.PlayFab, account)); }
        foreach (var (key, value) in values)
        {
            if (_written.TryGetValue(key, out var old) && old == value) { continue; }
            _steam.SetMemberData(_lobby, key, value);
            _written[key] = value;
        }
    }

    // A member who became the owner writes the lobby as theirs, keeping its lists; a game whose
    // leader left is over.
    private void TakeOver(ulong previous)
    {
        if (_owning) { return; }
        _owning = true;
        _steam.SetLobbyData(_lobby, LobbyKeys.Protocol, LobbyKeys.ProtocolValue);
        _steam.SetLobbyData(_lobby, LobbyKeys.Version, _version);
        _steam.SetLobbyData(_lobby, LobbyKeys.Invite, Policy == InvitePolicy.All ? All : Leader);
        _steam.SetLobbyData(_lobby, LobbyKeys.Invited, Data(LobbyKeys.Invited));
        _steam.SetLobbyData(_lobby, LobbyKeys.Removed, Data(LobbyKeys.Removed));
        AddInvited(_steam.Me);
        if (Running && previous != _steam.Me && !_steam.Members(_lobby).Contains(previous))
        {
            _steam.SetLobbyData(_lobby, LobbyKeys.Start, "");
            _steam.SetLobbyData(_lobby, LobbyKeys.Mode, "");
        }
    }

    // The leader sends away who may not stay: no lobby format after the grace, removed, never
    // invited (after the grace, as the invite may still be on its way), or past the most players.
    private void Enforce()
    {
        var now = _clock();
        var members = _steam.Members(_lobby);
        foreach (var gone in _seen.Keys.Where(k => !members.Contains(k)).ToList()) { _seen.Remove(gone); }
        var removed = Ids(LobbyKeys.Removed);
        var invited = Ids(LobbyKeys.Invited);
        var me = _steam.Me;
        foreach (var m in members.Where(m => m != me))
        {
            if (!_seen.TryGetValue(m, out var since)) { _seen[m] = since = now; }
            var graceOver = now - since >= LobbyKeys.ProtocolGraceMs;
            if (Data(m, LobbyKeys.Protocol) != LobbyKeys.ProtocolValue)
            {
                if (graceOver) { SendLeave(m, LeaveProtocol); }
            }
            else if (removed.Contains(m)) { SendLeave(m, LeaveRemoved); }
            else if (!invited.Contains(m) && graceOver) { SendLeave(m, LeaveRemoved); }
        }
        foreach (var extra in Counted().Skip(LobbyKeys.MostPlayers)) { SendLeave(extra, LeaveFull); }
    }

    // The members who count, in join order, before the cap.
    private IEnumerable<ulong> Counted()
    {
        var owner = Owner;
        var removed = Ids(LobbyKeys.Removed);
        var invited = Ids(LobbyKeys.Invited);
        return _steam.Members(_lobby).Where(m => Data(m, LobbyKeys.Protocol) == LobbyKeys.ProtocolValue && !removed.Contains(m)
            && (m == owner || invited.Contains(m)));
    }

    private LobbyView Build()
    {
        if (!InLobby) { return LobbyView.None; }
        var owner = Owner;
        var me = _steam.Me;
        var lobbyVersion = Data(LobbyKeys.Version);
        var members = Counted().Take(LobbyKeys.MostPlayers).Select(m =>
        {
            var version = Data(m, LobbyKeys.Version);
            return new LobbyMember(m, _steam.Name(m), Data(m, LobbyKeys.PlayFab), MemberData.ReadTeam(Data(m, LobbyKeys.Team)),
                MemberData.ReadState(Data(m, LobbyKeys.State)), MemberData.ReadPlugins(Data(m, LobbyKeys.Plugins)), m == owner, version,
                version == lobbyVersion);
        }).ToList();
        var role = owner == me ? LobbyRole.Leader : LobbyRole.Member;
        var start = Data(LobbyKeys.Start);
        var canRejoin = role == LobbyRole.Member && start.Length > 0 && _state() != MemberState.Game;
        return new LobbyView(_lobby, me, role, Policy, members, Data(LobbyKeys.Mode), start, Data(LobbyKeys.Record) == Yes, canRejoin,
            lobbyVersion.Length > 0 && lobbyVersion != _version ? lobbyVersion : null);
    }

    private void Refresh()
    {
        var view = Build();
        var key = view.Key();
        _dirty = false;
        _view = view;
        if (InLobby)
        {
            _knownRunning = view.GameRunning;
            _trusted.Clear();
            foreach (var m in view.Members) { _trusted.Add(m.Steam); }
        }
        if (key == _viewKey) { return; }
        _viewKey = key;
        Changed?.Invoke(view);
    }
}
