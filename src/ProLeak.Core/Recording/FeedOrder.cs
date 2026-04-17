using System;
using System.Collections.Generic;

namespace ProLeak.Core.Recording;

/// <summary>
/// One frame of playback in record order: the records due, and the messages playback fills in
/// (each at a record tick), every filled-in message going out before the first record of a later
/// tick, as the server would have sent it.
/// </summary>
public static class FeedOrder
{
    /// <summary>
    /// Sends the records due through <paramref name="record"/>, each one after the filled-in
    /// messages of its tick or earlier; then the filled-in messages due by <paramref name="clock"/>
    /// (none when the recorded clock does not run yet). A record that ends playback stops it all.
    /// </summary>
    /// <param name="record">Sends a record; false ends playback.</param>
    public static void Send<TRecord, TFilled>(IEnumerable<TRecord> due, Func<TRecord, long> tick, Queue<(long Tick, TFilled Output)> filled,
        long? clock, Func<TRecord, bool> record, Action<TFilled> fill)
    {
        foreach (var r in due)
        {
            if (clock is { } c) { Fill(filled, Math.Min(tick(r), c), fill); }
            if (!record(r)) { return; }
        }
        if (clock is { } end) { Fill(filled, end, fill); }
    }

    private static void Fill<TFilled>(Queue<(long Tick, TFilled Output)> filled, long upTo, Action<TFilled> fill)
    {
        while (filled.Count > 0 && filled.Peek().Tick <= upTo) { fill(filled.Dequeue().Output); }
    }
}
