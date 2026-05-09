using System;

namespace ProLeak.Core.Ui;

/// <summary>
/// The top-down view <c>-orthographic</c> gives a watched game's cameras: straight above the point
/// of the ground a camera looks at, as far from it, drawing without perspective a square as wide
/// as the camera's field of view saw at that distance.
/// </summary>
public static class TopDownView
{
    /// <summary>Where the view stands over the ground (X, Z), how high above it, and half its height in map units.</summary>
    public readonly struct View
    {
        public View(double x, double z, double height, double size)
        {
            X = x;
            Z = z;
            Height = height;
            Size = size;
        }

        public double X { get; }
        public double Z { get; }
        public double Height { get; }
        public double Size { get; }
    }

    /// <summary>
    /// The view of a camera at (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>)
    /// looking along (<paramref name="fx"/>, <paramref name="fy"/>, <paramref name="fz"/>) with a
    /// vertical <paramref name="fieldOfView"/> in degrees, over ground at <paramref name="groundY"/>;
    /// null for a camera that does not look down at the ground.
    /// </summary>
    public static View? From(double x, double y, double z, double fx, double fy, double fz, double groundY, double fieldOfView)
    {
        var length = Math.Sqrt(fx * fx + fy * fy + fz * fz);
        if (length <= 0 || fy / length > -0.2 || y <= groundY) { return null; }
        // How far along the camera's direction the ground lies.
        var t = (groundY - y) / (fy / length);
        return new View(x + fx / length * t, z + fz / length * t, t, t * Math.Tan(fieldOfView * 0.5 * Math.PI / 180.0));
    }
}
