namespace ProLeak.Game.LocalServer;

/// <summary>
/// The flags a unit is created with, as the engine sets them (UnitProperties.RestoreDefaults):
/// its type's flags, a building a ghost too (its collider off).
/// </summary>
public static class CreatedFlags
{
    /// <summary>TargetFilter.Building.</summary>
    public const long Building = 0x100;
    /// <summary>TargetFilter.Ghost.</summary>
    public const long Ghost = 0x400000;

    public static long Of(long named) => (named & Building) != 0 ? named | Ghost : named;
}
