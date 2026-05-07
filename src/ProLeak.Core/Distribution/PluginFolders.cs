using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ProLeak.Core.Text;

namespace ProLeak.Core.Distribution;

/// <summary>
/// Where an installed plugin came from, read from its <c>.source.json</c>: a registry repo at an
/// approved commit, or a folder imported in developer mode.
/// </summary>
public sealed class PluginSource
{
    public PluginSource(string repo, string commit, bool dev = false)
    {
        Repo = repo;
        Commit = commit;
        Dev = dev;
    }

    /// <summary>The registry repo; empty for a developer-mode import.</summary>
    public string Repo { get; }

    /// <summary>The approved commit the plugin was installed from; empty for a developer-mode import.</summary>
    public string Commit { get; }

    /// <summary>The plugin was imported in developer mode (<see cref="DevPlugins"/>).</summary>
    public bool Dev { get; }
}

/// <summary>
/// Moves plugin folders for installs and updates. New files wait in <c>staging/&lt;id&gt;</c>,
/// the replaced version waits in <c>previous/&lt;id&gt;</c> until the new one loads. Both sit
/// beside <c>plugins/</c>, so a leftover is never discovered as a plugin.
/// </summary>
public sealed class PluginFolders
{
    public const string SourceFile = ".source.json";

    private readonly string _root;

    /// <param name="root">The ProLeak folder that holds <c>plugins/</c>.</param>
    public PluginFolders(string root) => _root = root;

    public string Live(string id) => Path.Combine(_root, "plugins", id);
    public string Staging(string id) => Path.Combine(_root, "staging", id);
    public string Previous(string id) => Path.Combine(_root, "previous", id);
    /// <summary>Present from the start of a swap until its load is confirmed or undone.</summary>
    public string Pending(string id) => Path.Combine(_root, "swapping", id);

    /// <summary>An empty, absent staging folder for <paramref name="id"/>, its parent created.</summary>
    public string PrepareStaging(string id)
    {
        var dir = Staging(id);
        DeleteDir(dir);
        Directory.CreateDirectory(Path.GetDirectoryName(dir)!);
        return dir;
    }

    /// <summary>
    /// Marks the swap pending, then moves the live folder (if any) to previous and the staging
    /// folder in. The mark stays until <see cref="Commit"/> or <see cref="Rollback"/>.
    /// </summary>
    public void Swap(string id)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Pending(id))!);
        File.WriteAllText(Pending(id), "");
        DeleteDir(Previous(id));
        if (Directory.Exists(Live(id)))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Previous(id))!);
            Directory.Move(Live(id), Previous(id));
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Live(id))!);
        Directory.Move(Staging(id), Live(id));
    }

    /// <summary>
    /// Undoes <see cref="Swap"/>, however far it got: the new folder goes only once it has moved
    /// in, and the previous one comes back.
    /// </summary>
    public void Rollback(string id)
    {
        Undo(id);
        DeleteFile(Pending(id));
    }

    /// <summary>Confirms the swap once the new version loaded, then drops the previous version.</summary>
    public void Commit(string id)
    {
        DeleteFile(Pending(id));
        DeleteDir(Previous(id));
    }

    /// <summary>
    /// Undoes every swap the last run never confirmed (the game quit, or the new version took the
    /// process down while loading), then deletes leftover previous and staging folders.
    /// </summary>
    public void RecoverAtStartup()
    {
        var pending = Path.Combine(_root, "swapping");
        if (Directory.Exists(pending))
        {
            foreach (var mark in Directory.GetFiles(pending)) { Undo(Path.GetFileName(mark)); }
            DeleteDir(pending);
        }
        var previous = Path.Combine(_root, "previous");
        if (Directory.Exists(previous))
        {
            foreach (var dir in Directory.GetDirectories(previous))
            {
                var id = Path.GetFileName(dir);
                if (Directory.Exists(Live(id))) { DeleteDir(dir); }
                else { Directory.Move(dir, Live(id)); }
            }
            DeleteDir(previous);
        }
        DeleteDir(Path.Combine(_root, "staging"));
    }

    private void Undo(string id)
    {
        var movedIn = !Directory.Exists(Staging(id));
        if (movedIn) { DeleteDir(Live(id)); }
        if (!Directory.Exists(Live(id)) && Directory.Exists(Previous(id))) { Directory.Move(Previous(id), Live(id)); }
    }

    /// <summary>Records a registry install in <paramref name="dir"/>, replacing any file the archive shipped.</summary>
    public static void WriteSource(string dir, string repo, string commit, DateTime installedUtc)
    {
        var data = new Dictionary<string, object?>
        {
            ["repo"] = repo,
            ["commit"] = commit,
            ["installed"] = installedUtc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
        };
        File.WriteAllText(Path.Combine(dir, SourceFile), Json.Write(data));
    }

    /// <summary>Records a developer-mode import in <paramref name="dir"/>: the folder or release it came from.</summary>
    public static void WriteDevSource(string dir, string from, DateTime installedUtc)
    {
        var data = new Dictionary<string, object?>
        {
            ["dev"] = true,
            ["from"] = from,
            ["installed"] = installedUtc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
        };
        File.WriteAllText(Path.Combine(dir, SourceFile), Json.Write(data));
    }

    /// <summary>Where the installed plugin came from, or null for a plugin copied in by hand.</summary>
    public PluginSource? ReadSource(string id) => ReadSourceIn(Live(id));

    /// <summary>Where the plugin in <paramref name="dir"/> came from, or null for a plugin copied in by hand.</summary>
    public static PluginSource? ReadSourceIn(string dir)
    {
        var path = Path.Combine(dir, SourceFile);
        if (!File.Exists(path)) { return null; }
        try
        {
            if (JsonTree.Parse(File.ReadAllText(path)) is not IReadOnlyDictionary<string, object?> obj) { return null; }
            if (JsonTree.Str(obj, "dev") == "true") { return new PluginSource("", "", dev: true); }
            var repo = JsonTree.Str(obj, "repo");
            var commit = JsonTree.Str(obj, "commit");
            return repo == null || commit == null ? null : new PluginSource(repo, commit);
        }
        catch (Exception e) when (e is ArgumentException || e is IOException)
        {
            return null;
        }
    }

    /// <summary>Deletes a folder and all it holds, when it is there.</summary>
    public static void DeleteDir(string dir)
    {
        if (Directory.Exists(dir)) { Directory.Delete(dir, true); }
    }

    private static void DeleteFile(string path)
    {
        if (File.Exists(path)) { File.Delete(path); }
    }
}
