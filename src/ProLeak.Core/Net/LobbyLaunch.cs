using System.Collections.Generic;
using System.Globalization;

namespace ProLeak.Core.Net;

/// <summary>
/// What a friends lobby needs from Steam's side of a start: the lobby of an invite the game was
/// started from, and when a member's account is told to the lobby.
/// </summary>
public static class LobbyLaunch
{
    private const string ConnectLobby = "+connect_lobby";

    /// <summary>
    /// The lobby of an invite accepted while the game was closed: Steam starts the game with
    /// <c>+connect_lobby</c> and the lobby's Steam id, and tells no join request. Null without one.
    /// </summary>
    public static ulong? InvitedLobby(IReadOnlyList<string> args)
    {
        for (var i = 0; i + 1 < args.Count; i++)
        {
            if (args[i] == ConnectLobby && ulong.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id != 0)
            {
                return id;
            }
        }
        return null;
    }

    /// <summary>The length of a PlayFab account id, which the game knows once it has signed in.</summary>
    public const int AccountLength = 16;

    /// <summary>
    /// The account to tell the lobby, or null when the lobby holds it already or the game has not
    /// signed in yet: a player who joins before the game signs in tells it once it has.
    /// </summary>
    public static string? AccountToTell(string told, string account) =>
        account.Length == AccountLength && account != told ? account : null;
}
