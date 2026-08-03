using System;
using System.Collections.Generic;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// The texture coordinates of a flat mesh as a function of a point on its plane: an affine map
/// fitted to three of its vertices, so a point of the map (in the mesh's own axes) gives the place
/// on its texture that draws there, whichever way the mesh's texture is turned or flipped.
/// </summary>
public sealed class PlaneUv
{
    private readonly double _ua, _ub, _uc, _va, _vb, _vc;

    private PlaneUv(double ua, double ub, double uc, double va, double vb, double vc) => (_ua, _ub, _uc, _va, _vb, _vc) = (ua, ub, uc, va, vb, vc);

    /// <summary>
    /// The map from the vertices' two plane coordinates to their texture coordinates; null when no
    /// three of them span the plane.
    /// </summary>
    public static PlaneUv? Fit(IReadOnlyList<(float A, float B, float U, float V)> vertices)
    {
        for (var i = 0; i < vertices.Count; i++)
        {
            for (var j = i + 1; j < vertices.Count; j++)
            {
                for (var k = j + 1; k < vertices.Count; k++)
                {
                    var (p, q, r) = (vertices[i], vertices[j], vertices[k]);
                    double qa = q.A - p.A, qb = q.B - p.B, ra = r.A - p.A, rb = r.B - p.B;
                    var det = qa * rb - ra * qb;
                    if (Math.Abs(det) < 1e-9) { continue; }
                    // Solve u = a*A + b*B + c (and the same for v) through the three points.
                    double Coef(double pu, double qu, double ru, out double b, out double c)
                    {
                        var a = ((qu - pu) * rb - (ru - pu) * qb) / det;
                        b = (qa * (ru - pu) - ra * (qu - pu)) / det;
                        c = pu - a * p.A - b * p.B;
                        return a;
                    }
                    var ua = Coef(p.U, q.U, r.U, out var ub, out var uc);
                    var va = Coef(p.V, q.V, r.V, out var vb, out var vc);
                    return new PlaneUv(ua, ub, uc, va, vb, vc);
                }
            }
        }
        return null;
    }

    /// <summary>The texture coordinates at the plane point (<paramref name="a"/>, <paramref name="b"/>).</summary>
    public (float U, float V) At(float a, float b) =>
        (Convert.ToSingle(_ua * a + _ub * b + _uc), Convert.ToSingle(_va * a + _vb * b + _vc));

    /// <summary>
    /// The texture coordinates as affine maps of a point of the world: <paramref name="a"/> and
    /// <paramref name="b"/> give the point's two plane coordinates from its world ones (each the
    /// weights of x, y, z and the constant), and the result gives u and v the same way.
    /// </summary>
    public (float[] U, float[] V) Of(IReadOnlyList<float> a, IReadOnlyList<float> b)
    {
        float[] Row(double ca, double cb, double c) => new[]
        {
            Convert.ToSingle(ca * a[0] + cb * b[0]), Convert.ToSingle(ca * a[1] + cb * b[1]),
            Convert.ToSingle(ca * a[2] + cb * b[2]), Convert.ToSingle(ca * a[3] + cb * b[3] + c),
        };
        return (Row(_ua, _ub, _uc), Row(_va, _vb, _vc));
    }

    /// <summary>How far the texture coordinates move for one step along each plane axis (a velocity's converter).</summary>
    public (float U, float V) Along(float da, float db) =>
        (Convert.ToSingle(_ua * da + _ub * db), Convert.ToSingle(_va * da + _vb * db));
}
