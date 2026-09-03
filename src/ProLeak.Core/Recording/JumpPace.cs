using System;

namespace ProLeak.Core.Recording;

/// <summary>
/// How many of a jump's messages go to the game each frame. The game reads every message it has
/// in one frame, and a jump's are many and slow to read (a unit's sync makes its properties
/// again, a state redraws a panel): sent at once, they hold one frame for a long time, and the
/// loading spinner stands still with it. A slice goes each frame instead: twice as many after a
/// short frame, half as many after a long one.
/// </summary>
public sealed class JumpPace
{
    /// <summary>The first slice of a jump.</summary>
    public const int First = 64;

    public const int Least = 8;
    public const int Most = 4096;

    /// <summary>A frame shorter than this doubles the slice; one longer than <see cref="LongMillis"/> halves it.</summary>
    public const double ShortMillis = 25;

    public const double LongMillis = 50;

    public int Slice { get; private set; } = First;

    /// <summary>A jump begins: its first slice is <see cref="First"/>.</summary>
    public void Begin() => Slice = First;

    /// <summary>The slice for this frame, after a last frame of <paramref name="frameMillis"/>.</summary>
    public int Next(double frameMillis)
    {
        if (frameMillis > LongMillis) { Slice = Math.Max(Least, Slice / 2); }
        else if (frameMillis < ShortMillis) { Slice = Math.Min(Most, Slice * 2); }
        return Slice;
    }
}
