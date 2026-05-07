namespace ProLeak.Core.Ui;

/// <summary>
/// The versus screen at a game's start (the players' cards, with its sound): a spectator sees it in
/// the standard view, and the overview skips it.
/// </summary>
public static class OverviewVersus
{
    /// <summary>Whether the game shows its versus screen and plays its sound.</summary>
    public static bool Shows(bool overviewShown, bool spectator) => !(overviewShown && spectator);
}
