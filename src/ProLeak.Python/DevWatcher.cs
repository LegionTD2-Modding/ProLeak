using System;
using System.IO;
using ProLeak.Core.Runtime;

namespace ProLeak.Python;

/// <summary>Watches plugin folders and reports which plugin changed. Reload happens at the frame boundary.</summary>
public sealed class DevWatcher : IDisposable
{
    private readonly string _root;
    private readonly Debouncer _debouncer;
    private FileSystemWatcher? _watcher;

    public DevWatcher(string pluginsDir, Debouncer debouncer)
    {
        _root = Path.GetFullPath(pluginsDir);
        _debouncer = debouncer;
    }

    public void Start()
    {
        _watcher = new FileSystemWatcher(_root)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.DirectoryName,
        };
        _watcher.Changed += (_, e) => OnPath(e.FullPath);
        _watcher.Created += (_, e) => OnPath(e.FullPath);
        _watcher.Deleted += (_, e) => OnPath(e.FullPath);
        _watcher.Renamed += (_, e) => OnPath(e.FullPath);
        _watcher.EnableRaisingEvents = true;
    }

    private void OnPath(string path)
    {
        var full = Path.GetFullPath(path);
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) { return; }
        var rel = full.Substring(_root.Length + 1);
        if (rel.Contains("__pycache__") || rel.EndsWith(".pyc", StringComparison.Ordinal) || rel.Contains(".git")) { return; }
        var id = rel.Split(Path.DirectorySeparatorChar)[0];
        if (id.Length > 0 && rel.Length > id.Length) { _debouncer.Touch(id); }
    }

    public void Dispose() => _watcher?.Dispose();
}
