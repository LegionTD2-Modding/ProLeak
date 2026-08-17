using System;
using System.Collections.Generic;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// One object's own mesh out of a scene's static batch: the batch draws every static object from
/// one combined mesh, each object's triangles one sub-mesh of it. The vertices the triangles use,
/// in their first order, and the triangles renumbered over them.
/// </summary>
public static class SubMesh
{
    /// <summary>The combined mesh's vertices that <paramref name="triangles"/> uses, and the triangles over those alone.</summary>
    public static (int[] Vertices, int[] Triangles) Of(IReadOnlyList<int> triangles)
    {
        if (triangles is null) { throw new ArgumentNullException(nameof(triangles)); }
        var index = new Dictionary<int, int>();
        var used = new List<int>();
        var renumbered = new int[triangles.Count];
        for (var i = 0; i < triangles.Count; i++)
        {
            if (!index.TryGetValue(triangles[i], out var n))
            {
                n = used.Count;
                index[triangles[i]] = n;
                used.Add(triangles[i]);
            }
            renumbered[i] = n;
        }
        return (used.ToArray(), renumbered);
    }
}
