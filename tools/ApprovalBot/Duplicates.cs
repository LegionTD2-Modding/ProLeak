using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Distribution;

namespace ProLeak.ApprovalBot;

/// <summary>An issue of the registry repository: its number, who opened it, its first post, its labels, whether it is open and its title.</summary>
internal sealed record IssueSummary(int Number, string Author, string Body, IReadOnlyList<string> Labels, bool Open = true, string Title = "");

/// <summary>Finds the request that already holds a plugin's repository: each repository has one request.</summary>
internal static class Duplicates
{
    /// <summary>
    /// The request that holds <paramref name="repo"/> (also known as <paramref name="canonical"/>, its
    /// current name) before issue <paramref name="issue"/>: an earlier request naming it, opened by
    /// its owner or by someone who <paramref name="mayRequestAny"/> repository, or the request the
    /// registry lists it through. Null when there is none.
    /// </summary>
    public static int? Of(int issue, string repo, string? canonical, IEnumerable<IssueSummary> issues, IReadOnlyList<RegistryEntry> all,
        Func<string, bool> mayRequestAny)
    {
        bool Named(string? other) =>
            other != null && (string.Equals(other, repo, StringComparison.OrdinalIgnoreCase) || string.Equals(other, canonical, StringComparison.OrdinalIgnoreCase));
        var owner = (canonical ?? repo).Split('/')[0];

        var earlier = issues
            .Where(i => i.Number < issue && (string.Equals(i.Author, owner, StringComparison.OrdinalIgnoreCase) || mayRequestAny(i.Author))
                && !i.Labels.Contains(BotLabels.Duplicate, StringComparer.OrdinalIgnoreCase) && Named(RequestForm.RepoOf(i.Body)))
            .Select(i => i.Number);
        var listed = all.Where(e => e.Issue is { } n && n != issue && Named(e.Repo)).Select(e => e.Issue!.Value);
        var first = earlier.Concat(listed).DefaultIfEmpty(0).Min();
        return first > 0 ? first : null;
    }
}
