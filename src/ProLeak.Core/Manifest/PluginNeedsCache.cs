using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ProLeak.Core.Text;

namespace ProLeak.Core.Manifest;

/// <summary>
/// What each plugin needs from ProLeak, as worked out from its source, kept across starts. An
/// entry holds under its key (the plugin's source hash and ProLeak's API key): a plugin or a
/// ProLeak that changed is a miss and is worked out again. A file that cannot be read is an
/// empty cache.
/// </summary>
public sealed class PluginNeedsCache
{
    private readonly string _path;
    private readonly Dictionary<string, (string Key, IReadOnlyList<(string Need, string Because)> Needs)> _entries = new(StringComparer.Ordinal);

    public PluginNeedsCache(string path)
    {
        _path = path;
        try
        {
            if (File.Exists(path) && JsonTree.Parse(File.ReadAllText(path)) is IReadOnlyDictionary<string, object?> root)
            {
                foreach (var kv in root)
                {
                    if (kv.Value is not IReadOnlyDictionary<string, object?> e || JsonTree.Str(e, "key") is not { } key) { continue; }
                    var needs = e.TryGetValue("needs", out var n) && n is IReadOnlyList<object?> list
                        ? list.OfType<IReadOnlyList<object?>>().Where(p => p.Count == 2).Select(p => ((p[0] as string) ?? "", (p[1] as string) ?? "")).ToList()
                        : new List<(string, string)>();
                    _entries[kv.Key] = (key, needs);
                }
            }
        }
        catch (Exception x) when (x is IOException || x is UnauthorizedAccessException || x is ArgumentException) { _entries.Clear(); }
    }

    public IReadOnlyList<(string Need, string Because)>? Get(string id, string key) =>
        _entries.TryGetValue(id, out var e) && e.Key == key ? e.Needs : null;

    public void Put(string id, string key, IReadOnlyList<(string Need, string Because)> needs) => _entries[id] = (key, needs);

    public void Save()
    {
        var root = new SortedDictionary<string, object?>(StringComparer.Ordinal);
        foreach (var kv in _entries)
        {
            root[kv.Key] = new SortedDictionary<string, object?>(StringComparer.Ordinal)
            {
                ["key"] = kv.Value.Key,
                ["needs"] = kv.Value.Needs.Select(p => new List<string> { p.Need, p.Because }).ToList(),
            };
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            var temp = _path + ".tmp";
            File.WriteAllText(temp, Json.Write(root));
            if (File.Exists(_path)) { File.Delete(_path); }
            File.Move(temp, _path);
        }
        catch (Exception x) when (x is IOException || x is UnauthorizedAccessException) { }
    }

    /// <summary>
    /// The SHA-256 of a plugin's own Python (every <c>.py</c> outside <c>vendor/</c>, caches and
    /// hidden folders), with each file's path, in a fixed order.
    /// </summary>
    public static string SourceHash(string dir)
    {
        using var sha = SHA256.Create();
        var root = Path.GetFullPath(dir);
        var files = Directory.EnumerateFiles(root, "*.py", SearchOption.AllDirectories)
            .Select(f => f.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('\\', '/'))
            .Where(r => !r.Split('/').Any(part => part == "vendor" || part == "__pycache__" || part.StartsWith(".", StringComparison.Ordinal)))
            .OrderBy(r => r, StringComparer.Ordinal);
        using var all = new MemoryStream();
        foreach (var rel in files)
        {
            var name = Encoding.UTF8.GetBytes(rel + "\n");
            all.Write(name, 0, name.Length);
            var bytes = File.ReadAllBytes(Path.Combine(root, rel));
            all.Write(bytes, 0, bytes.Length);
        }
        return string.Concat(sha.ComputeHash(all.ToArray()).Select(b => b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)));
    }
}
