using System;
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
        IReadOnlyList<SettingSpec> settings, IReadOnlyList<string>? requires = null)
    {
        Requires = requires ?? Array.Empty<string>();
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
    public string Entry { get; }
    public IReadOnlyList<Dependency> Depends { get; }
    public string? UpdateGithub { get; }
    public IReadOnlyList<SettingSpec> Settings { get; }
    /// <summary>Events, actions and ProLeak features the plugin cannot run without (<c>requires:</c>).</summary>
    public IReadOnlyList<string> Requires { get; }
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
