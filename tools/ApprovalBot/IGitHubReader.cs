using System.Threading.Tasks;

namespace ProLeak.ApprovalBot;

/// <summary>What the checks read from GitHub about a plugin's repository.</summary>
internal interface IGitHubReader
{
    /// <summary>The repository's current <c>owner/name</c>, or null when it is missing or private.</summary>
    Task<string?> CanonicalRepo(string repo);

    Task<bool> CommitExists(string repo, string sha);

    /// <summary>The commit a tag points at (an annotated tag peeled), or null when there is no such tag.</summary>
    Task<string?> TagCommit(string repo, string tag);

    /// <summary>A file at a commit, or null when it is missing or too large.</summary>
    Task<byte[]?> FileAt(string repo, string sha, string path);

    /// <summary>The repository's source archive at a commit, or null when it cannot be read or is too large.</summary>
    Task<byte[]?> ArchiveAt(string repo, string sha);
}
