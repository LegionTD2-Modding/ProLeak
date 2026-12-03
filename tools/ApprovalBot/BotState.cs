using System.Collections.Generic;

namespace ProLeak.ApprovalBot;

/// <summary>Where a request stands.</summary>
internal enum Phase
{
    /// <summary>Nothing read yet.</summary>
    New,
    /// <summary>A pull request waits for a maintainer.</summary>
    Pending,
    /// <summary>The checks failed, or a maintainer asked for changes.</summary>
    Changes,
    /// <summary>Listed, nothing pending.</summary>
    Approved,
    /// <summary>A maintainer closed the issue or the pull request: final.</summary>
    Unapproved,
    /// <summary>The author closed the issue.</summary>
    Withdrawn,
    /// <summary>Another request already holds the plugin's repository; the issue is closed.</summary>
    Duplicate,
}

/// <summary>One line of a request's history: what happened, and the links that show it.</summary>
internal sealed record HistoryLine(string Date, string Text, string? CommentUrl, int? Pr, string? PrUrl, string? ReviewUrl);

/// <summary>What the bot remembers about one request, kept in its status comment.</summary>
internal sealed class BotState
{
    public Phase Phase = Phase.New;
    public bool Listed;
    public string? ListedVersion;
    public int? OpenPr;
    public int PrCount;
    // The request fields last read; an edit that leaves them as they were changes nothing.
    public string? Key;
    public string? Id;
    // The name the issue shows: the approved one once listed, the requested one until then.
    public string? Name;
    // The name in plugin.yml at the requested commit.
    public string? PendingName;
    public string? Repo;
    public string? PendingVersion;
    public Change? PendingChange;
    public string? ApprovedBy;
    public int? DuplicateOf;
    public List<HistoryLine> History = new();

    public BotState Copy() => new()
    {
        Phase = Phase, Listed = Listed, ListedVersion = ListedVersion, OpenPr = OpenPr, PrCount = PrCount, Key = Key, Id = Id,
        Name = Name, PendingName = PendingName, Repo = Repo, PendingVersion = PendingVersion, PendingChange = PendingChange, ApprovedBy = ApprovedBy, DuplicateOf = DuplicateOf,
        History = new List<HistoryLine>(History),
    };

    public bool Final => Phase is Phase.Unapproved or Phase.Withdrawn or Phase.Duplicate;
}

/// <summary>The labels the bot sets; any other label on an issue or a pull request is left alone.</summary>
internal static class BotLabels
{
    public const string Pending = "Pending review";
    public const string Approved = "Approved";
    public const string UpdatePending = "Update pending review";
    public const string Changes = "Changes required";
    public const string Unapproved = "Unapproved";
    public const string Withdrawn = "Withdrawn";
    public const string NewPlugin = "New plugin";
    public const string PluginUpdate = "Plugin update";
    public const string DescriptionChange = "Description change";
    public const string Duplicate = "Duplicate";

    public static readonly string[] Issue = { Pending, Approved, UpdatePending, Changes, Unapproved, Withdrawn, Duplicate };

    /// <summary>The labels of a request that ended: nothing it receives changes it.</summary>
    public static readonly string[] Final = { Unapproved, Withdrawn, Duplicate };
    public static readonly string[] Pr = { NewPlugin, PluginUpdate, DescriptionChange };
}
