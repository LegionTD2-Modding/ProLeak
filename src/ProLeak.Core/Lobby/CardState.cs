using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Versioning;

namespace ProLeak.Core.Lobby;

/// <summary>
/// Whether a mode's card can start a game for this lobby: why not (the card's disabled tooltip),
/// the members the leader can ask to install the mode's plugin, and whether the leader must
/// update it first.
/// </summary>
public sealed class CardState
{
    public CardState(bool enabled, string reason, IReadOnlyList<ulong> askInstall, bool leaderUpdates)
    {
        Enabled = enabled;
        Reason = reason;
        AskInstall = askInstall;
        LeaderUpdates = leaderUpdates;
    }

    public static readonly CardState Playable = new(true, "", Array.Empty<ulong>(), false);

    public bool Enabled { get; }
    public string Reason { get; }
    public IReadOnlyList<ulong> AskInstall { get; }
    public bool LeaderUpdates { get; }
}

public static class CardStates
{
    /// <summary>
    /// The card of the mode <paramref name="title"/> for <paramref name="view"/>. Checks, first
    /// failing first: the number of players, the team picks against the seats, then the
    /// <see cref="Members"/> checks. Without a lobby the player is alone.
    /// </summary>
    public static CardState For(LobbyView view, string title, ModeSeats seats, ModePlugin? plugin)
    {
        var members = view.Members;
        var count = Math.Max(1, members.Count);
        if (count > seats.Max) { return No($"{title} is for {Players(seats.Max)}. The lobby has {count}."); }
        if (count < seats.Min) { return No($"{title} needs {Players(seats.Min)}. The lobby has {count}."); }
        foreach (var team in new[] { Team.West, Team.East })
        {
            var picked = members.Where(m => m.Team == team).ToList();
            var room = seats.Seats(team);
            if (picked.Count > 0 && room == 0) { return No($"This mode has no player seats on the {team} team. {Names(picked)} picked the {team} team."); }
            if (picked.Count > room) { return No($"This mode has {room} seat{(room == 1 ? "" : "s")} on the {team} team. {picked.Count} players picked the {team} team."); }
        }
        // Without a lobby the player alone has picked no team.
        var free = count - members.Count(m => m.Team != Team.None);
        foreach (var team in new[] { Team.West, Team.East })
        {
            var missing = Math.Max(0, seats.Humans(team) - members.Count(m => m.Team == team));
            if (missing > free) { return No($"This mode needs a player on the {team} team."); }
            free -= missing;
        }
        return Members(view, plugin) ?? CardState.Playable;
    }

    /// <summary>
    /// The checks on the members themselves, first failing first: two members on one account,
    /// members busy or installing, members on another ProLeak, members without the leader's
    /// version of the mode's plugin, and last that only the leader starts. Null when they pass.
    /// </summary>
    public static CardState? Members(LobbyView view, ModePlugin? plugin)
    {
        var members = view.Members;
        if (members.Where(m => m.PlayFabId.Length > 0).GroupBy(m => m.PlayFabId).FirstOrDefault(g => g.Count() > 1) is { } shared)
        {
            return No($"{Names(shared)} use the same Legion TD 2 account.");
        }
        var others = members.Where(m => !m.Leader).ToList();
        if (others.Where(m => m.State == MemberState.Busy).ToList() is { Count: > 0 } busy) { return No($"{Names(busy)} {Are(busy)} in another game."); }
        if (others.Where(m => m.State == MemberState.Installing).ToList() is { Count: > 0 } installing)
        {
            return No($"{Names(installing)} {Are(installing)} installing a plugin.");
        }
        var leaderVersion = members.FirstOrDefault(m => m.Leader)?.Version ?? "";
        if (others.Where(m => !m.SameVersion).ToList() is { Count: > 0 } behind) { return No($"{Names(behind)} {Needs(behind)} ProLeak {leaderVersion}."); }
        if (plugin != null && PluginCheck(others, plugin) is { } missingPlugin) { return missingPlugin; }
        if (view.Role == LobbyRole.Member) { return No("Only the leader starts a game."); }
        return null;
    }

    private static CardState? PluginCheck(IReadOnlyList<LobbyMember> others, ModePlugin plugin)
    {
        var lacking = others.Where(m => !m.Plugins.Any(p => p.Id == plugin.Id && p.Version == plugin.LeaderVersion)).ToList();
        if (lacking.Count == 0) { return null; }
        PluginHeld? Held(LobbyMember m) => m.Plugins.FirstOrDefault(p => p.Id == plugin.Id);
        var ahead = lacking.Where(m => Held(m) is { Dev: false } h && Newer(h.Version, plugin.LeaderVersion)).ToList();
        if (ahead.Count > 0)
        {
            var version = Held(ahead[0])!.Version;
            return new CardState(false, $"Update {plugin.Name} to {version} to play with {Names(ahead)}.", Array.Empty<ulong>(), true);
        }
        var older = lacking.Any(m => Held(m) is { Dev: false });
        var reason = $"{Names(lacking)} {(lacking.Count == 1 ? "doesn't" : "don't")} have {plugin.Name}{(older && lacking.Count == 1 ? " " + plugin.LeaderVersion : "")}.";
        if (!plugin.Installable) { return new CardState(false, reason + $" Your {plugin.Name} is not the approved version.", Array.Empty<ulong>(), false); }
        var dev = lacking.Where(m => Held(m) is { Dev: true }).ToList();
        if (dev.Count > 0) { reason += $" {Names(dev)} {(dev.Count == 1 ? "has" : "have")} a developer copy of {plugin.Name}."; }
        return new CardState(false, reason, lacking.Except(dev).Select(m => m.Steam).ToList(), false);
    }

    private static bool Newer(string version, string than) =>
        SemVer.TryParse(version, out var a) && SemVer.TryParse(than, out var b) && a > b;

    private static CardState No(string reason) => new(false, reason, Array.Empty<ulong>(), false);

    private static string Players(int count) => count == 1 ? "1 player" : $"{count} players";

    private static string Are(IReadOnlyCollection<LobbyMember> members) => members.Count == 1 ? "is" : "are";

    private static string Needs(IReadOnlyCollection<LobbyMember> members) => members.Count == 1 ? "needs" : "need";

    /// <summary>"Ann", "Ann and Bob", "Ann, Bob and Cid".</summary>
    public static string Names(IEnumerable<LobbyMember> members)
    {
        var names = members.Select(m => m.Name).ToList();
        return names.Count <= 1 ? string.Concat(names) : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[names.Count - 1];
    }
}
