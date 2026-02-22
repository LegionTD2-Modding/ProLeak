using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ProLeak.Core.Manifest;
using ProLeak.Core.Text;

namespace ProLeak.Core.Distribution;

/// <summary>One installable plugin listed in the registry, with every version approved for it.</summary>
public readonly struct RegistryEntry : IEquatable<RegistryEntry>
{
    public RegistryEntry(string id, string repo, string description)
    {
        Id = id;
        Repo = repo;
        Description = description;
    }

    public string Id { get; }
    public string Repo { get; }
    public string Description { get; }

    public bool Equals(RegistryEntry o) => Id == o.Id && Repo == o.Repo && Description == o.Description;
    public override bool Equals(object? obj) => obj is RegistryEntry e && Equals(e);
    public override int GetHashCode() => (Id, Repo, Description).GetHashCode();
}

/// <summary>The authority file: the one link ProLeak follows to find the registry.</summary>
public static class Authority
{
    public const int Schema = 1;

    /// <summary>Where the authority file sits in its repository.</summary>
    public const string Path = "authority/authority.json";

    /// <summary>The raw.githubusercontent.com URL of a file on a repo's main branch.</summary>
    public static string RawUrl(string repo, string path) =>
        $"https://raw.githubusercontent.com/{repo}/main/{path}";

    /// <summary>The registry URL and the donors file's (null when the file names none), or the reason the authority file is refused.</summary>
    public static (string? Url, string? Error) Parse(string json, bool allowFile)
    {
        var (obj, error) = Formats.Object(json, Schema);
        if (obj == null) { return (null, error); }
        var url = JsonTree.Str(obj, "registry");
        if (string.IsNullOrEmpty(url)) { return (null, "authority: no registry URL"); }
        if (!Formats.AllowedUrl(url!, allowFile)) { return (null, $"authority: registry URL must be https: {url}"); }
        return (url, null);
    }
}

/// <summary>The registry file: the plugins installable from the Mods menu.</summary>
public static class Registry
{
    public const int Schema = 1;

    /// <summary><c>owner/name</c> as GitHub allows them.</summary>
    public static readonly Regex RepoPattern = new(@"^[A-Za-z0-9-]+/[A-Za-z0-9._-]+$", RegexOptions.CultureInvariant);

    public static bool ValidRepo(string repo) =>
        RepoPattern.IsMatch(repo) && !repo.EndsWith("/.", StringComparison.Ordinal) && !repo.EndsWith("/..", StringComparison.Ordinal);

    /// <summary>Every entry, or none and the reason the whole file is refused.</summary>
    public static (IReadOnlyList<RegistryEntry> Entries, string? Error) Parse(string json)
    {
        var none = Array.Empty<RegistryEntry>();
        var (obj, error) = Formats.Object(json, Schema);
        if (obj == null) { return (none, error); }
        if (!obj.TryGetValue("plugins", out var raw) || raw is not IReadOnlyList<object?> list)
        {
            return (none, "registry: no plugins list");
        }
        var entries = new List<RegistryEntry>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var repos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in list)
        {
            if (item is not IReadOnlyDictionary<string, object?> e) { return (none, "registry: each plugin must be an object"); }
            var id = JsonTree.Str(e, "id") ?? "";
            var repo = JsonTree.Str(e, "repo") ?? "";
            if (!PluginManifest.IdPattern.IsMatch(id)) { return (none, $"registry: bad id '{id}'"); }
            if (!ValidRepo(repo)) { return (none, $"registry: {id}: bad repo '{repo}' (expected owner/name)"); }
            if (!ids.Add(id)) { return (none, $"registry: id {id} listed twice"); }
            if (!repos.Add(repo)) { return (none, $"registry: repo {repo} listed twice"); }
            entries.Add(new RegistryEntry(id, repo, JsonTree.Str(e, "description") ?? ""));
        }
        return (entries, null);
    }
}

internal static class Formats
{
    /// <summary>The top-level object of a versioned file, or the reason it is refused.</summary>
    public static (IReadOnlyDictionary<string, object?>? Obj, string? Error) Object(string json, int schema)
    {
        object? root;
        try
        {
            root = JsonTree.Parse(json);
        }
        catch (ArgumentException e)
        {
            return (null, e.Message.Replace("not JSON", "not valid JSON"));
        }
        if (root is not IReadOnlyDictionary<string, object?> obj) { return (null, "expected a JSON object"); }
        var found = JsonTree.Str(obj, "schema");
        if (found != schema.ToString(System.Globalization.CultureInfo.InvariantCulture))
        {
            return (null, $"unknown schema '{found ?? "missing"}' (expected {schema})");
        }
        return (obj, null);
    }

    public static bool AllowedUrl(string url, bool allowFile) =>
        url.StartsWith("https://", StringComparison.Ordinal) || (allowFile && url.StartsWith("file://", StringComparison.Ordinal));
}
