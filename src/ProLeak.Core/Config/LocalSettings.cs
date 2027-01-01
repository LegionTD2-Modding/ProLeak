using System;
using System.Collections.Generic;

namespace ProLeak.Core.Config;

/// <summary>
/// What a local game starts with: the game Elo (none: no Elo rule applies), the map (none: the
/// one its lanes call for), what the server picks for a player still choosing (none: nothing) and when,
/// and the players a side (none: the player alone).
/// </summary>
public sealed class LocalSettings
{
    public LocalSettings(int? gameElo, string? map, string? autoPick, int autoPickSeconds, int? teams = null, bool sandbox = false, string? specialMode = null,
        bool goldRush = false, bool incomeAndChill = false, string? botAutoPick = null, bool maphackShowsKing = false, bool showAllReady = false, bool seasonal = false,
        IReadOnlyList<string>? arcadeModes = null, IReadOnlyList<string>? experimental = null, int? seed = null)
    {
        Experimental = experimental ?? Array.Empty<string>();
        Seed = seed;
        ArcadeModes = arcadeModes ?? Array.Empty<string>();
        Seasonal = seasonal;
        MaphackShowsKing = maphackShowsKing;
        ShowAllReady = showAllReady;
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
    /// <summary>The arcade modes it plays (<c>x2</c>, <c>fog</c>...); none by default.</summary>
    public IReadOnlyList<string> ArcadeModes { get; }
    /// <summary>The game's Gold Rush event plays, on either map.</summary>
    public bool GoldRush { get; }
    /// <summary>The classic rotation's Income and Chill mode plays.</summary>
    public bool IncomeAndChill { get; }
    /// <summary>The experimental features it plays with (<c>random_spawns</c>, <c>shared_luck</c>); none by default.</summary>
    public IReadOnlyList<string> Experimental { get; }
    /// <summary>The seed it starts from; none, one of its own.</summary>
    public int? Seed { get; }
    /// <summary>Under maphack the enemy king stays in view through the build phases (the game hides it).</summary>
    public bool MaphackShowsKing { get; }
    /// <summary>The last player ready sees the full count before the wave starts (the game leaves it one short).</summary>
    public bool ShowAllReady { get; }
    /// <summary>The map's seasonal decorations show as the player's video option allows (the game shows them).</summary>
    public bool Seasonal { get; }
}
