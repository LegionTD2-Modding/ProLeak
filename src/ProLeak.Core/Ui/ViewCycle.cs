namespace ProLeak.Core.Ui;

/// <summary>
/// The views Space steps through while a game is watched: the standard view, the overview, the
/// overview looking straight down (orthographic), then the standard view again, which never looks
/// straight down. A game watched starts in the overview.
/// </summary>
public static class ViewCycle
{
    /// <summary>The view a game watched starts in: the overview, with the game's perspective.</summary>
    public static (bool Overview, bool TopDown) Start => (true, false);

    /// <summary>The standard view, as a click on a player's line asks for it: never straight down.</summary>
    public static (bool Overview, bool TopDown) Standard => (false, false);

    /// <summary>The view after the one shown now (<paramref name="overview"/>, <paramref name="topDown"/>).</summary>
    public static (bool Overview, bool TopDown) Next(bool overview, bool topDown) =>
        !overview ? (true, false) : !topDown ? (true, true) : (false, false);
}
