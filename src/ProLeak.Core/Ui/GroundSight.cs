using System;

namespace ProLeak.Core.Ui;

/// <summary>Where a line of sight meets the ground units walk on, and how a mark on the ground clears the floor's ornaments.</summary>
public static class GroundSight
{
    private const int Tries = 3;

    /// <summary>
    /// The map point a sight from <paramref name="eye"/> along <paramref name="way"/> meets, on
    /// ground of the given height at each point, or null when it does not go down. The ground is the
    /// one units walk on: the king's platform and the bridges have it but no collider to hit.
    /// </summary>
    public static (float X, float Z)? Meets((float X, float Y, float Z) eye, (float X, float Y, float Z) way, Func<float, float, float> height)
    {
        if (way.Y > -1e-4f) { return null; }
        var level = 0f;
        (float X, float Z) at = default;
        // The height is found again from where the sight met the last one.
        for (var i = 0; i < Tries; i++)
        {
            var far = (level - eye.Y) / way.Y;
            if (far < 0f) { return null; }
            at = (eye.X + way.X * far, eye.Z + way.Z * far);
            level = height(at.X, at.Z);
        }
        return at;
    }

    /// <summary>
    /// <paramref name="point"/> brought <paramref name="lift"/> higher on its line to
    /// <paramref name="eye"/>, so it shows at the same place on the screen. Straight up when the eye
    /// is not above that height.
    /// </summary>
    public static (float X, float Y, float Z) Raise((float X, float Y, float Z) point, (float X, float Y, float Z) eye, float lift)
    {
        var above = eye.Y - point.Y;
        if (above <= lift) { return (point.X, point.Y + lift, point.Z); }
        var share = lift / above;
        return (point.X + (eye.X - point.X) * share, point.Y + lift, point.Z + (eye.Z - point.Z) * share);
    }
}
