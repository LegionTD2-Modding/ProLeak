namespace ProLeak.Core.GameAssets;

/// <summary>
/// Which units a lane's shader is fed: those the game draws. A unit the game hides (one in the
/// fog, a tower under the fighter it turned into) or one dead and waiting to go would leave
/// ripples and heat where nothing shows.
/// </summary>
public static class LaneUnits
{
    public static bool Fed(bool hidden, bool dead, bool shown) => shown && !hidden && !dead;

    /// <summary>The draw order of a lane shader's layer: right after the lane's own decal.</summary>
    public static int LayerQueue(int decalQueue) => decalQueue + 1;

    /// <summary>A build grid plane's draw order, moved after the shader's layer when it came before.</summary>
    public static int GridQueue(int gridQueue, int layerQueue) => gridQueue <= layerQueue ? layerQueue + 1 : gridQueue;
}
