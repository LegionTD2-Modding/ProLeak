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

    /// <summary>
    /// Whether the floating damage, healing and gold texts the game draws over the map through its
    /// HUD camera move to the layer each pane draws for itself: whenever the screen is split, by
    /// the overview or a plugin. The HUD camera draws the whole screen as the first pane's view,
    /// which puts them in the wrong place, over the other panes too.
    /// </summary>
    public static bool FloatsOverPanes(bool overview, int panes) => overview || panes > 1;

    /// <summary>
    /// Whether the range circles and auras the HUD camera draws (a selected unit's, and the one
    /// round a fighter being placed) move to that layer too: in any split, as the texts do.
    /// </summary>
    public static bool CirclesOverPanes(bool overview, int panes) => FloatsOverPanes(overview, panes);

    // The game's views that mean its game is over or not begun (HudApi.LoadView); any other view
    // (the options, the codex, the store, a profile) opens over the game, which goes on.
    private static readonly HashSet<string> OutOfGame = new(System.StringComparer.Ordinal)
    {
        "launcher", "postgame", "loading", "gateway", "pregame", "loggingin", "modevoting", "custom", "campaign", "tutorial",
    };

    /// <summary>
    /// Whether a camera change a plugin made is undone now: once the game it was made in has been
    /// on screen (<paramref name="shown"/>) and is left. A change made while the game still loads
    /// waits for the game.
    /// </summary>
    public static bool UndoCamera(bool shown, string? view) => shown && !SplitHolds(view);

    /// <summary>Whether a split screen lasts with the game's view <paramref name="view"/>: until the game is left.</summary>
    public static bool SplitHolds(string? view) => !string.IsNullOrEmpty(view) && !OutOfGame.Contains(view!);

    /// <summary>
    /// Whether the game camera moves to the pane the mouse is over: only with no mouse button held,
    /// so a drag (the camera's own, a box selection) stays with the pane it started in; the move
    /// comes once the button is let go.
    /// </summary>
    public static bool Follows(bool overAnotherPane, bool buttonHeld) => overAnotherPane && !buttonHeld;
}
