using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Lobby;
using ProLeak.Server;

namespace ProLeak.Game.LocalServer;

/// <summary>The lobby's counted members as the players the server seats.</summary>
internal static class LobbySeats
{
    private const int AccountLength = 16;

    /// <summary>
    /// Each member as a player (Red plays west, Blue east), the index of this player (the leader,
    /// whose account is <paramref name="myAccount"/>), or why someone cannot be seated.
    /// </summary>
    public static (IReadOnlyList<LobbyPlayer> Players, int Host, string? Problem) Players(LobbyView view, string myAccount)
    {
        var players = new List<LobbyPlayer>();
        var host = -1;
        foreach (var m in view.Members)
        {
            var account = m.Steam == view.Me ? myAccount : m.PlayFabId;
            if (account.Length != AccountLength) { return (players, host, $"{m.Name} is not signed in to Legion TD 2 yet."); }
            if (m.Steam == view.Me) { host = players.Count; }
            players.Add(new LobbyPlayer(account, m.Name, m.Team switch { Team.Red => SeatTeam.West, Team.Blue => SeatTeam.East, _ => SeatTeam.None }));
        }
        return host < 0 ? (players, host, "you are not in the lobby") : (players, host, null);
    }
}
