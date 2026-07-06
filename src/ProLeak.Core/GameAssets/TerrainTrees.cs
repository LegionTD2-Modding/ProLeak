using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// The trees, shrubs, ferns and flowers painted on the map's terrain. They have no scene object of
/// their own, so each is listed among the doodads under a path of its own,
/// <c>Terrain/&lt;kind&gt;/&lt;index&gt;</c> (the kind without the game's <c>_LOD</c> ending), and
/// can only be shown or hidden. A hidden tree leaves the terrain's tree list; showing it again puts
/// it back where it was.
/// </summary>
public sealed class TerrainTrees
{
    public const string Prefix = "Terrain/";
    private const string LodEnding = "_LOD";

    private readonly List<(string Path, float X, float Y, float Z, float Turn)> _trees = new();
    private readonly Dictionary<string, int> _byPath = new(StringComparer.Ordinal);
    private readonly HashSet<int> _hidden = new();

    /// <summary>Whether <paramref name="path"/> names a terrain tree (listed or not).</summary>
    public static bool IsTree(string path) => path.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>A newly loaded map's trees, in the terrain's order: each one's kind, map point and turn in degrees. Every tree shows.</summary>
    public void Reset(IEnumerable<(string Kind, float X, float Y, float Z, float Turn)> trees)
    {
        _trees.Clear();
        _byPath.Clear();
        _hidden.Clear();
        Written = -1;
        foreach (var (kind, x, y, z, turn) in trees)
        {
            var name = kind.EndsWith(LodEnding, StringComparison.Ordinal) ? kind.Substring(0, kind.Length - LodEnding.Length) : kind;
            var path = Prefix + name + "/" + _trees.Count.ToString(CultureInfo.InvariantCulture);
            _byPath[path] = _trees.Count;
            _trees.Add((path, x, y, z, turn));
        }
    }

    public int Count => _trees.Count;

    /// <summary>Whether any tree is hidden now.</summary>
    public bool AnyHidden => _hidden.Count > 0;

    /// <summary>The tree's place in the terrain's list, or null when no tree has that path.</summary>
    public int? IndexOf(string path) => _byPath.TryGetValue(path, out var i) ? i : null;

    public (string Path, float X, float Y, float Z, float Turn) this[int index] => _trees[index];

    public bool Hidden(int index) => _hidden.Contains(index);

    /// <summary>The trees within <paramref name="radius"/> of map point (x, z) on the ground plane; every one for an infinite radius.</summary>
    public IEnumerable<int> Near(double x, double z, double radius)
    {
        var all = double.IsPositiveInfinity(radius);
        var reach = radius * radius;
        for (var i = 0; i < _trees.Count; i++)
        {
            var dx = _trees[i].X - x;
            var dz = _trees[i].Z - z;
            if (all || dx * dx + dz * dz <= reach) { yield return i; }
        }
    }

    /// <summary>Hides or shows the tree at <paramref name="path"/>: whether that changed anything.</summary>
    public bool SetHidden(string path, bool hidden)
    {
        if (IndexOf(path) is not { } i) { return false; }
        return hidden ? _hidden.Add(i) : _hidden.Remove(i);
    }

    /// <summary>The places in the terrain's list of the trees that show, in order.</summary>
    public IReadOnlyList<int> Kept() => Enumerable.Range(0, _trees.Count).Where(i => !_hidden.Contains(i)).ToList();

    /// <summary>The scene the terrain belongs to (its handle).</summary>
    public int Scene { get; set; }

    /// <summary>How many trees the terrain's list holds since the hidden ones left it; -1 while it holds them all.</summary>
    public int Written { get; private set; } = -1;

    /// <summary>The terrain's list now holds <paramref name="count"/> trees, the hidden ones left out.</summary>
    public void Wrote(int count) => Written = count;

    /// <summary>The terrain's list holds every tree again.</summary>
    public void GaveBack() => Written = -1;

    /// <summary>
    /// The terrain's list holds <paramref name="count"/> trees: whether the hidden ones must leave
    /// it again. The game writes its whole list back (as its HUD starts); one it emptied (its Hide
    /// trees option) stays empty.
    /// </summary>
    public bool Rewrite(int count) => Written >= 0 && count != Written && count != 0;

    /// <summary>The scene <paramref name="unloaded"/> went: whether the terrain's list takes every tree back (only for the terrain's own scene).</summary>
    public bool GiveBackOn(int unloaded) => Written >= 0 && unloaded == Scene;
}
