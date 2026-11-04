using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;

namespace ProLeak.Core.Distribution;

/// <summary>The outcome of <see cref="Archive.Extract"/>.</summary>
public sealed class ArchiveResult
{
    public ArchiveResult(string? error, IReadOnlyList<string> skipped)
    {
        Error = error;
        Skipped = skipped;
    }

    public bool Ok => Error == null;
    public string? Error { get; }
    /// <summary>Relative paths left out by the filter.</summary>
    public IReadOnlyList<string> Skipped { get; }
}

/// <summary>Extracts downloaded zip archives without trusting their contents.</summary>
public static class Archive
{
    public const int MaxEntries = 2000;
    public const long MaxBytes = 20L * 1024 * 1024;

    private static readonly HashSet<string> PluginExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".py", ".js", ".css", ".html", ".png", ".jpg", ".jpeg", ".svg", ".gif", ".webp", ".ogg", ".wav",
    };

    /// <summary>The folder of a plugin's Unity assets, which the registry builds into <see cref="BundleFile"/>.</summary>
    public const string BundleFolder = "bundle";

    /// <summary>The bundle built from a plugin's bundle folder, beside its plugin.yml.</summary>
    public const string BundleFile = "plugin.bundle";

    // ZipArchiveEntry.ExternalAttributes is missing from netstandard2.0 but present on every runtime ProLeak runs on.
    private static readonly PropertyInfo? ExternalAttributes = typeof(ZipArchiveEntry).GetProperty("ExternalAttributes");

    /// <summary>
    /// The files a plugin installs from its sources: <c>plugin.yml</c>, Python, its page scripts,
    /// styles, pages and pictures, and its sounds. The bundle folder's assets reach the game only
    /// as the bundle the registry builds from them.
    /// </summary>
    public static bool PluginFiles(string path)
    {
        if (path.StartsWith(BundleFolder + "/", StringComparison.Ordinal)) { return false; }
        var name = path.Substring(path.LastIndexOf('/') + 1);
        return name == "plugin.yml" || PluginExtensions.Contains(Path.GetExtension(name));
    }

    /// <summary>Whether files left out of an install were a bundle folder's: the plugin needs its built bundle.</summary>
    public static bool HasBundleSources(IEnumerable<string> skipped) =>
        skipped.Any(p => p.StartsWith(BundleFolder + "/", StringComparison.Ordinal));

    /// <summary>
    /// Extracts <paramref name="zip"/> into <paramref name="dest"/>, which must not exist yet.
    /// Refuses, writing nothing, an archive with more than <paramref name="maxEntries"/> entries,
    /// more than <paramref name="maxBytes"/> uncompressed bytes, an absolute path, a <c>..</c>
    /// segment or a link. With <paramref name="stripTop"/> every entry must sit under one top
    /// folder, which is removed. Files <paramref name="keep"/> rejects are skipped and listed.
    /// </summary>
    public static ArchiveResult Extract(Stream zip, string dest, bool stripTop, Func<string, bool> keep, int maxEntries, long maxBytes)
    {
        var skipped = new List<string>();
        ZipArchive archive;
        try
        {
            archive = new ZipArchive(zip, ZipArchiveMode.Read, true);
        }
        catch (InvalidDataException)
        {
            return new ArchiveResult("not a zip archive", skipped);
        }
        using (archive)
        {
            var plan = new List<(ZipArchiveEntry Entry, string Path)>();
            var error = Plan(archive, stripTop, keep, maxEntries, maxBytes, plan, skipped);
            if (error != null) { return new ArchiveResult(error, Array.Empty<string>()); }
            try
            {
                error = Write(plan, dest, maxBytes);
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException ||
                e is ArgumentException || e is NotSupportedException)
            {
                error = "extract failed: " + e.Message;
            }
            if (error != null)
            {
                if (Directory.Exists(dest)) { Directory.Delete(dest, true); }
                return new ArchiveResult(error, Array.Empty<string>());
            }
            return new ArchiveResult(null, skipped);
        }
    }

    private static string? Plan(ZipArchive archive, bool stripTop, Func<string, bool> keep, int maxEntries, long maxBytes,
        List<(ZipArchiveEntry, string)> plan, List<string> skipped)
    {
        IReadOnlyList<ZipArchiveEntry> entries;
        try
        {
            entries = archive.Entries;
        }
        catch (InvalidDataException)
        {
            return "not a zip archive";
        }
        if (entries.Count > maxEntries) { return $"archive has {entries.Count} entries (limit {maxEntries})"; }
        long total = 0;
        string? top = null;
        foreach (var e in entries)
        {
            var name = e.FullName.Replace('\\', '/');
            if (name.StartsWith("/", StringComparison.Ordinal) || name.Contains(":"))
            {
                return $"absolute path in archive: {e.FullName}";
            }
            if (name.Any(ch => ch < ' ' || "<>\"|?*".IndexOf(ch) >= 0))
            {
                return $"bad archive path: {Printable(e.FullName)}";
            }
            var parts = name.Split('/');
            if (parts.Any(p => p == "..")) { return $"'..' in archive path: {e.FullName}"; }
            if (IsLink(e)) { return $"link in archive: {e.FullName}"; }
            total += e.Length;
            if (total > maxBytes) { return $"archive holds more than {maxBytes} bytes"; }
            if (stripTop)
            {
                if (top == null) { top = parts[0]; }
                else if (top != parts[0]) { return "archive must have exactly one top folder"; }
                name = string.Join("/", parts.Skip(1));
            }
            if (name.Length == 0 || name.EndsWith("/", StringComparison.Ordinal)) { continue; }
            if (name.Split('/').Any(p => p.Length == 0 || p == ".")) { return $"bad archive path: {e.FullName}"; }
            if (!keep(name))
            {
                skipped.Add(name);
                continue;
            }
            plan.Add((e, name));
        }
        return null;
    }

    private static string Printable(string name) =>
        new string(name.Select(ch => ch < ' ' ? '?' : ch).ToArray());

    private static bool IsLink(ZipArchiveEntry e)
    {
        if (ExternalAttributes == null) { return false; }
        var attrs = Convert.ToInt32(ExternalAttributes.GetValue(e), System.Globalization.CultureInfo.InvariantCulture);
        return ((attrs >> 16) & 0xF000) == 0xA000;
    }

    private static string? Write(List<(ZipArchiveEntry Entry, string Path)> plan, string dest, long maxBytes)
    {
        if (Directory.Exists(dest) || File.Exists(dest)) { return $"{dest} already exists"; }
        Directory.CreateDirectory(dest);
        var root = Path.GetFullPath(dest).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        long written = 0;
        var buffer = new byte[81920];
        foreach (var (entry, rel) in plan)
        {
            var target = Path.GetFullPath(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)));
            if (!target.StartsWith(root, StringComparison.Ordinal)) { return $"archive path leaves the folder: {rel}"; }
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var input = entry.Open();
            using var output = File.Create(target);
            int n;
            while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                written += n;
                if (written > maxBytes) { return $"archive holds more than {maxBytes} bytes"; }
                output.Write(buffer, 0, n);
            }
        }
        return null;
    }
}
