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
    /// the texture, its side (1 the lane's team, -1 the other), 1 when it flies (0 on the ground)
    /// and the value the plugin gave its type (<see cref="ValueOf"/>).
    /// </summary>
    public static (float Radius, float Side, float Flying, float Value) Info(float radius, bool lanesTeam, bool flying, float value) =>
        (Math.Abs(radius), lanesTeam ? 1f : -1f, flying ? 1f : 0f, value);

    /// <summary>The value a plugin gave a unit type for its lane shader; 0 for a type it named none for.</summary>
    public static float ValueOf(IReadOnlyDictionary<string, float> values, string type) => values.TryGetValue(type, out var v) ? v : 0f;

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

    /// <summary>The draw order the scene's see-through objects start at (Unity's Transparent queue).</summary>
    public const int SeeThroughQueue = 3000;

    /// <summary>
    /// The draw order of a layer raised <paramref name="lift"/> over its lane: after the scene's solid
    /// models, so that it hides what of them stands lower than it; a layer on the lane keeps its own.
    /// </summary>
    public static int RaisedQueue(int layerQueue, float lift) => lift > 0f ? Math.Max(layerQueue, SeeThroughQueue) : layerQueue;

    /// <summary>A build grid plane's draw order, moved after the shader's layer when it came before.</summary>
    public static int GridQueue(int gridQueue, int layerQueue) => gridQueue <= layerQueue ? layerQueue + 1 : gridQueue;
}

/// <summary>
/// The units a lane's shader hears fell (<c>_Fallen</c>): one the game marks dead while it still
/// stands on the lane, for <see cref="Seconds"/> from the first frame it shows dead, at most
/// <see cref="Most"/> at a time.
/// </summary>
public sealed class LaneFallen
{
    /// <summary>The most fallen units a material reads.</summary>
    public const int Most = 16;
    /// <summary>How long a shader hears of a fall.</summary>
    public const float Seconds = 2f;

    private readonly Dictionary<short, float> _fell = new();

    /// <summary>
    /// A unit seen this frame (<paramref name="now"/> in seconds): the seconds since it fell, or
    /// null while it lives and once <see cref="Seconds"/> have passed.
    /// </summary>
    public float? Seen(short unit, bool dead, float now)
    {
        if (!dead)
        {
            _fell.Remove(unit);
            return null;
        }
        if (!_fell.TryGetValue(unit, out var at)) { _fell[unit] = at = now; }
        var since = now - at;
        return since <= Seconds ? since : null;
    }

    /// <summary>Forgets the units not seen this frame: gone, their ids free for the next ones.</summary>
    public void Keep(ICollection<short> seen)
    {
        foreach (var gone in _fell.Keys.Where(k => !seen.Contains(k)).ToList()) { _fell.Remove(gone); }
    }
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

/// <summary>
/// How fast each unit on a lane moves on its texture, from where it stood the frame before. A unit
/// seen dead forgets where it stood, so the next unit the game gives its id starts still rather
/// than seeming to jump across the lane from the place the other one fell.
/// </summary>
public sealed class LaneMoves
{
    private readonly Dictionary<short, (float U, float V)> _last = new();

    /// <summary>A live unit at (u, v) this frame, <paramref name="seconds"/> after the last: its speed (du/dt, dv/dt).</summary>
    public (float U, float V) Seen(short unit, float u, float v, float seconds)
    {
        var speed = _last.TryGetValue(unit, out var before) ? ((u - before.U) / seconds, (v - before.V) / seconds) : (0f, 0f);
        _last[unit] = (u, v);
        return speed;
    }

    /// <summary>A unit seen dead this frame.</summary>
    public void Fell(short unit) => _last.Remove(unit);

    /// <summary>Forgets the units not seen this frame.</summary>
    public void Keep(ICollection<short> seen)
    {
        foreach (var gone in _last.Keys.Where(k => !seen.Contains(k)).ToList()) { _last.Remove(gone); }
    }

    /// <summary>Forgets every unit.</summary>
    public void Clear() => _last.Clear();
}
