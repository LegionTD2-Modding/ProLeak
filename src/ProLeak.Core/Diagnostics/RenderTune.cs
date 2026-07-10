using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Diagnostics;

/// <summary>The rendering changes the performance monitor can switch on and off during a game.</summary>
[Flags]
public enum RenderTune
{
    None = 0,

    /// <summary>Every realtime light but the sun lights per vertex: no extra pass per lit object.</summary>
    Lights = 1,

    /// <summary>A split screen's panes render without shadows or anti-aliasing (the render_savings setting).</summary>
    Panes = 2,

    /// <summary>Shadows render in one cascade, so a caster near the camera is drawn once.</summary>
    Shadows = 4,
}

/// <summary>Names and keys of the rendering changes.</summary>
public static class RenderTunes
{
    /// <summary>Each change, its name in a group's tag, and the digit that switches it (with Ctrl+Alt).</summary>
    public static readonly IReadOnlyList<(RenderTune Tune, string Name, int Digit)> All = new[]
    {
        (RenderTune.Lights, "lights", 1),
        (RenderTune.Panes, "panes", 2),
        (RenderTune.Shadows, "shadows", 3),
    };

    /// <summary>The tag a group carries while changes are on: empty with none, else <c>tuned:panes</c>.</summary>
    public static string Tag(RenderTune on)
    {
        var names = All.Where(t => (on & t.Tune) != 0).Select(t => t.Name).ToList();
        return names.Count == 0 ? "" : "tuned:" + string.Join("+", names);
    }

    /// <summary>
    /// The lights to light per vertex, by index: every realtime light but the sun (the brightest
    /// directional light that casts shadows, else the brightest directional light). Baked lights
    /// already cost nothing and stay as they are.
    /// </summary>
    public static IReadOnlyList<int> VertexLit(IReadOnlyList<(bool Directional, bool Realtime, bool Shadows, float Intensity)> lights)
    {
        var directional = Enumerable.Range(0, lights.Count).Where(i => lights[i].Realtime && lights[i].Directional).ToList();
        var sun = directional.OrderByDescending(i => lights[i].Shadows).ThenByDescending(i => lights[i].Intensity).Cast<int?>().FirstOrDefault();
        return Enumerable.Range(0, lights.Count).Where(i => lights[i].Realtime && i != sun).ToList();
    }
}
