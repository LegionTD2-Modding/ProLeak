using System;

namespace ProLeak.Core.Ui;

/// <summary>An opacity going evenly from one value to another over a while, then staying there.</summary>
public static class FadeCurve
{
    /// <summary>The opacity <paramref name="elapsed"/> seconds into a fade of <paramref name="seconds"/>.</summary>
    public static float At(float from, float to, float elapsed, float seconds)
    {
        if (!(seconds > 0f)) { return to; }
        var t = Math.Max(0f, Math.Min(1f, elapsed / seconds));
        return from + (to - from) * t;
    }
}
