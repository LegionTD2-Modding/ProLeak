namespace ProLeak.Core.Lobby;

/// <summary>
/// The keys of a ProLeak lobby's Steam data. The leader writes the lobby's own; each member writes
/// their own member data. The key <c>proleak</c> is never written: older ProLeak versions read it,
/// and a lobby without it makes them leave at once.
/// </summary>
public static class LobbyKeys
{
    /// <summary>The lobby format, in both lobby and member data.</summary>
    public const string Protocol = "proleak-lobby";

    /// <summary>The lobby format this ProLeak speaks.</summary>
    public const string ProtocolValue = "2";

    /// <summary>A ProLeak version: the leader's in lobby data, the member's in member data.</summary>
    public const string Version = "version";

    /// <summary>Who may invite: <c>leader</c> or <c>all</c>.</summary>
    public const string Invite = "invite";

    /// <summary>Who may pause the game: <c>leader</c>, or everyone when empty.</summary>
    public const string Pause = "pause";

    /// <summary>The Steam ids invited to the lobby.</summary>
    public const string Invited = "invited";

    /// <summary>The Steam ids the leader removed.</summary>
    public const string Removed = "removed";

    /// <summary>The mode being started or played (<c>plugin:name</c>).</summary>
    public const string Mode = "mode";

    /// <summary>A token per game start, then a colon and the Steam ids it has seats for; empty between games.</summary>
    public const string Start = "start";

    /// <summary><c>1</c> when the game records.</summary>
    public const string Record = "record";

    /// <summary>A member's PlayFab account.</summary>
    public const string PlayFab = "playfab";

    /// <summary>A member's slot: <c>1</c> to <c>4</c> West, <c>5</c> to <c>8</c> East, empty for no team.</summary>
    public const string Slot = "slot";

    /// <summary>The slots the leader gave to bots, comma-separated.</summary>
    public const string Bots = "bots";

    /// <summary>The slots the leader locked, comma-separated: nobody takes them.</summary>
    public const string Locked = "locked";

    /// <summary>A member's installed and enabled plugins.</summary>
    public const string Plugins = "plugins";

    /// <summary>What a member is doing: <c>menu</c>, <c>busy</c>, <c>installing</c> or <c>game</c>.</summary>
    public const string State = "state";

    /// <summary>Every counted member and the leader count up to this many players.</summary>
    public const int MostPlayers = 8;

    /// <summary>The invited list keeps at most this many Steam ids.</summary>
    public const int MostInvited = 100;

    /// <summary>Steam's own member limit, above <see cref="MostPlayers"/> so members that do not count cannot fill it.</summary>
    public const int SteamMemberLimit = 16;

    /// <summary>A joiner who shows no lobby format within this many milliseconds is sent away.</summary>
    public const long ProtocolGraceMs = 15_000;
}
