using System.Linq;
using System.Reflection;

namespace ProLeak.Core.Versioning;

/// <summary>
/// The version an assembly was built as: the <c>-p:Version=...</c> a release or a deploy passes,
/// else the SDK's default 1.0.0.
/// </summary>
public static class BuildVersion
{
    public static SemVer Of(Assembly assembly)
    {
        var text = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        return SemVer.Parse(text.Split('+').First());
    }

    /// <summary>When the assembly was built (its BuildTime metadata, UTC yyyyMMddHHmm), or empty.</summary>
    public static string TimeOf(Assembly assembly) =>
        assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "BuildTime")?.Value ?? "";
}
