using System;
using System.Collections.Generic;

namespace ProLeak.Core.Lobby;

/// <summary>How entering a lobby went.</summary>
public enum LobbyEntry
{
    /// <summary>This player is in it.</summary>
    In,
    /// <summary>The lobby no longer exists.</summary>
    Gone,
    /// <summary>It has no room left.</summary>
    Full,
    /// <summary>Steam does not let this player in.</summary>
    Refused,
    /// <summary>Steam could not do it now; the lobby may still be there.</summary>
    Failed,
}

/// <summary>
/// Steam's lobbies as a <see cref="LobbySession"/> uses them. Only the lobby's owner writes lobby
/// data; each member writes their own member data. Callbacks come on the main thread.
/// </summary>
public interface ILobbyTransport
{
    /// <summary>This player's Steam id.</summary>
    ulong Me { get; }

    /// <summary>Opens a lobby this player owns; answered by <see cref="Created"/>.</summary>
    void Create(int memberLimit);

    /// <summary>Enters a lobby; answered by <see cref="Entered"/>.</summary>
    void Join(ulong lobby);

    void Leave(ulong lobby);
    ulong Owner(ulong lobby);

    /// <summary>The lobby's members, in the order they joined.</summary>
    IReadOnlyList<ulong> Members(ulong lobby);

    /// <summary>A lobby data value; empty when unset.</summary>
    string LobbyData(ulong lobby, string key);

    /// <summary>Writes a lobby data value; false unless this player owns the lobby.</summary>
    bool SetLobbyData(ulong lobby, string key, string value);

    /// <summary>A member data value; empty when unset.</summary>
    string MemberData(ulong lobby, ulong member, string key);

    /// <summary>Writes this player's own member data.</summary>
    void SetMemberData(ulong lobby, string key, string value);

    /// <summary>Sends a chat line every member hears, this player included.</summary>
    bool SendLine(ulong lobby, string line);

    /// <summary>Hands the lobby to another member; false unless this player owns it.</summary>
    bool SetOwner(ulong lobby, ulong member);

    /// <summary>Sends a Steam friend an invite to the lobby.</summary>
    bool Invite(ulong lobby, ulong friend);

    /// <summary>A Steam user's name.</summary>
    string Name(ulong user);

    /// <summary>A lobby this player asked for opened (its id), or did not (0, and why).</summary>
    event Action<ulong, string?> Created;

    /// <summary>This player entered a lobby, or could not.</summary>
    event Action<ulong, LobbyEntry> Entered;

    /// <summary>A lobby's data, a member's data or its membership changed.</summary>
    event Action<ulong> Updated;

    /// <summary>A chat line came: the lobby, its sender and its text.</summary>
    event Action<ulong, ulong, string> Line;

    /// <summary>A Steam user's name, state or picture changed.</summary>
    event Action<ulong> PersonChanged;

    /// <summary>The player accepted an invite to a lobby (or asked to join a friend's) while the game runs.</summary>
    event Action<ulong> JoinRequested;
}
