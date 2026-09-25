using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// Which units a lane's shader is fed: those the game draws. A unit the game hides (one in the
/// fog, a tower under the fighter it turned into), one dead and waiting to go, or one the map
/// draws too small to see (a player's builder, which stands in the middle of the lane) would leave
/// ripples and heat where nothing shows.
/// </summary>
public static class LaneUnits
{
    /// <summary>
    /// The least model scale (the map's <c>modelscale</c>) of a unit the game shows. The map
    /// draws the units that must exist but never show, such as builders and barracks, at 0.01;
    /// the smallest unit it shows, a Pack Rat Nest, is at 0.08.
    /// </summary>
    public const float ShownScale = 0.05f;
    /// <summary>
    /// The texture properties a lane's decal keeps its skin in, by the materials the game uses: a
    /// standard one's <c>_MainTex</c>, or the game's own decal shader's <c>_TextureSample0</c>.
    /// </summary>
    public static readonly IReadOnlyList<string> SkinProperties = new[] { "_MainTex", "_DecalTex", "_TextureSample0" };

    /// <summary>
    /// The lane's own skin (a shader's <c>_Floor</c>), from the textures its decal held in each of
    /// <see cref="SkinProperties"/> it has: the first one set. Null when none is.
    /// </summary>
    public static T? Floor<T>(IReadOnlyDictionary<string, T?> originals) where T : class =>
        SkinProperties.Select(p => originals.TryGetValue(p, out var t) ? t : null).FirstOrDefault(t => t != null);

    public static bool Fed(bool hidden, bool dead, bool shown, float modelScale) => shown && !hidden && !dead && modelScale >= ShownScale;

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

/// <summary>
/// Where a world point lies for a lane shader drawn on the lane itself (<c>_LaneFromWorld</c>): its
/// place on the lane's texture (u, v) and its height over the lane, in map units, the plane's
/// normal turned to the sky. A ray from the camera through the lane crosses the planes u, v and
/// height of a constant value there as it does in the world, so a shader finds a hole's walls
/// and floor in these coordinates.
/// </summary>
public static class LaneSpace
{
    /// <summary>
    /// The map as a 4x4 matrix, row by row: <paramref name="uv"/> with the world-to-plane maps
    /// <paramref name="a"/> and <paramref name="b"/> (see <see cref="PlaneUv.Of"/>), and the plane
    /// through <paramref name="origin"/> with <paramref name="normal"/>. Null when the normal has
    /// no length.
    /// </summary>
    public static float[]? FromWorld(PlaneUv uv, IReadOnlyList<float> a, IReadOnlyList<float> b, (float X, float Y, float Z) normal, (float X, float Y, float Z) origin)
    {
        var length = Math.Sqrt(normal.X * normal.X + normal.Y * normal.Y + normal.Z * normal.Z);
        if (length < 1e-9 || double.IsNaN(length)) { return null; }
        var sky = normal.Y < 0f ? -1.0 : 1.0;
        double nx = sky * normal.X / length, ny = sky * normal.Y / length, nz = sky * normal.Z / length;
        var (u, v) = uv.Of(a, b);
        var h = new[]
        {
            Convert.ToSingle(nx), Convert.ToSingle(ny), Convert.ToSingle(nz),
            Convert.ToSingle(-(nx * origin.X + ny * origin.Y + nz * origin.Z)),
        };
        return u.Concat(v).Concat(h).Concat(new[] { 0f, 0f, 0f, 1f }).ToArray();
    }
}
