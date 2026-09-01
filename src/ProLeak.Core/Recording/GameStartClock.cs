using System;
using System.Collections.Generic;

namespace ProLeak.Core.Recording;

/// <summary>
/// Mends the ticks a recording took while the recorded client's clock started again with the
/// game. The client's clock goes back near 0 at the game's start (<c>GameStartedMessage</c>) and
/// reads the server's again a few records later, or only tens of seconds later in some games, so
/// the records between carry ticks from before the start: the first build phase's among them.
/// Each such record takes the tick of the first record after it back on the server's clock.
/// </summary>
public static class GameStartClock
{
    private const string GameStarted = "GameStartedMessage";

    /// <summary>Mends the records' ticks in place; returns how many it changed.</summary>
    public static int Mend(IReadOnlyList<DemoRecord> records, Func<DemoRecord, string> name)
    {
        var start = -1;
        for (var i = 0; i < records.Count; i++)
        {
            if (records[i].Kind == DemoKind.Server && name(records[i]) == GameStarted)
            {
                start = i;
                break;
            }
        }
        if (start < 0) { return 0; }
        var started = records[start].Tick;
        // Dev records (ProLeak's own lines) say nothing of the client's clock.
        var reset = false;
        var back = start + 1;
        for (; back < records.Count; back++)
        {
            if (records[back].Kind == DemoKind.Dev) { continue; }
            if (records[back].Tick >= started) { break; }
            reset = true;
        }
        // A recording that ends before the clock reads the server's again keeps its ticks.
        if (!reset || back == records.Count) { return 0; }
        var tick = records[back].Tick;
        for (var i = start + 1; i < back; i++) { records[i].Tick = tick; }
        return back - start - 1;
    }
}
