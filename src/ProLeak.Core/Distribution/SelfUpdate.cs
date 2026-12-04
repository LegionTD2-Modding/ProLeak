using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ProLeak.Core.Distribution;

/// <summary>
/// Replaces ProLeak's own files with those of a newer release. Each replaced file is renamed to
/// <c>&lt;name&gt;.old</c> first (Windows and Wine allow renaming a file the game holds open),
/// and the next launch deletes the old copies.
/// </summary>
public static class SelfUpdate
{
    /// <summary>Present while files are being swapped: the staged folder, then the files of the swap.</summary>
    public const string ApplyingMarker = "ProLeak/update/.applying";
    public const string UpdateFolder = "ProLeak/update";

    private static readonly string[] ManagedPrefixes = { "BepInEx/plugins/ProLeak/", "ProLeak/lib/proleak/", "ProLeak/python/" };
    private static readonly string[] ManagedFiles = { "install.sh", "install.ps1" };

    /// <summary>True for a path (relative to the game folder, with <c>/</c>) that belongs to ProLeak itself.</summary>
    public static bool Managed(string rel) =>
        ManagedFiles.Contains(rel) || ManagedPrefixes.Any(p => rel.StartsWith(p, StringComparison.Ordinal));

    /// <summary>The managed files of <paramref name="stagedRoot"/> that are new or differ from the game's, sorted.</summary>
    public static IReadOnlyList<string> Plan(string stagedRoot, string gameRoot)
    {
        var plan = new List<string>();
        foreach (var file in Directory.GetFiles(stagedRoot, "*", SearchOption.AllDirectories))
        {
            var rel = Relative(stagedRoot, file);
            if (!Managed(rel)) { continue; }
            var target = Full(gameRoot, rel);
            if (File.Exists(target) && SameBytes(file, target)) { continue; }
            plan.Add(rel);
        }
        plan.Sort(StringComparer.Ordinal);
        return plan;
    }

    /// <summary>
    /// Moves each planned file from <paramref name="stagedRoot"/> into the game, renaming the
    /// installed copy to <c>.old</c>. On any failure every file is put back and the error returned.
    /// </summary>
    public static string? Apply(IReadOnlyList<string> plan, string stagedRoot, string gameRoot)
    {
        var marker = Full(gameRoot, ApplyingMarker);
        Directory.CreateDirectory(Path.GetDirectoryName(marker)!);
        File.WriteAllText(marker, stagedRoot + "\n" + string.Join("\n", plan));
        var done = new List<string>();
        try
        {
            foreach (var rel in plan)
            {
                var target = Full(gameRoot, rel);
                var staged = Full(stagedRoot, rel);
                if (!File.Exists(staged))
                {
                    Restore(gameRoot, stagedRoot, done);
                    File.Delete(marker);
                    return "missing from the release: " + rel;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                if (File.Exists(target + ".old")) { File.Delete(target + ".old"); }
                if (File.Exists(target)) { File.Move(target, target + ".old"); }
                done.Add(rel);
                File.Move(staged, target);
            }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Restore(gameRoot, stagedRoot, done);
            File.Delete(marker);
            return e.Message;
        }
        File.Delete(marker);
        return null;
    }

    /// <summary>
    /// Run before anything else loads. Rolls back a swap the game quit in the middle of, then
    /// deletes the old copies and the update folder. Returns a line for the log when it rolled back.
    /// </summary>
    public static string? CleanupAtStartup(string gameRoot)
    {
        string? note = null;
        var marker = Full(gameRoot, ApplyingMarker);
        if (File.Exists(marker))
        {
            var lines = File.ReadAllLines(marker);
            if (lines.Length > 0)
            {
                Restore(gameRoot, lines[0], lines.Skip(1).Where(l => l.Length > 0 && Managed(l) && !l.Split('/').Contains("..")).ToList());
            }
            note = "a ProLeak update was interrupted, so the previous version was restored";
        }
        foreach (var dir in ManagedPrefixes.Select(p => Full(gameRoot, p)).Where(Directory.Exists))
        {
            foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) { DeleteLeftover(f); }
        }
        foreach (var f in ManagedFiles) { DeleteLeftover(Full(gameRoot, f) + ".old"); }
        var update = Full(gameRoot, UpdateFolder);
        if (Directory.Exists(update)) { Directory.Delete(update, true); }
        return note;
    }

    /// <summary>
    /// Undoes a swap. A file with an <c>.old</c> copy gets it back; a file without one was new
    /// when its staged copy is gone, and was never reached when its staged copy is still there.
    /// </summary>
    private static void Restore(string gameRoot, string stagedRoot, IEnumerable<string> files)
    {
        foreach (var rel in files.Reverse())
        {
            var target = Full(gameRoot, rel);
            var old = target + ".old";
            var movedIn = File.Exists(old) || !File.Exists(Full(stagedRoot, rel));
            if (movedIn && File.Exists(target))
            {
                // A loaded DLL cannot be deleted on Windows, but it can be renamed out of the way.
                var discard = target + ".discard";
                if (File.Exists(discard)) { File.Delete(discard); }
                File.Move(target, discard);
                DeleteLeftover(discard);
            }
            if (File.Exists(old)) { File.Move(old, target); }
        }
    }

    private static void DeleteLeftover(string path)
    {
        if (!path.EndsWith(".old", StringComparison.Ordinal) && !path.EndsWith(".discard", StringComparison.Ordinal)) { return; }
        if (!File.Exists(path)) { return; }
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // Still held open; the next launch deletes it.
        }
    }

    private static bool SameBytes(string a, string b)
    {
        var fa = new FileInfo(a);
        var fb = new FileInfo(b);
        return fa.Length == fb.Length && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
    }

    private static string Relative(string root, string file) =>
        file.Substring(root.TrimEnd(Path.DirectorySeparatorChar).Length + 1).Replace(Path.DirectorySeparatorChar, '/');

    private static string Full(string root, string rel) => Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
}
