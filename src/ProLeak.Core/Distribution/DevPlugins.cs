using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ProLeak.Core.Distribution;

/// <summary>
/// Plugins imported in developer mode: a folder on the player's computer that holds a plugin.yml,
/// copied into <c>plugins/&lt;id&gt;</c> and marked as such (<see cref="PluginFolders.WriteDevSource"/>).
/// A folder in the game's folder tree, or one that holds it, is never imported, so the game's and
/// ProLeak's own files are never copied over.
/// </summary>
public static class DevPlugins
{
    /// <summary>Why <paramref name="folder"/> cannot be imported into the game at <paramref name="gameRoot"/>, or null.</summary>
    public static string? Refused(string folder, string gameRoot)
    {
        var from = Normal(folder);
        var game = Normal(gameRoot);
        if (Within(from, game)) { return "the folder is inside the game's folder"; }
        if (Within(game, from)) { return "the folder holds the game's folder"; }
        return null;
    }

    /// <summary>
    /// Copies the files a plugin release may contain (<see cref="Archive.PluginFiles"/>) from
    /// <paramref name="from"/> into <paramref name="to"/>, leaving out hidden files and folders
    /// (such as <c>.git</c>) and Python's caches. The files left out are listed; a link, or more
    /// files or bytes than a plugin release may hold, is an error.
    /// </summary>
    public static (IReadOnlyList<string> Skipped, string? Error) Copy(string from, string to)
    {
        var skipped = new List<string>();
        var files = new List<(string Source, string Relative)>();
        long bytes = 0;
        var pending = new Stack<string>();
        pending.Push(from);
        while (pending.Count > 0)
        {
            var dir = pending.Pop();
            if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) { return (skipped, $"{Relative(from, dir)} is a link"); }
            foreach (var sub in Directory.GetDirectories(dir).OrderBy(d => d, StringComparer.Ordinal))
            {
                var name = Path.GetFileName(sub);
                if (!name.StartsWith(".", StringComparison.Ordinal) && name != "__pycache__") { pending.Push(sub); }
            }
            foreach (var file in Directory.GetFiles(dir).OrderBy(f => f, StringComparer.Ordinal))
            {
                if (Path.GetFileName(file).StartsWith(".", StringComparison.Ordinal)) { continue; }
                var relative = Relative(from, file);
                if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) { return (skipped, $"{relative} is a link"); }
                // A bundle built on this computer (tools/build-bundle.sh) is the developer's own.
                if (!Archive.PluginFiles(relative) && relative != Archive.BundleFile)
                {
                    skipped.Add(relative);
                    continue;
                }
                bytes += new FileInfo(file).Length;
                files.Add((file, relative));
                if (files.Count > Archive.MaxEntries) { return (skipped, $"more than {Archive.MaxEntries} files"); }
                if (bytes > Archive.MaxBytes) { return (skipped, $"larger than {Archive.MaxBytes} bytes"); }
            }
        }
        foreach (var (source, relative) in files)
        {
            var target = Path.Combine(to, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(source, target);
        }
        Directory.CreateDirectory(to);
        return (skipped, null);
    }

    /// <summary>The ids of the plugins in <paramref name="pluginsRoot"/> imported in developer mode.</summary>
    public static IReadOnlyList<string> Ids(string pluginsRoot) =>
        Directory.Exists(pluginsRoot)
            ? Directory.GetDirectories(pluginsRoot).Where(d => PluginFolders.ReadSourceIn(d)?.Dev == true)
                .Select(d => Path.GetFileName(d)).OrderBy(id => id, StringComparer.Ordinal).ToList()
            : Array.Empty<string>();

    /// <summary>
    /// With developer mode off, every import is disabled (never deleted): it does not load, and
    /// the Mods menu hides it. True when that disabled one.
    /// </summary>
    public static bool DisableWhenOff(ProLeak.Core.Config.CoreConfig config, string pluginsRoot)
    {
        if (config.Dev) { return false; }
        var changed = false;
        foreach (var id in Ids(pluginsRoot)) { changed |= config.Disabled.Add(id); }
        return changed;
    }

    private static string Relative(string root, string path) =>
        path.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('\\', '/');

    // A full path with forward slashes and no slash at its end ("" for a file system's root).
    private static string Normal(string path) => Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');

    private static bool Within(string path, string folder) =>
        string.Equals(path, folder, StringComparison.OrdinalIgnoreCase) || path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);
}
