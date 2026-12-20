using System;
using System.Collections.Generic;
using System.Text;
using ProLeak.Core.Lobby;
using Steamworks;

namespace ProLeak.Game.Net;

/// <summary>
/// Steam's friends-only lobbies, as <see cref="LobbySession"/> uses them: one Steamworks call per
/// method, and Steam's callbacks as events. ProLeak's rich presence key <c>proleak</c> holds its
/// version, which tells friends this player runs ProLeak. Main thread.
/// </summary>
internal sealed class SteamLobbies : ILobbyTransport, IDisposable
{
    /// <summary>The rich presence key that marks a player running ProLeak.</summary>
    public const string PresenceKey = "proleak";

    // A lobby chat line ProLeak reads is at most this long (LobbyLine.MostBytes, with room).
    private const int MostLineBytes = 4096;

    private readonly List<IDisposable> _callbacks = new();
    private readonly byte[] _line = new byte[MostLineBytes];

    public SteamLobbies(string version)
    {
        _callbacks.Add(Callback<LobbyCreated_t>.Create(c => Created?.Invoke(c.m_eResult == EResult.k_EResultOK ? c.m_ulSteamIDLobby : 0UL,
            c.m_eResult == EResult.k_EResultOK ? null : c.m_eResult.ToString())));
        _callbacks.Add(Callback<LobbyEnter_t>.Create(e => Entered?.Invoke(e.m_ulSteamIDLobby, Entry(e.m_EChatRoomEnterResponse))));
        _callbacks.Add(Callback<LobbyDataUpdate_t>.Create(u => Updated?.Invoke(u.m_ulSteamIDLobby)));
        _callbacks.Add(Callback<LobbyChatUpdate_t>.Create(u => Updated?.Invoke(u.m_ulSteamIDLobby)));
        _callbacks.Add(Callback<LobbyChatMsg_t>.Create(ChatMessage));
        _callbacks.Add(Callback<GameLobbyJoinRequested_t>.Create(r => JoinRequested?.Invoke(r.m_steamIDLobby.m_SteamID)));
        _callbacks.Add(Callback<PersonaStateChange_t>.Create(p => PersonChanged?.Invoke(p.m_ulSteamID)));
        SteamFriends.SetRichPresence(PresenceKey, version);
    }

    public ulong Me => SteamUser.GetSteamID().m_SteamID;

    public event Action<ulong, string?>? Created;
    public event Action<ulong, LobbyEntry>? Entered;
    public event Action<ulong>? Updated;
    public event Action<ulong, ulong, string>? Line;
    public event Action<ulong>? JoinRequested;
    public event Action<ulong>? PersonChanged;

    private static LobbyEntry Entry(uint response)
    {
        bool Is(EChatRoomEnterResponse answer) => response == Convert.ToUInt32(answer);
        return Is(EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess) ? LobbyEntry.In
            : Is(EChatRoomEnterResponse.k_EChatRoomEnterResponseDoesntExist) ? LobbyEntry.Gone
            : Is(EChatRoomEnterResponse.k_EChatRoomEnterResponseFull) ? LobbyEntry.Full
            : Is(EChatRoomEnterResponse.k_EChatRoomEnterResponseError) || Is(EChatRoomEnterResponse.k_EChatRoomEnterResponseRatelimitExceeded) ? LobbyEntry.Failed
            : LobbyEntry.Refused;
    }

    public void Create(int memberLimit) => SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, memberLimit);

    public void Join(ulong lobby) => SteamMatchmaking.JoinLobby(new CSteamID(lobby));

    public void Leave(ulong lobby) => SteamMatchmaking.LeaveLobby(new CSteamID(lobby));

    public ulong Owner(ulong lobby) => SteamMatchmaking.GetLobbyOwner(new CSteamID(lobby)).m_SteamID;

    public IReadOnlyList<ulong> Members(ulong lobby)
    {
        var id = new CSteamID(lobby);
        var count = SteamMatchmaking.GetNumLobbyMembers(id);
        var members = new List<ulong>(count);
        for (var i = 0; i < count; i++) { members.Add(SteamMatchmaking.GetLobbyMemberByIndex(id, i).m_SteamID); }
        return members;
    }

    public string LobbyData(ulong lobby, string key) => SteamMatchmaking.GetLobbyData(new CSteamID(lobby), key) ?? "";

    public bool SetLobbyData(ulong lobby, string key, string value) => SteamMatchmaking.SetLobbyData(new CSteamID(lobby), key, value);

    public string MemberData(ulong lobby, ulong member, string key) =>
        SteamMatchmaking.GetLobbyMemberData(new CSteamID(lobby), new CSteamID(member), key) ?? "";

    public void SetMemberData(ulong lobby, string key, string value) => SteamMatchmaking.SetLobbyMemberData(new CSteamID(lobby), key, value);

    public bool SendLine(ulong lobby, string line)
    {
        var bytes = Encoding.UTF8.GetBytes(line);
        return SteamMatchmaking.SendLobbyChatMsg(new CSteamID(lobby), bytes, bytes.Length);
    }

    public bool SetOwner(ulong lobby, ulong member) => SteamMatchmaking.SetLobbyOwner(new CSteamID(lobby), new CSteamID(member));

    public bool Invite(ulong lobby, ulong friend) => SteamMatchmaking.InviteUserToLobby(new CSteamID(lobby), new CSteamID(friend));

    public string Name(ulong user) => SteamFriends.GetFriendPersonaName(new CSteamID(user)) ?? "";

    private void ChatMessage(LobbyChatMsg_t m)
    {
        if (m.m_eChatEntryType != Convert.ToByte(EChatEntryType.k_EChatEntryTypeChatMsg)) { return; }
        var lobby = new CSteamID(m.m_ulSteamIDLobby);
        var count = SteamMatchmaking.GetLobbyChatEntry(lobby, Convert.ToInt32(m.m_iChatID), out var from, _line, _line.Length, out _);
        if (count <= 0 || count > _line.Length) { return; }
        Line?.Invoke(m.m_ulSteamIDLobby, from.m_SteamID, Encoding.UTF8.GetString(_line, 0, count));
    }

    /// <summary>The player's Steam friends who are online: id, name, and whether they run ProLeak.</summary>
    public IReadOnlyList<(ulong Steam, string Name, bool ProLeak)> OnlineFriends()
    {
        var friends = new List<(ulong, string, bool)>();
        var count = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
        for (var i = 0; i < count; i++)
        {
            var friend = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
            if (SteamFriends.GetFriendPersonaState(friend) == EPersonaState.k_EPersonaStateOffline) { continue; }
            friends.Add((friend.m_SteamID, SteamFriends.GetFriendPersonaName(friend) ?? "",
                (SteamFriends.GetFriendRichPresence(friend, PresenceKey) ?? "").Length > 0));
        }
        return friends;
    }

    public void Dispose()
    {
        foreach (var c in _callbacks) { c.Dispose(); }
        _callbacks.Clear();
    }
}
