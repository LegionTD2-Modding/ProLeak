namespace ProLeak.Core.GameAssets;

/// <summary>Where a lane shader's layer takes the mesh of the lane's decal from.</summary>
public enum DecalMeshSource
{
    /// <summary>The decal's own mesh, as its renderer draws it.</summary>
    Shared,

    /// <summary>The decal's sub-mesh, copied out of the scene's combined mesh (<see cref="SubMesh"/>).</summary>
    SubMesh,

    /// <summary>
    /// Unity's built-in plane, which every lane decal of the maps is: a combined mesh baked into
    /// the game's build cannot be read back.
    /// </summary>
    Plane,
}

/// <summary>Which mesh a lane shader's layer copies the decal with.</summary>
public static class DecalMesh
{
    /// <summary>
    /// A decal drawn by a static batch is copied from its sub-mesh of the combined mesh when that
    /// mesh can be read (a batch made as the scene loads), else drawn as the built-in plane.
    /// </summary>
    public static DecalMeshSource Source(bool batched, bool readable, int subMeshIndex, int subMeshCount) =>
        !batched ? DecalMeshSource.Shared
        : readable && subMeshIndex >= 0 && subMeshIndex < subMeshCount ? DecalMeshSource.SubMesh
        : DecalMeshSource.Plane;
}
