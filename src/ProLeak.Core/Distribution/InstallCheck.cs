using System;
using System.Linq;
using ProLeak.Core.Manifest;
using ProLeak.Core.Versioning;

namespace ProLeak.Core.Distribution;

/// <summary>Decides whether a downloaded plugin release may be installed.</summary>
public static class InstallCheck
{
    /// <summary>
    /// The approved version's manifest, or the reason it cannot be installed: an invalid
    /// <c>plugin.yml</c>, an id other than the registry's, a version other than the approved one,
    /// an <c>update.github</c> other than the registry's repo, or a <c>proleak:</c> range that
    /// excludes <paramref name="core"/>.
    /// </summary>
    public static (PluginManifest? Manifest, string? Reason) Check(string? pluginYml, RegistryEntry entry, RegistryVersion version, SemVer core)
    {
        if (pluginYml == null) { return (null, "the approved commit has no plugin.yml"); }
        var parsed = ManifestParser.Parse(pluginYml, entry.Id);
        if (parsed.Manifest == null)
        {
            return (null, "plugin.yml: " + string.Join("; ", parsed.Errors.Select(e => e.ToString())));
        }
        var m = parsed.Manifest;
        if (m.Id != entry.Id) { return (null, $"plugin.yml id {m.Id} is not the registry's {entry.Id}"); }
        if (!version.Version.Equals(m.Version))
        {
            return (null, $"plugin.yml {m.Version} is not the approved {version.Version}");
        }
        if (m.UpdateGithub != null && !string.Equals(m.UpdateGithub, entry.Repo, StringComparison.OrdinalIgnoreCase))
        {
            return (null, $"plugin.yml update.github {m.UpdateGithub} is not the registry's {entry.Repo}");
        }
        if (!m.CoreRange.Includes(core)) { return (null, $"needs ProLeak {m.CoreRange}"); }
        return (m, null);
    }
}
