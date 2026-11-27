using System;

namespace ProLeak.Core.Ui;

/// <summary>
/// A pane showing its part of one view across the whole screen: through its own viewport, the
/// camera sees what a camera filling the screen from the same place would show there, as the
/// game's stream camera crops its main camera to one half (GameCamera.HalfViewProjection). Panes
/// side by side this way show one picture.
/// </summary>
public static class ViewShare
{
    /// <summary>
    /// The projection, row by row, of a camera whose viewport spans <paramref name="x0"/> to
    /// <paramref name="x1"/> across and <paramref name="y0"/> to <paramref name="y1"/> up (shares of
    /// the screen from its bottom-left corner) and that shows that part of a view across the whole
    /// screen (<paramref name="aspect"/> wide to 1 high): with perspective, the view spans
    /// <paramref name="fieldOfView"/> degrees from the screen's bottom to its top; without
    /// (<paramref name="orthographic"/>), <paramref name="size"/> above and below its centre.
    /// </summary>
    public static double[] Projection(bool orthographic, double fieldOfView, double size, double near, double far, double aspect,
        double x0, double y0, double x1, double y1)
    {
        var top = orthographic ? size : near * Math.Tan(fieldOfView * 0.5 * Math.PI / 180.0);
        var right = top * aspect;
        var l = -right + 2.0 * right * x0;
        var r = -right + 2.0 * right * x1;
        var b = -top + 2.0 * top * y0;
        var t = -top + 2.0 * top * y1;
        if (orthographic)
        {
            return new[]
            {
                2.0 / (r - l), 0.0, 0.0, -(r + l) / (r - l),
                0.0, 2.0 / (t - b), 0.0, -(t + b) / (t - b),
                0.0, 0.0, -2.0 / (far - near), -(far + near) / (far - near),
                0.0, 0.0, 0.0, 1.0,
            };
        }
        return new[]
        {
            2.0 * near / (r - l), 0.0, (r + l) / (r - l), 0.0,
            0.0, 2.0 * near / (t - b), (t + b) / (t - b), 0.0,
            0.0, 0.0, -(far + near) / (far - near), -2.0 * far * near / (far - near),
            0.0, 0.0, -1.0, 0.0,
        };
    }
}
