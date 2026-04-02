using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Recording;

/// <summary>
/// The rows of the game's match history that have a recording: a recording's file is named
/// <c>YYYYMMDD-HHMMSS-&lt;game id&gt;.ltd2demo</c>, and each stored match keeps its game id.
/// </summary>
public static class HistoryRecordings
{
    private const int StampLength = 16;

    /// <summary>The game id a recording's file name holds; null for a name of another shape.</summary>
    public static string? GameIdOf(string fileName)
    {
        if (!fileName.EndsWith(RecordingList.Extension, StringComparison.Ordinal) || fileName.Length <= StampLength + RecordingList.Extension.Length) { return null; }
        if (fileName[8] != '-' || fileName[15] != '-') { return null; }
        var id = fileName.Substring(StampLength, fileName.Length - StampLength - RecordingList.Extension.Length);
        return id.Length > 0 && id.All(Uri.IsHexDigit) ? id : null;
    }

    /// <summary>
    /// Each history row whose game has a recording, with that recording's file; the newest file
    /// when a game was recorded twice. <paramref name="gameIds"/> are the stored matches, oldest
    /// first; the rows are counted from the top of the screen, where the game puts the newest
    /// match (GetCompactMatchHistoryCombined reverses the stored list).
    /// </summary>
    public static IReadOnlyDictionary<int, string> Rows(IReadOnlyList<string?> gameIds, IEnumerable<string> fileNames)
    {
        var byGame = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in fileNames.OrderBy(f => f, StringComparer.Ordinal))
        {
            if (GameIdOf(file) is { } id) { byGame[id] = file; }
        }
        var rows = new Dictionary<int, string>();
        for (var i = 0; i < gameIds.Count; i++)
        {
            if (gameIds[i] is { Length: > 0 } id && byGame.TryGetValue(id, out var file)) { rows[gameIds.Count - 1 - i] = file; }
        }
        return rows;
    }
}
