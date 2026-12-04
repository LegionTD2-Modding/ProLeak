using System.Collections.Generic;
using System.Text.RegularExpressions;
using ProLeak.Core.Versioning;

namespace ProLeak.Core.Manifest;

public sealed class Dependency
{
    public Dependency(string id, SemVerRange range)
    {
        Id = id;
        Range = range;
    }

    public string Id { get; }
    public SemVerRange Range { get; }
}

public sealed class ManifestError
{
    public ManifestError(string field, string reason)
    {
        Field = field;
        Reason = reason;
    }

    public string Field { get; }
    public string Reason { get; }
    public override string ToString() => $"{Field}: {Reason}";
}

public sealed class PluginManifest
{
    public static readonly Regex IdPattern = new("^[a-z0-9]+([.-][a-z0-9]+)*$", RegexOptions.CultureInvariant);
    public const int MaxIdLength = 64;
    /// <summary>The id ProLeak uses for its own logs, UI and ownership.</summary>
    public const string ReservedId = ProLeak.Core.Logging.LogHub.CoreSource;

    public PluginManifest(string id, string name, SemVer version, string author, string description,
        SemVerRange coreRange, string entry, IReadOnlyList<Dependency> depends, string? updateGithub,
        IReadOnlyList<SettingSpec> settings, string? icon = null, string? card = null)
    {
        Icon = icon;
        Card = card;
        Id = id;
        Name = name;
        Version = version;
        Author = author;
        Description = description;
        CoreRange = coreRange;
        Entry = entry;
        Depends = depends;
        UpdateGithub = updateGithub;
        Settings = settings;
    }

    public string Id { get; }
    public string Name { get; }
    public SemVer Version { get; }
    public string Author { get; }
    public string Description { get; }
    public SemVerRange CoreRange { get; }

    /// <summary>
    /// Whether the plugin runs on ProLeak <paramref name="core"/>: its <see cref="CoreRange"/>
    /// includes the release <paramref name="core"/> leads to, so a build such as 0.3.2-dev runs
    /// the plugins that need 0.3.2.
    /// </summary>
    public bool RunsOn(SemVer core) => CoreRange.Includes(core.Release);
    public string Entry { get; }
    public IReadOnlyList<Dependency> Depends { get; }
    public string? UpdateGithub { get; }
    public IReadOnlyList<SettingSpec> Settings { get; }
    /// <summary>The plugin's picture: a PNG or JPG in its folder, by its path there; null without one.</summary>
    public string? Icon { get; }
    /// <summary>The picture of its modes' cards: a PNG or JPG in its folder, by its path there; null without one.</summary>
    public string? Card { get; }

    /// <summary>
    /// <c>icon</c> and <c>card</c>: a path inside the plugin folder (folders split by <c>/</c>, no
    /// <c>..</c>) to a PNG or JPG.
    /// </summary>
    public static readonly Regex PicturePattern = new(@"^(?!.*(^|/)\.\.?(/|$))[A-Za-z0-9_][A-Za-z0-9_./-]*\.(png|jpg|jpeg)$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>An icon may be this large.</summary>
    public const long MostIconBytes = 512 * 1024;
}

public sealed class ManifestResult
{
    public ManifestResult(PluginManifest? manifest, IReadOnlyList<ManifestError> errors)
    {
        Manifest = manifest;
        Errors = errors;
    }

    public PluginManifest? Manifest { get; }
    public IReadOnlyList<ManifestError> Errors { get; }
}
