using System.Collections.Generic;

namespace ProLeak.Core.World;

/// <summary>
/// Which pane draws something floating over the map, so the panes that can each see it draw it
/// once: the nearest camera among those that have it in view, the first of equals; none when no
/// pane sees it. The game's stream view picks between its two halves the same way
/// (StreamLifebarOverlaySync.OwnsEmote).
/// </summary>
public static class PaneOwner
{
    /// <summary>The owning pane's index in <paramref name="panes"/>, or -1.</summary>
    public static int Of(IReadOnlyList<(bool InView, float SquaredDistance)> panes)
    {
        var owner = -1;
        for (var i = 0; i < panes.Count; i++)
        {
            if (!panes[i].InView) { continue; }
            if (owner < 0 || panes[i].SquaredDistance < panes[owner].SquaredDistance) { owner = i; }
        }
        return owner;
    }
}
