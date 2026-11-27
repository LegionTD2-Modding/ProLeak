using System.Collections.Generic;
using ProLeak.Core.World;

namespace ProLeak.Core.Ui;

/// <summary>
/// When one side's pane of the overview (a pair of lanes on the 4v4 map, a team on the 2v2 map)
/// cuts to its king during a fight, as the game's stream camera decides it. Once every playing
/// player of the side has a leak result for the wave, the side cuts at once, or
/// <see cref="OverviewPhase.AfterLeak"/> seconds later when the last result to come in was a leak.
/// A side already finished when the overview starts cuts at once. The results seen stay until
/// <see cref="Reset"/> (a build phase, a new wave, stale results forgotten).
/// </summary>
public sealed class KingCut
{
    private readonly HashSet<ushort> _known = new();
    private float? _at;
    private bool _cut;

    public void Reset()
    {
        _known.Clear();
        _at = null;
        _cut = false;
    }

    /// <summary>
    /// At <paramref name="now"/> (seconds), from each playing player of the side with its leak for
    /// the wave (null while it has none), in the game's player order: whether the side shows its
    /// king. <paramref name="starting"/>: the overview lays itself out for the first time.
    /// </summary>
    public bool Shows(IEnumerable<(ushort Player, float? Leaked)> players, float now, bool starting)
    {
        var any = false;
        var all = true;
        var lastLeaked = false;
        foreach (var (player, leaked) in players)
        {
            any = true;
            if (leaked is { } percent && _known.Add(player)) { lastLeaked = percent > 0f; }
            all &= _known.Contains(player);
        }
        if (!any || !all) { return false; }
        _at ??= now + OverviewPhase.CutAfter(lastLeaked, starting);
        _cut |= now >= _at;
        return _cut;
    }

    /// <summary>Whether the side finished and its wait ended by <paramref name="now"/>, yet it has not cut.</summary>
    public bool Due(float now) => !_cut && _at is { } at && now >= at;

    /// <summary>
    /// The part of the screen a cut fades over, as the stream camera fades it: the half of the side
    /// that changed (west on the left, east on the right), the whole screen for both, null for neither.
    /// </summary>
    public static ScreenArea? FadeArea(bool westChanged, bool eastChanged) => (westChanged, eastChanged) switch
    {
        (true, true) => ScreenArea.Full,
        (true, false) => new ScreenArea(0f, 0f, 0.5f, 1f),
        (false, true) => new ScreenArea(0.5f, 0f, 0.5f, 1f),
        _ => null,
    };
}
