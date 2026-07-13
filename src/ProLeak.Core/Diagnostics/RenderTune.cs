using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Diagnostics;

/// <summary>The rendering changes the performance monitor can switch on and off during a game.</summary>
[Flags]
public enum RenderTune
{
    None = 0,

    /// <summary>A split screen's panes render without shadows or anti-aliasing (the render_savings setting).</summary>
    Panes = 2,
}

/// <summary>Names and keys of the rendering changes.</summary>
public static class RenderTunes
{
    /// <summary>Each change, its name in a group's tag, and the digit that switches it (with Ctrl+Alt).</summary>
    public static readonly IReadOnlyList<(RenderTune Tune, string Name, int Digit)> All = new[]
    {
        (RenderTune.Panes, "panes", 2),
    };

    /// <summary>The tag a group carries while changes are on: empty with none, else <c>tuned:panes</c>.</summary>
    public static string Tag(RenderTune on)
    {
        var names = All.Where(t => (on & t.Tune) != 0).Select(t => t.Name).ToList();
        return names.Count == 0 ? "" : "tuned:" + string.Join("+", names);
    }
}
