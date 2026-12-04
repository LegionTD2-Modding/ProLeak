using System;
using System.Collections.Generic;
using System.IO;

namespace ProLeak.Core.Distribution;

/// <summary>What <see cref="StartupCleanup.Run"/> found.</summary>
public sealed class StartupCleanupResult
{
    public StartupCleanupResult(string? note, IReadOnlyList<string> warnings)
    {
        Note = note;
        Warnings = warnings;
    }

    /// <summary>
    /// False after an interrupted ProLeak update was rolled back: this process already loaded
    /// the new assemblies, while the files on disk are the old ones again.
    /// </summary>
    public bool MayStart => Note == null;
    public string? Note { get; }
    public IReadOnlyList<string> Warnings { get; }
}

/// <summary>Finishes or undoes the updates the last run left, before anything else loads.</summary>
public static class StartupCleanup
{
    public static StartupCleanupResult Run(string gameRoot)
    {
        var warnings = new List<string>();
        string? note = null;
        try
        {
            var restored = SelfUpdate.CleanupAtStartup(gameRoot);
            if (restored != null) { note = restored + ". Restart the game to run it."; }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            warnings.Add("ProLeak update cleanup: " + e.Message);
        }
        try
        {
            new PluginFolders(Path.Combine(gameRoot, "ProLeak")).RecoverAtStartup();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            warnings.Add("plugin update cleanup: " + e.Message);
        }
        return new StartupCleanupResult(note, warnings);
    }
}
