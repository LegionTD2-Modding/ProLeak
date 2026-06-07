using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// Which units a lane's shader is fed: those the game draws. A unit the game hides (one in the
/// fog, a tower under the fighter it turned into) or one dead and waiting to go would leave
/// ripples and heat where nothing shows.
/// </summary>
public static class LaneUnits
{
    public static bool Fed(bool hidden, bool dead, bool shown) => shown && !hidden && !dead;

    /// <summary>
    /// What a shader reads of a unit besides its place (<c>_UnitsInfo</c>): its footprint radius on
    /// the texture, its side (1 the lane's team, -1 the other) and 1 when it flies (0 on the ground).
    /// </summary>
    public static (float Radius, float Side, float Flying) Info(float radius, bool lanesTeam, bool flying) =>
        (Math.Abs(radius), lanesTeam ? 1f : -1f, flying ? 1f : 0f);

    /// <summary>
    /// The texture area the lane's build grid covers (<c>_Grid</c>: least u and v, then most), from
    /// the grid's corners on the texture; the whole texture when there are none.
    /// </summary>
    public static (float U0, float V0, float U1, float V1) Grid(IReadOnlyCollection<(float U, float V)> corners) =>
        corners.Count == 0
            ? (0f, 0f, 1f, 1f)
            : (corners.Min(c => c.U), corners.Min(c => c.V), corners.Max(c => c.U), corners.Max(c => c.V));

    /// <summary>The draw order of a lane shader's layer: right after the lane's own decal.</summary>
    public static int LayerQueue(int decalQueue) => decalQueue + 1;

    /// <summary>A build grid plane's draw order, moved after the shader's layer when it came before.</summary>
    public static int GridQueue(int gridQueue, int layerQueue) => gridQueue <= layerQueue ? layerQueue + 1 : gridQueue;
}
