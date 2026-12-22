using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

namespace ProLeak.Game.Tests;

// The installed game's assemblies for one test, in a context of their own. Two rules keep the tests
// independent of the order they run in:
// - Its folders come before the default context, where some tests load the game's Natives.dll for
//   good. A context without a Load of its own binds to that copy, whose other references then fail.
// - It is never unloaded. GameSurface finds the game by assembly name among all those loaded, and
//   in an unloading context every type that needs another assembly fails.
internal sealed class InstalledGame : AssemblyLoadContext
{
    private readonly string[] _dirs;

    public InstalledGame(string name, params string[] dirs) : base(name) => _dirs = dirs;

    // A NuGet packages folder, searched last: what the built plugin references besides the game.
    public string? Packages { get; init; }

    protected override Assembly? Load(AssemblyName name)
    {
        // The framework is this runtime's.
        if (name.Name is null or "mscorlib" or "netstandard" || name.Name.StartsWith("System", StringComparison.Ordinal)) { return null; }
        var path = _dirs.Select(d => Path.Combine(d, name.Name + ".dll")).FirstOrDefault(File.Exists);
        if (path == null && Directory.Exists(Packages))
        {
            path = Directory.EnumerateFiles(Packages, name.Name + ".dll", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal).FirstOrDefault();
        }
        return path == null ? null : LoadFromAssemblyPath(path);
    }
}
