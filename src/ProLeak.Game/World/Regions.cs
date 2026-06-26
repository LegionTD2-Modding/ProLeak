using aag.Natives.Api;

namespace ProLeak.Game.World;

/// <summary>The map's named regions (<c>Lane1</c>, <c>Spawn1</c>, ...), as the game keeps them. Main thread.</summary>
internal static class Regions
{
    /// <summary>
    /// The region's rectangle as JSON (<c>[left, bottom, right, top]</c> in map units), or
    /// <c>null</c> when the map has no region of that name or the game has not started.
    /// </summary>
    public static string Json(string name, bool started)
    {
        if (!started || !SquareApi.RegionExists(name)) { return "null"; }
        var a = SquareApi.GetRegion(name).Area;
        return ProLeak.Core.Text.Json.Write(new[] { a.BottomLeft.x, a.BottomLeft.z, a.TopRight.x, a.TopRight.z });
    }
}
