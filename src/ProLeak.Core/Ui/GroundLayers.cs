namespace ProLeak.Core.Ui;

/// <summary>Where a ground item draws among the scene's own things.</summary>
public enum GroundLayer
{
    /// <summary>On the ground under every effect (depth tested, drawn before anything transparent).</summary>
    Ground,
    /// <summary>Over everything (no depth test, drawn last): the night among it.</summary>
    Top,
    /// <summary>Under the units (depth tested), drawn after the night: the name cards and the marks beside them.</summary>
    OverNight,
    /// <summary>In the floating layer, which each life bar camera draws over its view.</summary>
    Floating,
    /// <summary>Over the life bars (in their layer, no depth test, drawn last).</summary>
    OverBars,
}

/// <summary>
/// The layer each kind of ground item draws in (GroundArt), and each layer's draw order (Unity's
/// render queue) and depth test. The name cards and the marks beside them draw after the night,
/// over it, so the night needs no hole around them: the ground under them stays as dark as
/// around them.
/// </summary>
public static class GroundLayers
{
    // Past the opaque ground and units, before any transparent queue (2501 and up).
    private const int BeforeTransparent = 2460;
    private const int Transparent = 3000;
    private const int OverEverything = 4000;

    /// <summary>
    /// The layer of an item of <paramref name="kind"/>; with <paramref name="ground"/>, a fighter's
    /// icon lies under the units, as the name cards do.
    /// </summary>
    public static GroundLayer Of(string kind, bool ground = false) => kind switch
    {
        "fighter" when ground => GroundLayer.OverNight,
        "card" or "chevrons" or "swords" or "line" => GroundLayer.OverNight,
        "tint" or "lit" => GroundLayer.Ground,
        "fighter" or "sends" => GroundLayer.Floating,
        "leak" => GroundLayer.OverBars,
        _ => GroundLayer.Top,
    };

    /// <summary>The layer's render queue: a higher one draws later, over a lower one.</summary>
    public static int Queue(GroundLayer layer) => layer switch
    {
        GroundLayer.Ground => BeforeTransparent,
        GroundLayer.Top or GroundLayer.OverBars => OverEverything,
        GroundLayer.OverNight => OverEverything + 1,
        _ => Transparent,
    };

    /// <summary>Whether the layer's items hide behind what stands nearer the camera.</summary>
    public static bool DepthTested(GroundLayer layer) => layer != GroundLayer.Top && layer != GroundLayer.OverBars;
}
