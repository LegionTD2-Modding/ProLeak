using System;
using System.Collections.Generic;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// Whether a box in the world shows in a camera's view, from the camera's view-projection matrix
/// (Unity's <c>projectionMatrix * worldToCameraMatrix</c>, with clip space as OpenGL has it: x, y
/// and z each between -w and w). A lane shader's display draws only for a lane a camera sees.
/// </summary>
public static class ViewBox
{
    /// <summary>
    /// False when the box (its <paramref name="center"/> and half sizes <paramref name="extents"/>,
    /// grown by <paramref name="margin"/> on every side) lies wholly outside one of the view's six
    /// planes, true otherwise. <paramref name="view"/> holds the matrix row by row. A box the test
    /// cannot rule out (a matrix of another size, or one holding NaN) counts as seen.
    /// </summary>
    public static bool Seen(IReadOnlyList<float> view, (float X, float Y, float Z) center, (float X, float Y, float Z) extents, float margin)
    {
        if (view.Count != 16) { return true; }
        var ex = extents.X + margin;
        var ey = extents.Y + margin;
        var ez = extents.Z + margin;
        // Each plane is the last row plus or minus one of the first three.
        for (var row = 0; row < 3; row++)
        {
            for (var sign = -1; sign <= 1; sign += 2)
            {
                var a = view[12] + sign * view[row * 4];
                var b = view[13] + sign * view[row * 4 + 1];
                var c = view[14] + sign * view[row * 4 + 2];
                var d = view[15] + sign * view[row * 4 + 3];
                // The box's corner furthest along the plane's normal.
                var furthest = a * center.X + b * center.Y + c * center.Z + d + Math.Abs(a) * ex + Math.Abs(b) * ey + Math.Abs(c) * ez;
                if (furthest < 0f) { return false; }
            }
        }
        return true;
    }
}
