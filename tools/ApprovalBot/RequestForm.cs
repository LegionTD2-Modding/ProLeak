using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ProLeak.Core.Distribution;
using ProLeak.Core.Versioning;

namespace ProLeak.ApprovalBot;

/// <summary>What an approval request asks for: one version of one plugin, at one commit.</summary>
internal sealed record Request(string Repo, string Commit, SemVer Version, string Description, string Notes);

/// <summary>Reads the request form's answers from an issue's first post, as GitHub writes them.</summary>
internal static class RequestForm
{
    public const string RepositoryField = "Repository";
    public const string CommitField = "Commit";
    public const string VersionField = "Version";
    public const string DescriptionField = "Description";
    public const string NotesField = "What this version changes";
    public const string ChecklistField = "Checklist";
    public const int MostDescriptionChars = 200;
    public const int MostNotesChars = 2000;

    private const string NoResponse = "_No response_";
    private static readonly Regex Heading = new(@"^### (.+?)\s*$", RegexOptions.Multiline | RegexOptions.CultureInvariant);
    private static readonly Regex GitHubUrl = new(@"^https?://(www\.)?github\.com/(?<repo>[^/?#]+/[^/?#]+?)(\.git)?/*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The request, or none and every problem found (each starts with the field's name).</summary>
    public static (Request? Request, IReadOnlyList<string> Problems) Parse(string body)
    {
        var fields = Fields(body);
        var problems = new List<string>();
        var repo = Repo(Field(fields, RepositoryField), problems);
        var commit = Field(fields, CommitField).ToLowerInvariant();
        if (commit.Length == 0) { problems.Add($"{CommitField}: missing"); }
        else if (!Registry.CommitPattern.IsMatch(commit)) { problems.Add($"{CommitField}: '{commit}' is not the full 40-character hash of a commit"); }
        var versionText = Field(fields, VersionField);
        if (versionText.StartsWith("v", StringComparison.OrdinalIgnoreCase)) { versionText = versionText.Substring(1); }
        SemVer version = default;
        if (versionText.Length == 0) { problems.Add($"{VersionField}: missing"); }
        else if (!SemVer.TryParse(versionText, out version)) { problems.Add($"{VersionField}: '{versionText}' is not a version such as 1.2.0"); }
        var rawDescription = Field(fields, DescriptionField);
        var description = Quote.Plain(rawDescription);
        if (description.Length == 0) { problems.Add($"{DescriptionField}: missing"); }
        else if (rawDescription.Contains('\n')) { problems.Add($"{DescriptionField}: one line only"); }
        else if (description.Length > MostDescriptionChars) { problems.Add($"{DescriptionField}: at most {MostDescriptionChars} characters"); }
        if (Field(fields, NotesField).Length > MostNotesChars) { problems.Add($"{NotesField}: at most {MostNotesChars} characters"); }
        if (fields.TryGetValue(ChecklistField, out var checklist) && checklist.Contains("- [ ]")) { problems.Add($"{ChecklistField}: every box must be ticked"); }
        if (problems.Count > 0) { return (null, problems); }
        return (new Request(repo!, commit, version, description, Field(fields, NotesField)), problems);
    }

    /// <summary>The repository a request names, or null when it names none.</summary>
    public static string? RepoOf(string body)
    {
        var text = Field(Fields(body), RepositoryField);
        return text.Length == 0 ? null : Repo(text, new List<string>());
    }

    // Each "### Heading" and the text under it, trimmed, with "_No response_" as empty.
    private static Dictionary<string, string> Fields(string body)
    {
        var text = body.Replace("\r\n", "\n");
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var heads = Heading.Matches(text).Cast<Match>().ToList();
        for (var i = 0; i < heads.Count; i++)
        {
            var start = heads[i].Index + heads[i].Length;
            var end = i + 1 < heads.Count ? heads[i + 1].Index : text.Length;
            var value = text.Substring(start, end - start).Trim();
            fields[heads[i].Groups[1].Value.Trim()] = value == NoResponse ? "" : value;
        }
        return fields;
    }

    private static string Field(Dictionary<string, string> fields, string name) => fields.TryGetValue(name, out var v) ? v : "";

    private static string? Repo(string text, List<string> problems)
    {
        if (text.Length == 0) { problems.Add($"{RepositoryField}: missing"); return null; }
        var url = GitHubUrl.Match(text);
        var repo = url.Success ? url.Groups["repo"].Value : text.TrimEnd('/');
        if (repo.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) { repo = repo.Substring(0, repo.Length - 4); }
        if (!Registry.ValidRepo(repo)) { problems.Add($"{RepositoryField}: '{text}' is not a GitHub repository (owner/name or its URL)"); return null; }
        return repo;
    }
}

/// <summary>A plugin's registry id: its author and its repository's name.</summary>
internal static class PluginId
{
    private static readonly Regex Other = new("[^a-z0-9]+", RegexOptions.CultureInvariant);

    /// <summary><c>author.name</c>, lowercased, each run of other characters turned into one <c>-</c>, trimmed.</summary>
    public static string From(string author, string repoName) => Slug(author) + "." + Slug(repoName);

    private static string Slug(string text) => Other.Replace(text.ToLowerInvariant(), "-").Trim('-');
}
