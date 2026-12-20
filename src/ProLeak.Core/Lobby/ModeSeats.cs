namespace ProLeak.Core.Lobby;

/// <summary>
/// The seats a mode's lanes give players on each team: human lanes (each needs a player) and open
/// lanes (a player's or else a bot's).
/// </summary>
public sealed class ModeSeats
{
    public ModeSeats(int westHuman, int westOpen, int eastHuman, int eastOpen)
    {
        WestHuman = westHuman;
        WestOpen = westOpen;
        EastHuman = eastHuman;
        EastOpen = eastOpen;
    }

    public int WestHuman { get; }
    public int WestOpen { get; }
    public int EastHuman { get; }
    public int EastOpen { get; }

    /// <summary>The fewest players the mode plays with: one per human lane, at least one.</summary>
    public int Min => System.Math.Max(1, WestHuman + EastHuman);

    /// <summary>The most players the mode seats.</summary>
    public int Max => WestHuman + WestOpen + EastHuman + EastOpen;

    public int Seats(Team team) => team == Team.West ? WestHuman + WestOpen : team == Team.East ? EastHuman + EastOpen : Max;
    public int Humans(Team team) => team == Team.West ? WestHuman : team == Team.East ? EastHuman : WestHuman + EastHuman;
}

/// <summary>
/// The plugin a mode belongs to, as the leader holds it: its id, name, the leader's version,
/// whether that is a developer copy, and the registry's approved version (null when the registry
/// does not list it).
/// </summary>
public sealed class ModePlugin
{
    public ModePlugin(string id, string name, string leaderVersion, bool leaderDev, string? approvedVersion)
    {
        Id = id;
        Name = name;
        LeaderVersion = leaderVersion;
        LeaderDev = leaderDev;
        ApprovedVersion = approvedVersion;
    }

    public string Id { get; }
    public string Name { get; }
    public string LeaderVersion { get; }
    public bool LeaderDev { get; }
    public string? ApprovedVersion { get; }

    /// <summary>The leader holds the registry's approved version, which members can install.</summary>
    public bool Installable => !LeaderDev && ApprovedVersion != null && ApprovedVersion == LeaderVersion;
}
