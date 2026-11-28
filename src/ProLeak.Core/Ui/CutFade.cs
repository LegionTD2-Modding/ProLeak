using System.Collections.Generic;
using ProLeak.Core.World;

namespace ProLeak.Core.Ui;

/// <summary>
/// The part of the screen an overview cut fades over: around every pane whose picture changes.
/// A pane cutting to its king or back fades over its side's half, as the game's stream camera
/// fades it (<see cref="KingCut.FadeArea"/>); a pane that only looks elsewhere (a pair moving to
/// the middle it builds in together) fades over itself.
/// </summary>
public static class CutFade
{
    /// <summary>
    /// From each changing pane, its side (<c>West</c>), whether it cuts to its king or back
    /// (<c>King</c>) and its area: the area to fade over, or null when no pane changes.
    /// </summary>
    public static ScreenArea? Area(IEnumerable<(bool West, bool King, ScreenArea Pane)> changed)
    {
        ScreenArea? around = null;
        foreach (var (west, king, pane) in changed)
        {
            var area = king ? KingCut.FadeArea(west, !west)!.Value : pane;
            around = around is { } before ? ScreenArea.Around(before, area) : area;
        }
        return around;
    }
}
