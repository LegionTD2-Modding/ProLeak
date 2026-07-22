namespace ProLeak.Core.Ui;

/// <summary>
/// A picture drawn faint made solid: its alpha scaled so the most opaque pixel is fully opaque,
/// the shape's soft edges kept in proportion. The game's white crossed swords top out at about a
/// third of full alpha (its HUD lays them over a dark plate).
/// </summary>
public static class AlphaStretch
{
    /// <summary>Scales the alpha of every pixel of <paramref name="rgba"/> (4 bytes a pixel) in place.</summary>
    public static void Solid(byte[] rgba)
    {
        var most = 0;
        for (var i = 3; i < rgba.Length; i += 4) { most = most < rgba[i] ? rgba[i] : most; }
        if (most == 0 || most == 255) { return; }
        for (var i = 3; i < rgba.Length; i += 4) { rgba[i] = System.Convert.ToByte(rgba[i] * 255 / most); }
    }
}
