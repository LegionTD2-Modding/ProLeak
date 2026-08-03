namespace ProLeak.Core.Ui;

/// <summary>
/// Whether the overview shows a fight, kept as the game's stream camera keeps it: a "day" HUD or
/// lighting theme starts the fight, and only the next wave number ends it. From wave 21 the
/// players' leak results for the wave fought are stale when its fight starts, so they are
/// forgotten once for that wave. The overview started in the middle of a fight finds the results
/// of the fight it shows.
/// </summary>
public sealed class OverviewPhase
{
    /// <summary>The first wave whose leak results the stream camera forgets when its fight starts.</summary>
    public const int StaleLeaksFrom = 21;

    /// <summary>How long after the last of a pair leaked its pane cuts to the king, in seconds, as the stream camera waits.</summary>
    public const float AfterLeak = 3f;

    private bool _forgotten;

    public bool Battle { get; private set; }

    /// <summary>The overview starts again, in a fight or not: a fight already going has left its stale results behind.</summary>
    public void Reset(bool battle)
    {
        Battle = battle;
        _forgotten = battle;
    }

    /// <summary>The HUD or the lighting changed theme: a fight starting has the stale results to forget.</summary>
    public void Theme(string theme)
    {
        if (theme != "day" || Battle) { return; }
        Battle = true;
        _forgotten = false;
    }

    /// <summary>The wave number changed: a build phase.</summary>
    public void Wave()
    {
        Battle = false;
        _forgotten = false;
    }

    /// <summary>
    /// How long after a pair has finished its pane cuts to the king: a moment after a leak, as the
    /// stream camera waits; at once for a pair already finished when the overview starts
    /// (<paramref name="starting"/>).
    /// </summary>
    public static float CutAfter(bool leaked, bool starting) => leaked && !starting ? AfterLeak : 0f;

    /// <summary>
    /// At a layout of <paramref name="wave"/>: true once per wave, in its fight from wave 21, when
    /// the players' leak results for it are to be forgotten (and the finished teams with them).
    /// </summary>
    public bool ForgetStaleLeaks(int wave)
    {
        if (!Battle || wave < StaleLeaksFrom || _forgotten) { return false; }
        _forgotten = true;
        return true;
    }
}
