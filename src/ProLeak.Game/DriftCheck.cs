using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ProLeak.Core.Drift;

namespace ProLeak.Game;

/// <summary>
/// The running game against the surface ProLeak was built for: the game's assembly files are
/// hashed, and only when one differs are its recorded members and messages fingerprinted again.
/// </summary>
internal static class DriftCheck
{
    /// <param name="managed">The game's Managed folder.</param>
    /// <param name="loaded">The loaded game assembly of a name, or null.</param>
    public static DriftReport Run(string managed, string running, Func<string, Assembly?> loaded)
    {
        var built = SurfaceFile.Embedded("assemblies.json") ?? new SurfaceFile("unknown");
        var hashes = built.Assemblies.Keys.ToDictionary(k => k, k => DriftReport.HashFile(Path.Combine(managed, k)), StringComparer.Ordinal);
        RunningFiles = hashes.Where(kv => kv.Value != null).ToDictionary(kv => kv.Key, kv => kv.Value!, StringComparer.Ordinal);
        return DriftReport.Compare(built, () => SurfaceFile.Embedded("fingerprints.json") ?? new SurfaceFile(built.Game), running, hashes,
            m => loaded(m.Assembly) is { } a && SurfaceScan.Find(a, m) is { } member ? SurfaceScan.Describe(member, Array.Empty<string>()).Print : null,
            MessageFormat.PrintIn(loaded("Natives")));
    }

    /// <summary>The running game's assembly hashes, from the last check (a recording stamps them).</summary>
    public static IReadOnlyDictionary<string, string> RunningFiles { get; private set; } = new Dictionary<string, string>();

    /// <summary>A loaded assembly by name, in this process.</summary>
    public static Assembly? Loaded(string name) => AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == name);
}
