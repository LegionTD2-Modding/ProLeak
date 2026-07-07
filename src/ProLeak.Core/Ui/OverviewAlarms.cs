namespace ProLeak.Core.Ui;

/// <summary>
/// The game's alarm when a king is under attack (its KingTakesDamage full-screen effect: a
/// chromatic aberration on the main camera and smoke at the screen's corners) is made for one
/// view of the screen. A spectator in the overview, whose screen holds several panes, never gets
/// it: there it would cloud the panes for as long as a side's wave walks.
/// </summary>
public static class OverviewAlarms
{
    public const string KingUnderAttack = "KingTakesDamage";

    /// <summary>Whether the game's full-screen effect <paramref name="effect"/> may go on (<paramref name="enabled"/>); turning one off always may.</summary>
    public static bool Allowed(string effect, bool enabled, bool spectatorOverview) =>
        !enabled || !spectatorOverview || effect != KingUnderAttack;
}
