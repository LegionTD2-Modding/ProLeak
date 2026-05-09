namespace ProLeak.Core.Ui;

/// <summary>
/// The game's hints for its own player that a spectator does not see: the pointers it floats over
/// the units an ability of the selected fighter would take (its Gaia Shield, Mindwarp, Devotion and
/// Dominion helpers).
/// </summary>
public static class SpectatorHints
{
    /// <summary>Whether the game floats its pointers over the units a selected fighter's ability would take.</summary>
    public static bool ShowsPointers(bool spectator) => !spectator;
}
