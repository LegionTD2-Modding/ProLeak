namespace ProLeak.Core.Lobby;

/// <summary>
/// The seats a mode's lanes give players on each team: human lanes (each needs a player) and open
/// lanes (a player's or else a bot's).
/// </summary>
public sealed class ModeSeats
{
    public ModeSeats(int redHuman, int redOpen, int blueHuman, int blueOpen)
    {
        RedHuman = redHuman;
        RedOpen = redOpen;
        BlueHuman = blueHuman;
        BlueOpen = blueOpen;
    }

    public int RedHuman { get; }
    public int RedOpen { get; }
    public int BlueHuman { get; }
    public int BlueOpen { get; }

    /// <summary>The fewest players the mode plays with: one per human lane, at least one.</summary>
    public int Min => System.Math.Max(1, RedHuman + BlueHuman);

    /// <summary>The most players the mode seats.</summary>
    public int Max => RedHuman + RedOpen + BlueHuman + BlueOpen;

    public int Seats(Team team) => team == Team.Red ? RedHuman + RedOpen : team == Team.Blue ? BlueHuman + BlueOpen : Max;
    public int Humans(Team team) => team == Team.Red ? RedHuman : team == Team.Blue ? BlueHuman : RedHuman + BlueHuman;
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
