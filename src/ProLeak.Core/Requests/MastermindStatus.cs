namespace ProLeak.Core.Requests;

/// <summary>
/// What the HUD does with the status it gives each playstyle of the playstyle window: 0
/// selectable, 1 locked, 2 unavailable, 3 shuffling, 4 glowing, 5 and 6 banned by the mode, 7 the
/// special mode's own playstyle (Double Lock-In, Ordered Chaos, Super Fiesta), 8 unreleased and 9
/// highlighted.
/// </summary>
// game-sources client: HudPregame
// game-sources hud: config.js
// events: mastermind.choosing
public static class MastermindStatus
{
    /// <summary>Whether the playstyle window shows the playstyle and takes a click on it.</summary>
    public static bool Clickable(int status) => status is 0 or 4 or 7 or 9;

    /// <summary>Whether the Megamind window offers the playstyle to leave out of its raffle.</summary>
    public static bool Rolls(int status) => Listed(status) && !ModeBanned(status);

    /// <summary>Whether the Megamind window shows the playstyle as banned by the mode, kept with the saved exclusions.</summary>
    public static bool ModeBanned(int status) => status is 5 or 6;

    /// <summary>Whether the Megamind window lists the playstyle at all.</summary>
    public static bool Listed(int status) => status is not (2 or 8);
}
