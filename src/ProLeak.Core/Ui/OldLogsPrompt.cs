using System;
using System.Globalization;
using System.IO;

namespace ProLeak.Core.Ui;

/// <summary>
/// The game's prompt to delete its debug logs older than 14 days, which it raises at each start
/// while they take 200 MB or more: it shows at most once every 14 days. Cancelling it tells the
/// game nothing, so the time it last showed is kept in a file.
/// </summary>
public static class OldLogsPrompt
{
    /// <summary>The HUD event that shows the prompt.</summary>
    public const string HudEvent = "confirmDeleteLogs";

    /// <summary>How long the prompt stays away once shown.</summary>
    public static readonly TimeSpan Quiet = TimeSpan.FromDays(14);

    /// <summary>Whether <paramref name="hudEvent"/> is the prompt.</summary>
    public static bool Holds(string? hudEvent) => string.Equals(hudEvent, HudEvent, StringComparison.Ordinal);

    /// <summary>
    /// Whether the prompt may show at <paramref name="now"/>, last shown at <paramref name="lastAsked"/>
    /// (null: never). A time after now, from a clock set back, lets it show.
    /// </summary>
    public static bool MayAsk(DateTime now, DateTime? lastAsked) =>
        lastAsked is not { } last || last > now || now - last >= Quiet;

    /// <summary>When the prompt last showed, in UTC, from <paramref name="path"/>; null when unknown.</summary>
    public static DateTime? Read(string path)
    {
        try
        {
            if (!File.Exists(path)) { return null; }
            return DateTime.TryParse(File.ReadAllText(path).Trim(), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var at) ? at : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>Keeps <paramref name="now"/> as the time the prompt last showed.</summary>
    public static void Write(string path, DateTime now)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); }
        File.WriteAllText(path, now.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
    }
}
