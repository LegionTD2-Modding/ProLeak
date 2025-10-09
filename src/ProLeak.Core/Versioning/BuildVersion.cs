using System.Linq;
using System.Reflection;

namespace ProLeak.Core.Versioning;

/// <summary>The version an assembly was built as (<c>-p:Version=...</c>, else Directory.Build.props).</summary>
public static class BuildVersion
{
    public static SemVer Of(Assembly assembly)
    {
        var text = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        return SemVer.Parse(text.Split('+').First());
    }
}
