namespace ProLeak.Core.GameAssets;

/// <summary>
/// Which units a lane's shader is fed: those the game draws. A unit the game hides (one in the
/// fog, a tower under the fighter it turned into) or one dead and waiting to go would leave
/// ripples and heat where nothing shows.
/// </summary>
public static class LaneUnits
{
    public static bool Fed(bool hidden, bool dead, bool shown) => shown && !hidden && !dead;
}
