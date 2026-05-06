using System;

namespace ProLeak.Core.Ui;

/// <summary>
/// Two chevrons one above the other, pointing down, as the game's mercenary send marks draw them:
/// a square picture's opacity, to be drawn in a player's colour.
/// </summary>
public static class Chevrons
{
    // In fractions of the side, from the top: where each chevron's arms start, how far its tip
    // falls below them, how thick it is, and how far its arms reach from the middle.
    private static readonly double[] Tops = { 0.10, 0.42 };
    private const double Fall = 0.30;
    private const double Thick = 0.16;
    private const double Reach = 0.40;
    // Each pixel's opacity is the share of these many samples per side inside a chevron.
    private const int Samples = 4;

    /// <summary>The opacity of each pixel of a <paramref name="side"/> by <paramref name="side"/> picture, row by row from the top.</summary>
    public static byte[] Mask(int side)
    {
        var mask = new byte[side * side];
        for (var y = 0; y < side; y++)
        {
            for (var x = 0; x < side; x++)
            {
                var inside = 0;
                for (var sy = 0; sy < Samples; sy++)
                {
                    for (var sx = 0; sx < Samples; sx++)
                    {
                        if (Inside((x + (sx + 0.5) / Samples) / side, (y + (sy + 0.5) / Samples) / side)) { inside++; }
                    }
                }
                mask[y * side + x] = Convert.ToByte(255 * inside / (Samples * Samples));
            }
        }
        return mask;
    }

    private static bool Inside(double x, double y)
    {
        var off = Math.Abs(x - 0.5);
        if (off > Reach) { return false; }
        foreach (var top in Tops)
        {
            var arm = top + Fall * (1 - off / Reach);
            if (y >= arm && y <= arm + Thick) { return true; }
        }
        return false;
    }
}
