using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ProLeak.Core.Recording;

/// <summary>
/// The recordings that no longer play on this game moved out of the list, into the recordings
/// folder's <c>.old</c> folder, which the list never reads. Their files stay as they were.
/// </summary>
public static class RecordingArchive
{
    public const string Folder = ".old";

    /// <summary>
    /// Moves each recording of <paramref name="folder"/> that <paramref name="refused"/> says no
    /// longer plays into <c>.old</c> (a name already taken there gets a number), leaving out
    /// <paramref name="keep"/> (the one playing). The number moved, and the files that could not
    /// be (each with why).
    /// </summary>
    public static (int Moved, IReadOnlyList<string> Failed) MoveRefused(string folder, Func<string, bool> refused, string? keep = null)
    {
        var failed = new List<string>();
        if (!Directory.Exists(folder)) { return (0, failed); }
        var moved = 0;
        var to = Path.Combine(folder, Folder);
        foreach (var path in Directory.GetFiles(folder, "*" + RecordingList.Extension).OrderBy(p => p, StringComparer.Ordinal))
        {
            if (keep != null && string.Equals(Path.GetFullPath(path), Path.GetFullPath(keep), StringComparison.Ordinal)) { continue; }
            try
            {
                if (!refused(path)) { continue; }
                Directory.CreateDirectory(to);
                File.Move(path, Free(to, Path.GetFileName(path)));
                moved++;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                failed.Add($"{Path.GetFileName(path)}: {e.Message}");
            }
        }
        return (moved, failed);
    }

    // The name in the folder, or with a number before its extension once taken.
    private static string Free(string folder, string name)
    {
        var path = Path.Combine(folder, name);
        for (var n = 2; File.Exists(path); n++)
        {
            path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)}-{n}{Path.GetExtension(name)}");
        }
        return path;
    }
}
