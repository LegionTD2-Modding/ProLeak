using System;
using System.Collections.Generic;
using System.Globalization;
using ProLeak.Core.Recording;

namespace ProLeak.Core.World;

/// <summary>
/// What a lane's mark on the ground reads (<c>replay_lane_marks:</c>): with the result, LEAK or the
/// pro leak (PRO, drawn as its emote) over the percent leaked, or CLEARED; with the time, how long
/// into the fight the lane leaked or cleared; with the survivors, on a clear, the share of the
/// lane's fighters still standing. The result is the large line; the rest share the line under it.
/// </summary>
public static class LaneMarkText
{
    /// <summary>The large line (LEAK, PRO or CLEARED; null without the result) and the line under it (null when empty).</summary>
    public static (string? Big, string? Small) Of(LaneLeak leak, LaneMarks marks, float? seconds, int? survivors)
    {
        var result = (marks & LaneMarks.Result) != 0;
        var big = result ? leak.Cleared ? "CLEARED" : leak.Pro ? "PRO" : "LEAK" : null;
        var parts = new List<string>();
        if (result && !leak.Cleared) { parts.Add(Convert.ToInt32(Math.Round(leak.Percent)).ToString(CultureInfo.InvariantCulture) + "%"); }
        if ((marks & LaneMarks.Survivors) != 0 && leak.Cleared && survivors is { } alive)
        {
            parts.Add(alive.ToString(CultureInfo.InvariantCulture) + "% alive");
        }
        if ((marks & LaneMarks.Time) != 0 && seconds is { } t) { parts.Add(Clock(t)); }
        return (big, parts.Count == 0 ? null : string.Join("  ", parts));
    }

    /// <summary>As <see cref="Of"/>, or null when the mark would read nothing.</summary>
    public static (string? Big, string? Small)? Mark(LaneLeak leak, LaneMarks marks, float? seconds, int? survivors) =>
        Of(leak, marks, seconds, survivors) is { } read && (read.Big != null || read.Small != null) ? read : null;

    /// <summary>The share of a lane's fighters still standing, in percent, or null without fighters.</summary>
    public static int? Survivors(int alive, int fighters) =>
        fighters > 0 ? Convert.ToInt32(Math.Round(100.0 * Math.Max(0, Math.Min(alive, fighters)) / fighters)) : null;

    private static string Clock(float seconds)
    {
        var whole = Math.Max(0, Convert.ToInt32(Math.Floor(seconds)));
        return (whole / 60).ToString(CultureInfo.InvariantCulture) + ":" + (whole % 60).ToString("00", CultureInfo.InvariantCulture);
    }
}
