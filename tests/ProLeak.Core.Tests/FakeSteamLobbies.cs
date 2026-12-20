using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Lobby;

namespace ProLeak.Core.Tests;

/// <summary>
/// Steam's lobbies for several players at once, in memory: owner-only lobby data, own-only member
/// data, callbacks queued and delivered on <see cref="Pump"/> as Steam does from RunCallbacks.
/// </summary>
internal sealed class FakeSteamWorld
{
    private readonly Dictionary<ulong, FakeLobby> _lobbies = new();
    private readonly Dictionary<ulong, FakeSteam> _players = new();
    private ulong _nextLobby = 9000;

    /// <summary>A joiner hears the lobby's data change before it hears it entered.</summary>
    public bool DataBeforeEntered { get; set; }

    /// <summary>Steam answers the next joins with this instead of entering.</summary>
    public LobbyEntry? JoinAnswer { get; set; }

    public void Rename(FakeSteam p, string name)
    {
        p.DisplayName = name;
        foreach (var other in _players.Values.ToList()) { other.Queue(s => s.RaisePersonChanged(p.Me)); }
    }

    public FakeSteam Player(ulong id, string name)
    {
        var p = new FakeSteam(this, id, name);
        _players[id] = p;
        return p;
    }

    public FakeLobby? Lobby(ulong id) => _lobbies.TryGetValue(id, out var l) ? l : null;

    public string NameOf(ulong id) => _players.TryGetValue(id, out var p) ? p.DisplayName : "";

    /// <summary>Delivers every queued callback, in order, including those the delivery queues.</summary>
    public void Pump()
    {
        for (var guard = 0; guard < 100; guard++)
        {
            var any = false;
            foreach (var p in _players.Values.ToList()) { any |= p.Deliver(); }
            if (!any) { return; }
        }
        throw new InvalidOperationException("callbacks never settle");
    }

    /// <summary>A player's game closes: Steam drops them from their lobbies without a word to them.</summary>
    public void Quit(FakeSteam p)
    {
        foreach (var l in _lobbies.Values.Where(l => l.Members.Contains(p.Me)).ToList()) { Drop(l, p.Me); }
        p.Closed = true;
    }

    /// <summary>Steam hands the lobby to <paramref name="member"/> (as it may when the owner leaves).</summary>
    public void Promote(ulong lobby, ulong member)
    {
        var l = _lobbies[lobby];
        l.Owner = member;
        Changed(l);
    }

    internal ulong Create(FakeSteam p, int limit)
    {
        var l = new FakeLobby(_nextLobby++, p.Me, limit);
        _lobbies[l.Id] = l;
        l.Members.Add(p.Me);
        l.MemberData[p.Me] = new Dictionary<string, string>();
        p.Queue(s => s.RaiseCreated(l.Id, null));
        p.Queue(s => s.RaiseEntered(l.Id, LobbyEntry.In));
        return l.Id;
    }

    internal void Join(FakeSteam p, ulong id)
    {
        var refused = JoinAnswer ?? (!_lobbies.TryGetValue(id, out var l) || l.Members.Count == 0 ? LobbyEntry.Gone
            : l.Members.Count >= l.Limit ? LobbyEntry.Full : LobbyEntry.In);
        if (refused != LobbyEntry.In)
        {
            p.Queue(s => s.RaiseEntered(id, refused));
            return;
        }
        l = _lobbies[id];
        if (l.Members.Contains(p.Me)) { return; }
        l.Members.Add(p.Me);
        l.MemberData[p.Me] = new Dictionary<string, string>();
        if (DataBeforeEntered) { p.Queue(s => s.RaiseUpdated(id)); }
        p.Queue(s => s.RaiseEntered(id, LobbyEntry.In));
        Changed(l, except: p.Me);
    }

    internal void Leave(FakeSteam p, ulong id)
    {
        if (_lobbies.TryGetValue(id, out var l) && l.Members.Contains(p.Me)) { Drop(l, p.Me); }
    }

    private void Drop(FakeLobby l, ulong member)
    {
        l.Members.Remove(member);
        l.MemberData.Remove(member);
        if (l.Owner == member && l.Members.Count > 0) { l.Owner = l.Members[0]; }
        Changed(l);
    }

    internal void Changed(FakeLobby l, ulong except = 0)
    {
        foreach (var m in l.Members.Where(m => m != except)) { _players[m].Queue(s => s.RaiseUpdated(l.Id)); }
    }

    internal void Line(FakeLobby l, ulong from, string text)
    {
        foreach (var m in l.Members) { _players[m].Queue(s => s.RaiseLine(l.Id, from, text)); }
    }
}

internal sealed class FakeLobby
{
    public FakeLobby(ulong id, ulong owner, int limit)
    {
        Id = id;
        Owner = owner;
        Limit = limit;
    }

    public ulong Id { get; }
    public ulong Owner { get; set; }
    public int Limit { get; }
    public List<ulong> Members { get; } = new();
    public Dictionary<string, string> Data { get; } = new();
    public Dictionary<ulong, Dictionary<string, string>> MemberData { get; } = new();
    public List<(ulong From, ulong To)> Invites { get; } = new();
}

internal sealed class FakeSteam : ILobbyTransport
{
    private readonly FakeSteamWorld _world;
    private readonly List<Action<FakeSteam>> _queue = new();

    public FakeSteam(FakeSteamWorld world, ulong me, string name)
    {
        _world = world;
        Me = me;
        DisplayName = name;
    }

    public ulong Me { get; }
    public string DisplayName { get; set; }
    /// <summary>Steam does not know the lobby's owner.</summary>
    public bool OwnerUnknown { get; set; }
    public bool Closed { get; set; }

    public event Action<ulong, string?>? Created;
    public event Action<ulong, LobbyEntry>? Entered;
    public event Action<ulong>? PersonChanged;
    public event Action<ulong>? Updated;
    public event Action<ulong, ulong, string>? Line;
    public event Action<ulong>? JoinRequested;

    internal void Queue(Action<FakeSteam> callback)
    {
        if (!Closed) { _queue.Add(callback); }
    }

    internal bool Deliver()
    {
        if (_queue.Count == 0) { return false; }
        var now = _queue.ToList();
        _queue.Clear();
        foreach (var c in now) { c(this); }
        return true;
    }

    internal void RaiseCreated(ulong lobby, string? error) => Created?.Invoke(lobby, error);
    internal void RaiseEntered(ulong lobby, LobbyEntry entry) => Entered?.Invoke(lobby, entry);
    internal void RaisePersonChanged(ulong user) => PersonChanged?.Invoke(user);
    internal void RaiseUpdated(ulong lobby) => Updated?.Invoke(lobby);
    internal void RaiseLine(ulong lobby, ulong from, string text) => Line?.Invoke(lobby, from, text);

    /// <summary>The player accepts an invite in the Steam overlay while their game runs.</summary>
    public void AcceptInvite(ulong lobby) => Queue(s => s.JoinRequested?.Invoke(lobby));

    public void Create(int memberLimit) => _world.Create(this, memberLimit);
    public void Join(ulong lobby) => _world.Join(this, lobby);
    public void Leave(ulong lobby) => _world.Leave(this, lobby);
    public ulong Owner(ulong lobby) => OwnerUnknown ? 0 : _world.Lobby(lobby)?.Owner ?? 0;
    public IReadOnlyList<ulong> Members(ulong lobby) => _world.Lobby(lobby)?.Members.ToList() ?? new List<ulong>();
    public string LobbyData(ulong lobby, string key) => _world.Lobby(lobby)?.Data.TryGetValue(key, out var v) == true ? v! : "";

    public bool SetLobbyData(ulong lobby, string key, string value)
    {
        if (_world.Lobby(lobby) is not { } l || l.Owner != Me) { return false; }
        if (l.Data.TryGetValue(key, out var old) && old == value) { return true; }
        l.Data[key] = value;
        _world.Changed(l);
        return true;
    }

    public string MemberData(ulong lobby, ulong member, string key) =>
        _world.Lobby(lobby)?.MemberData.TryGetValue(member, out var d) == true && d!.TryGetValue(key, out var v) ? v : "";

    public void SetMemberData(ulong lobby, string key, string value)
    {
        if (_world.Lobby(lobby) is not { } l || !l.MemberData.TryGetValue(Me, out var d)) { return; }
        if (d.TryGetValue(key, out var old) && old == value) { return; }
        d[key] = value;
        _world.Changed(l);
    }

    public bool SendLine(ulong lobby, string line)
    {
        if (_world.Lobby(lobby) is not { } l || !l.Members.Contains(Me)) { return false; }
        _world.Line(l, Me, line);
        return true;
    }

    public bool SetOwner(ulong lobby, ulong member)
    {
        if (_world.Lobby(lobby) is not { } l || l.Owner != Me || !l.Members.Contains(member)) { return false; }
        l.Owner = member;
        _world.Changed(l);
        return true;
    }

    public bool Invite(ulong lobby, ulong friend)
    {
        if (_world.Lobby(lobby) is not { } l) { return false; }
        l.Invites.Add((Me, friend));
        return true;
    }

    public string Name(ulong user) => _world.NameOf(user);
}
