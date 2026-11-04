using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ProLeak.Core.Manifest;
using ProLeak.Core.Text;
using ProLeak.Core.Versioning;

namespace ProLeak.Core.Distribution;

/// <summary>The bundle the registry built from a version's bundle folder: where it is, its SHA-256 and its size.</summary>
public sealed class RegistryBundle : IEquatable<RegistryBundle>
{
    /// <summary>The most bytes a plugin's bundle may hold, as assets.load_bundle reads.</summary>
    public const long MaxBytes = 256L * 1024 * 1024;

    public RegistryBundle(string url, string sha256, long size)
    {
        Url = url;
        Sha256 = sha256;
        Size = size;
    }

    public string Url { get; }

    /// <summary>64 lowercase hex digits.</summary>
    public string Sha256 { get; }

    public long Size { get; }

    public bool Equals(RegistryBundle? o) => o != null && Url == o.Url && Sha256 == o.Sha256 && Size == o.Size;
    public override bool Equals(object? obj) => obj is RegistryBundle b && Equals(b);
    public override int GetHashCode() => (Url, Sha256, Size).GetHashCode();
}

/// <summary>One approved version of a registry plugin: its version, its commit, what it changes, and its built bundle.</summary>
public readonly struct RegistryVersion : IEquatable<RegistryVersion>
{
    public RegistryVersion(SemVer version, string commit, string notes, RegistryBundle? bundle = null)
    {
        Version = version;
        Commit = commit;
        Notes = notes;
        Bundle = bundle;
    }

    public SemVer Version { get; }

    /// <summary>The full 40-character commit hash the version installs from.</summary>
    public string Commit { get; }

    /// <summary>What the version changes, as its update notice shows it.</summary>
    public string Notes { get; }

    /// <summary>The bundle the registry built from the version's bundle folder; null for a version without one, or not built yet.</summary>
    public RegistryBundle? Bundle { get; }

    public bool Equals(RegistryVersion o) => Version.Equals(o.Version) && Commit == o.Commit && Notes == o.Notes && Equals(Bundle, o.Bundle);
    public override bool Equals(object? obj) => obj is RegistryVersion v && Equals(v);
    public override int GetHashCode() => (Version, Commit, Notes, Bundle).GetHashCode();
}

/// <summary>One installable plugin listed in the registry, with every version approved for it.</summary>
public readonly struct RegistryEntry : IEquatable<RegistryEntry>
{
    public RegistryEntry(string id, string repo, string description, int? issue, IReadOnlyList<RegistryVersion> versions)
    {
        Id = id;
        Repo = repo;
        Description = description;
        Issue = issue;
        Versions = versions;
    }

    public string Id { get; }
    public string Repo { get; }
    public string Description { get; }

    /// <summary>The approval request's issue number, or null for a plugin listed by hand.</summary>
    public int? Issue { get; }

    /// <summary>Oldest first; never empty in a parsed registry.</summary>
    public IReadOnlyList<RegistryVersion> Versions { get; }

    /// <summary>The version a player installs.</summary>
    public RegistryVersion Latest => Versions[Versions.Count - 1];

    public bool Equals(RegistryEntry o) => Id == o.Id && Repo == o.Repo && Description == o.Description && Issue == o.Issue &&
        (Versions ?? Array.Empty<RegistryVersion>()).SequenceEqual(o.Versions ?? Array.Empty<RegistryVersion>());
    public override bool Equals(object? obj) => obj is RegistryEntry e && Equals(e);
    public override int GetHashCode() => (Id, Repo, Description, Issue).GetHashCode();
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
    public static (string? Url, string? Donors, string? Error) Parse(string json, bool allowFile)
    {
        var (obj, error) = Formats.Object(json, Schema);
        if (obj == null) { return (null, null, error); }
        var url = JsonTree.Str(obj, "registry");
        if (string.IsNullOrEmpty(url)) { return (null, null, "authority: no registry URL"); }
        if (!Formats.AllowedUrl(url!, allowFile)) { return (null, null, $"authority: registry URL must be https: {url}"); }
        var donors = JsonTree.Str(obj, "donors");
        if (donors != null && !Formats.AllowedUrl(donors, allowFile)) { return (null, null, $"authority: donors URL must be https: {donors}"); }
        return (url, donors, null);
    }
}

/// <summary>Someone who gave to ProLeak, and the game's animation their name card wears on a loading screen.</summary>
public sealed class Donor
{
    public Donor(string name, string animation)
    {
        Name = name;
        Animation = animation;
    }

    /// <summary>The name the game shows for them.</summary>
    public string Name { get; }
    /// <summary>A file of the game's own animations (<see cref="Donors.AnimationFolder"/>).</summary>
    public string Animation { get; }
}

/// <summary>
/// The donors file, which the authority file links to: who gave to ProLeak, each with one of the
/// game's own animations for their name card. Only a bare file name of the game's animations
/// folder is taken, so the file can never make the game load anything else.
/// </summary>
public static class Donors
{
    public const int Schema = 1;

    /// <summary>Where the game keeps its animations, which a donor's is one of.</summary>
    public const string AnimationFolder = "hud/videos/animations/";

    /// <summary>The longest name taken (the game's names are shorter).</summary>
    public const int MostNameLength = 32;

    private static readonly Regex AnimationPattern = new(@"^[A-Za-z0-9_-]{1,64}\.webm$", RegexOptions.CultureInvariant);

    /// <summary>Whether <paramref name="file"/> may be a donor's animation: a bare .webm file name.</summary>
    public static bool ValidAnimation(string file) => AnimationPattern.IsMatch(file);

    /// <summary>
    /// Every donor, or none and the reason the whole file is refused; a donor without a usable name
    /// or animation is left out, and the reason for each one is listed.
    /// </summary>
    public static (IReadOnlyList<Donor> Donors, IReadOnlyList<string> Skipped, string? Error) Parse(string json)
    {
        var none = Array.Empty<Donor>();
        var (obj, error) = Formats.Object(json, Schema);
        if (obj == null) { return (none, Array.Empty<string>(), error); }
        if (!obj.TryGetValue("donors", out var list) || list is not IReadOnlyList<object?> items) { return (none, Array.Empty<string>(), "donors: no list of donors"); }
        var donors = new List<Donor>();
        var skipped = new List<string>();
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is not IReadOnlyDictionary<string, object?> item)
            {
                skipped.Add($"donor {i}: not an object");
                continue;
            }
            var name = (JsonTree.Str(item, "name") ?? "").Trim();
            var animation = JsonTree.Str(item, "animation") ?? "";
            if (name.Length == 0 || name.Length > MostNameLength || name.Any(char.IsControl)) { skipped.Add($"donor {i}: the name must be 1 to {MostNameLength} characters"); }
            else if (!ValidAnimation(animation)) { skipped.Add($"donor {i}: the animation must be a .webm file of the game's animations, got '{animation}'"); }
            else { donors.Add(new Donor(name, animation)); }
        }
        return (donors, skipped, null);
    }
}

/// <summary>The registry file: the plugins installable from the Mods menu.</summary>
public static class Registry
{
    public const int Schema = 2;

    /// <summary><c>owner/name</c> as GitHub allows them.</summary>
    public static readonly Regex RepoPattern = new(@"^[A-Za-z0-9-]+/[A-Za-z0-9._-]+$", RegexOptions.CultureInvariant);

    /// <summary>A full commit hash, lowercase.</summary>
    public static readonly Regex CommitPattern = new("^[0-9a-f]{40}$", RegexOptions.CultureInvariant);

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
            int? issue = null;
            if (e.ContainsKey("issue"))
            {
                if (!int.TryParse(JsonTree.Str(e, "issue"), NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n < 1)
                {
                    return (none, $"registry: {id}: bad issue number");
                }
                issue = n;
            }
            var (versions, bad) = Versions(id, e);
            if (versions == null) { return (none, bad); }
            entries.Add(new RegistryEntry(id, repo, JsonTree.Str(e, "description") ?? "", issue, versions));
        }
        return (entries, null);
    }

    private static (IReadOnlyList<RegistryVersion>? Versions, string? Error) Versions(string id, IReadOnlyDictionary<string, object?> e)
    {
        if (!e.TryGetValue("versions", out var raw) || raw is not IReadOnlyList<object?> list || list.Count == 0)
        {
            return (null, $"registry: {id}: no versions");
        }
        var versions = new List<RegistryVersion>();
        foreach (var item in list)
        {
            if (item is not IReadOnlyDictionary<string, object?> v) { return (null, $"registry: {id}: each version must be an object"); }
            if (!SemVer.TryParse(JsonTree.Str(v, "version"), out var version)) { return (null, $"registry: {id}: bad version '{JsonTree.Str(v, "version")}'"); }
            var commit = JsonTree.Str(v, "commit") ?? "";
            if (!CommitPattern.IsMatch(commit)) { return (null, $"registry: {id} {version}: bad commit '{commit}' (expected 40 lowercase hex digits)"); }
            var notes = JsonTree.Str(v, "notes") ?? "";
            if (notes.Trim().Length == 0) { return (null, $"registry: {id} {version}: no notes"); }
            if (versions.Count > 0 && version <= versions[versions.Count - 1].Version)
            {
                return (null, $"registry: {id}: versions must be increasing ({version} after {versions[versions.Count - 1].Version})");
            }
            RegistryBundle? bundle = null;
            if (v.TryGetValue("bundle", out var rawBundle) && rawBundle != null)
            {
                var (built, bundleError) = Bundle(rawBundle);
                if (built == null) { return (null, $"registry: {id} {version}: {bundleError}"); }
                bundle = built;
            }
            versions.Add(new RegistryVersion(version, commit, notes, bundle));
        }
        return (versions, null);
    }

    private static readonly Regex Sha256Pattern = new("^[0-9a-f]{64}$", RegexOptions.CultureInvariant);

    private static (RegistryBundle? Bundle, string? Error) Bundle(object raw)
    {
        if (raw is not IReadOnlyDictionary<string, object?> b) { return (null, "bundle must be an object"); }
        var url = JsonTree.Str(b, "url") ?? "";
        if (!url.StartsWith("https://", StringComparison.Ordinal)) { return (null, $"bundle url must be https: '{url}'"); }
        var sha = JsonTree.Str(b, "sha256") ?? "";
        if (!Sha256Pattern.IsMatch(sha)) { return (null, $"bad bundle sha256 '{sha}' (expected 64 lowercase hex digits)"); }
        if (!long.TryParse(JsonTree.Str(b, "size"), NumberStyles.None, CultureInfo.InvariantCulture, out var size) || size < 1 || size > RegistryBundle.MaxBytes)
        {
            return (null, $"bad bundle size '{JsonTree.Str(b, "size")}' (1 to {RegistryBundle.MaxBytes} bytes)");
        }
        return (new RegistryBundle(url, sha, size), null);
    }

    /// <summary>The registry file for <paramref name="entries"/>, as it is kept in its repository.</summary>
    public static string Write(IReadOnlyList<RegistryEntry> entries)
    {
        var sb = new StringBuilder();
        sb.Append("{\n  \"schema\": ").Append(Schema.ToString(CultureInfo.InvariantCulture)).Append(",\n  \"plugins\": [");
        for (var i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            sb.Append(i == 0 ? "\n" : ",\n").Append("    {\n");
            Field(sb, 6, "id", Json.Write(e.Id), false);
            Field(sb, 6, "repo", Json.Write(e.Repo), false);
            Field(sb, 6, "description", Json.Write(e.Description), false);
            if (e.Issue is { } issue) { Field(sb, 6, "issue", issue.ToString(CultureInfo.InvariantCulture), false); }
            sb.Append("      \"versions\": [");
            for (var j = 0; j < e.Versions.Count; j++)
            {
                var v = e.Versions[j];
                sb.Append(j == 0 ? "\n" : ",\n").Append("        {\n");
                Field(sb, 10, "version", Json.Write(v.Version.ToString()), false);
                Field(sb, 10, "commit", Json.Write(v.Commit), false);
                if (v.Bundle is { } b)
                {
                    sb.Append(' ', 10).Append("\"bundle\": {\n");
                    Field(sb, 12, "url", Json.Write(b.Url), false);
                    Field(sb, 12, "sha256", Json.Write(b.Sha256), false);
                    Field(sb, 12, "size", b.Size.ToString(CultureInfo.InvariantCulture), true);
                    sb.Append(' ', 10).Append("},\n");
                }
                Field(sb, 10, "notes", Json.Write(v.Notes), true);
                sb.Append("        }");
            }
            sb.Append("\n      ]\n    }");
        }
        sb.Append(entries.Count == 0 ? "]\n}\n" : "\n  ]\n}\n");
        return sb.ToString();
    }

    private static void Field(StringBuilder sb, int indent, string key, string value, bool last) =>
        sb.Append(' ', indent).Append('"').Append(key).Append("\": ").Append(value).Append(last ? "\n" : ",\n");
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
