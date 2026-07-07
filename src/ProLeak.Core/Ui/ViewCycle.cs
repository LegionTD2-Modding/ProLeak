namespace ProLeak.Core.Ui;

/// <summary>
/// The views Space steps through while a game is watched: the standard view, the overview, the
/// overview looking straight down (orthographic), then the standard view again, which never looks
/// straight down. A game watched starts in the overview.
/// </summary>
public static class ViewCycle
{
    /// <summary>The view after the one shown now (<paramref name="overview"/>, <paramref name="topDown"/>).</summary>
    public static (bool Overview, bool TopDown) Next(bool overview, bool topDown) =>
        !overview ? (true, false) : !topDown ? (true, true) : (false, false);
}
