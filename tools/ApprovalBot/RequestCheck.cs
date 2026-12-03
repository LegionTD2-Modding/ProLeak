using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProLeak.Core.Distribution;
using ProLeak.Core.Manifest;
using YamlDotNet.RepresentationModel;

namespace ProLeak.ApprovalBot;

/// <summary>What a passed request changes in the registry.</summary>
internal enum Change
{
    /// <summary>Lists a plugin.</summary>
    NewPlugin,
    /// <summary>Adds a version to a listed plugin.</summary>
    Update,
    /// <summary>Changes only the listed plugin's description.</summary>
    Description,
    /// <summary>Matches the listed plugin: nothing to change.</summary>
    Unchanged,
}

/// <summary>
/// A request that passed every check: the repository under its current name, the plugin's id,
/// its manifest at the commit, what it changes, and the notes it ships with.
/// </summary>
internal sealed record Checked(string Repo, string Id, PluginManifest Manifest, Change Kind, string Notes);

/// <summary>Everything the bot checks before a maintainer is asked to look at a request.</summary>
internal static class RequestCheck
{
    public const string FirstNotes = "First approved version.";

    /// <summary>
    /// Checks <paramref name="r"/>, made in issue <paramref name="issue"/>, against GitHub and the
    /// registry <paramref name="all"/>: the passed request, or every problem found. Only the
    /// repository's owner may request it, unless <paramref name="author"/> may request any
    /// repository (<paramref name="anyOwner"/>: a reviewer or a maintainer), and a request that
    /// once passed stays on its repository, <paramref name="ownRepo"/>.
    /// </summary>
    public static async Task<(Checked? Ok, IReadOnlyList<string> Problems)> Run(Request r, int issue, string author, bool anyOwner, string? ownRepo,
        IReadOnlyList<RegistryEntry> all, IGitHubReader gh)
    {
        var problems = new List<string>();
        var repo = await gh.CanonicalRepo(r.Repo);
        if (repo == null) { return (null, new[] { $"{RequestForm.RepositoryField}: {r.Repo} does not exist or is not public" }); }
        var owner = repo.Split('/')[0];
        if (!anyOwner && !Same(owner, author))
        {
            return (null, new[] { $"{RequestForm.RepositoryField}: {repo} belongs to {owner}; only {owner} can request it" });
        }
        if (ownRepo != null && !Same(await gh.CanonicalRepo(ownRepo) ?? ownRepo, repo))
        {
            return (null, new[] { $"{RequestForm.RepositoryField}: this request is for {ownRepo} and cannot move to {repo}; put {ownRepo} back, or open a new request for {repo}" });
        }
        if (!await gh.CommitExists(repo, r.Commit))
        {
            return (null, new[] { $"{RequestForm.CommitField}: {r.Commit} is not in {repo}" });
        }
        var tag = "v" + r.Version;
        var tagged = await gh.TagCommit(repo, tag);
        if (tagged == null) { problems.Add($"{RequestForm.VersionField}: {repo} has no tag {tag}; tag the commit {Short(r.Commit)} as {tag}"); }
        else if (tagged != r.Commit) { problems.Add($"{RequestForm.VersionField}: tag {tag} points at {Short(tagged)}, not at {Short(r.Commit)}"); }

        // The plugin this request already listed keeps its id, whatever its repository or author is called now.
        var own = all.FirstOrDefault(e => e.Issue == issue || (e.Issue == null && Same(e.Repo, repo)));
        var manifest = await Manifest(gh, repo, r, own.Id, problems);
        if (manifest != null && manifest.Icon != null)
        {
            var icon = await gh.FileAt(repo, r.Commit, manifest.Icon);
            if (icon == null || !PluginIcon.IsPicture(icon))
            {
                problems.Add($"Icon: {manifest.Icon} is missing at the commit, or not a PNG or JPG of at most {PluginManifest.MostIconBytes / 1024} KB");
            }
        }
        if (await ArchiveProblem(gh, repo, r.Commit) is { } archive) { problems.Add("Archive: " + archive); }
        if (manifest == null) { return (null, problems); }

        var id = own.Id ?? PluginId.From(manifest.Author, repo.Split('/')[1]);
        RegistryEntry? listed = all.Any(e => e.Id == id) ? all.First(e => e.Id == id) : null;
        var sameRepo = all.FirstOrDefault(e => Same(e.Repo, repo));
        if (sameRepo.Id != null && sameRepo.Id != id) { problems.Add($"{RequestForm.RepositoryField}: {repo} is already listed as {sameRepo.Id}"); }
        var kind = Change.NewPlugin;
        if (listed is { } entry)
        {
            var ours = entry.Issue == issue || (entry.Issue == null && Same(entry.Repo, repo));
            if (!ours)
            {
                problems.Add($"{id} is already listed" + (entry.Issue is { } n ? $" through #{n}" : $" from {entry.Repo}"));
            }
            else if (!Same(await gh.CanonicalRepo(entry.Repo) ?? entry.Repo, repo))
            {
                problems.Add($"{RequestForm.RepositoryField}: {id} is listed from {entry.Repo}; an update cannot move it to {repo}");
            }
            else if (r.Commit == entry.Latest.Commit && r.Version.Equals(entry.Latest.Version))
            {
                kind = r.Description == entry.Description ? Change.Unchanged : Change.Description;
            }
            else
            {
                kind = Change.Update;
                await UpdateProblems(gh, entry, repo, r, problems);
            }
        }
        if (problems.Count > 0) { return (null, problems); }
        var notes = r.Notes.Length > 0 ? r.Notes : FirstNotes;
        return (new Checked(repo, id, manifest, kind, notes), problems);
    }

    private static string Short(string sha) => sha.Length > 7 ? sha.Substring(0, 7) : sha;

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    // plugin.yml at the commit, read by ProLeak's own parser; its version must be the request's, and its
    // id the one the plugin is listed under (listedId), or for a new plugin its author and repository.
    private static async Task<PluginManifest?> Manifest(IGitHubReader gh, string repo, Request r, string? listedId, List<string> problems)
    {
        var bytes = await gh.FileAt(repo, r.Commit, "plugin.yml");
        if (bytes == null) { problems.Add($"plugin.yml: the commit {Short(r.Commit)} has no plugin.yml at the repository's root"); return null; }
        var yml = Encoding.UTF8.GetString(bytes);
        var parsed = ManifestParser.Parse(yml, TopScalar(yml, "id") ?? "");
        if (parsed.Manifest is not { } m)
        {
            problems.Add("plugin.yml: " + string.Join("; ", parsed.Errors.Select(e => e.ToString())));
            return null;
        }
        if (!m.Version.Equals(r.Version)) { problems.Add($"{RequestForm.VersionField}: plugin.yml says version {m.Version}, the request {r.Version}"); }
        if (listedId != null)
        {
            if (m.Id != listedId) { problems.Add($"plugin.yml id must stay {listedId}, the id the plugin is listed under, not {m.Id}"); }
            return m;
        }
        var id = PluginId.From(m.Author, repo.Split('/')[1]);
        if (m.Id != id) { problems.Add($"plugin.yml id must be {id} (its author, then the repository's name), not {m.Id}"); }
        return m;
    }

    // A top-level scalar of a YAML document, or null.
    private static string? TopScalar(string yml, string key)
    {
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(yml));
            return stream.Documents.Count > 0 && stream.Documents[0].RootNode is YamlMappingNode map &&
                map.Children.TryGetValue(new YamlScalarNode(key), out var node) && node is YamlScalarNode s ? s.Value : null;
        }
        catch (YamlDotNet.Core.YamlException) { return null; }
    }

    // The archive ProLeak would install, extracted as ProLeak extracts it, then deleted.
    private static async Task<string?> ArchiveProblem(IGitHubReader gh, string repo, string commit)
    {
        var zip = await gh.ArchiveAt(repo, commit);
        if (zip == null) { return $"the source archive at {Short(commit)} could not be downloaded, or is larger than {Archive.MaxBytes / (1024 * 1024)} MB"; }
        var dest = Path.Combine(Path.GetTempPath(), "proleak-approval-" + Guid.NewGuid().ToString("N"));
        try
        {
            var result = Archive.Extract(new MemoryStream(zip, false), dest, true, Archive.PluginFiles, Archive.MaxEntries, Archive.MaxBytes);
            return result.Error;
        }
        catch (InvalidDataException e) { return "not a valid zip (" + e.Message + ")"; }
        finally
        {
            if (Directory.Exists(dest)) { Directory.Delete(dest, true); }
        }
    }

    // An update: a higher version at a new commit, notes, and every approved (commit, version) pair still as
    // approved in repo, the listed repository under its current name.
    private static async Task UpdateProblems(IGitHubReader gh, RegistryEntry entry, string repo, Request r, List<string> problems)
    {
        foreach (var used in entry.Versions.Where(v => v.Commit == r.Commit))
        {
            problems.Add($"{RequestForm.CommitField}: {Short(r.Commit)} is already approved as v{used.Version}; an update needs a new commit");
        }
        var last = entry.Latest.Version;
        if (r.Version <= last) { problems.Add($"{RequestForm.VersionField}: an update must be higher than {last}, the last approved version"); }
        if (r.Notes.Length == 0) { problems.Add($"{RequestForm.NotesField}: an update must say what it changes; players see it when it installs"); }
        foreach (var v in entry.Versions)
        {
            var tag = "v" + v.Version;
            if (!await gh.CommitExists(repo, v.Commit) || await gh.TagCommit(repo, tag) != v.Commit)
            {
                problems.Add($"{tag} must still point at {Short(v.Commit)}, the commit approved for {v.Version}; restore it first");
            }
        }
    }
}
