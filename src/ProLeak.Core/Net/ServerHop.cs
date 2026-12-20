using System;
using System.Net;

namespace ProLeak.Core.Net;

/// <summary>
/// Where the game's client may go from the server it played on. A server of this computer (a
/// local game, a replay, a friend's game through the relay) never sends the client to a server
/// elsewhere: such a server would receive the player's session ticket. The client signs in again
/// at the login server after the game, which needs no message from the game's server.
/// </summary>
public static class ServerHop
{
    /// <summary>
    /// True when the client may go from <paramref name="from"/> (the host it last aimed at) to
    /// <paramref name="to"/>; <paramref name="login"/> is a connection to the login server.
    /// </summary>
    public static bool Allowed(string? from, string to, bool login) => login || !OnThisComputer(from) || OnThisComputer(to);

    private static bool OnThisComputer(string? host) =>
        host != null && (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address)));
}
