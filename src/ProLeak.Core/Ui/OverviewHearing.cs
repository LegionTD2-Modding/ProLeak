namespace ProLeak.Core.Ui;

/// <summary>
/// What a spectator hears in the overview: the game's stream view doubles how far world sounds
/// carry (its camera stands high) and plays them quieter. The overview, which raises the camera
/// the same way without the stream view, hears the same.
/// </summary>
public static class OverviewHearing
{
    /// <summary>How far a world sound carries, in map units (36 outside the stream view).</summary>
    public const float Range = 72f;

    /// <summary>The factor on each world sound's volume on the 2v2 map.</summary>
    public const float Volume = 0.7f;

    /// <summary>
    /// The factor on each world sound's volume: on the 4v4 map, whose overview shows four panes of
    /// fighting at once, half the 2v2 map's.
    /// </summary>
    public static float VolumeFor(bool twoVsTwo) => twoVsTwo ? Volume : Volume / 2f;

    /// <summary>
    /// Whether the overview's hearing applies: the overview is shown to a spectator, and the
    /// game's own stream view (which applies it itself) is off.
    /// </summary>
    public static bool Applies(bool overviewShown, bool streamApi, bool spectator) => overviewShown && !streamApi && spectator;
}
