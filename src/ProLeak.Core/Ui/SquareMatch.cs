using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>The unit standing on a fighter's square of a lane (map units from the lane's bottom-left corner).</summary>
public static class SquareMatch
{
    // A fighter's place is the centre of its two by two cells: one standing nearer than half a
    // cell each way stands on the same square.
    private const float Slack = 0.5f;

    /// <summary>The unit of <paramref name="standing"/> on the square at (<paramref name="x"/>, <paramref name="z"/>), or -1.</summary>
    public static short On(float x, float z, IEnumerable<(float X, float Z, short Unit)> standing)
    {
        foreach (var (sx, sz, unit) in standing)
        {
            if (System.Math.Abs(sx - x) < Slack && System.Math.Abs(sz - z) < Slack) { return unit; }
        }
        return -1;
    }
}
