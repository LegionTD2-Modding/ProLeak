namespace ProLeak.Core.Config;

/// <summary>
/// What a local game starts with: the game Elo (none: no Elo rule applies), the map (none: the
/// one its lanes call for), what the server picks for a player still choosing (none: nothing) and when,
/// and the players a side (none: the player alone).
/// </summary>
public sealed class LocalSettings
{
    public LocalSettings(int? gameElo, string? map, string? autoPick, int autoPickSeconds, int? teams = null, bool sandbox = false, string? specialMode = null,
        bool goldRush = false, bool incomeAndChill = false, string? botAutoPick = null)
    {
        BotAutoPick = botAutoPick;
        IncomeAndChill = incomeAndChill;
        GoldRush = goldRush;
        SpecialMode = specialMode;
        Teams = teams;
        Sandbox = sandbox;
        GameElo = gameElo;
        Map = map;
        AutoPick = autoPick;
        AutoPickSeconds = autoPickSeconds;
    }

    public int? GameElo { get; }
    public string? Map { get; }
    public string? AutoPick { get; }
    public int AutoPickSeconds { get; }
    /// <summary>What every bot picks; none, the Mastermind with a playstyle at random.</summary>
    public string? BotAutoPick { get; }
    /// <summary>Players a side, 1 to 4: the player and idle lanes; none, the player alone.</summary>
    public int? Teams { get; }
    /// <summary>The game plays as the game's sandbox.</summary>
    public bool Sandbox { get; }
    /// <summary>The classic special mode it plays (<c>giga_mercs</c>, <c>superhero</c>...); none, the plain rules.</summary>
    public string? SpecialMode { get; }
    /// <summary>The game's Gold Rush event plays (not on the 2v2 map).</summary>
    public bool GoldRush { get; }
    /// <summary>The classic rotation's Income and Chill mode plays.</summary>
    public bool IncomeAndChill { get; }
}
