using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ProLeak.Core.Drift;
using ProLeak.Core.Hooks;

namespace ProLeak.Game;

/// <summary>
/// The one place ProLeak reaches the game by name: entries of <see cref="Surface"/> in the loaded
/// game assemblies, the hook table's targets, and type names a plugin passes to the advanced API.
/// </summary>
internal static class GameSurface
{
    private static Assembly? Loaded(string name) =>
        AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == name);

    /// <summary>The entry's declaring type in the loaded game; null when the game has none.</summary>
    public static Type? Type(string id)
    {
        var assembly = Loaded(Surface.Entry(id).Assembly);
        return assembly == null ? null : Surface.TypeIn(assembly, id);
    }

    public static FieldInfo? Field(string id) => Type(id) is { } t ? Surface.Field(t, id) : null;

    public static PropertyInfo? Property(string id) => Type(id) is { } t ? Surface.Property(t, id) : null;

    public static MethodInfo? Method(string id) => Type(id) is { } t ? Surface.Method(t, id) : null;

    /// <summary>A type by its full name, for names the hook table or a plugin supplies.</summary>
    public static Type? ByName(string typeName) => AccessTools.TypeByName(typeName);

    /// <summary>A hook target's method: the only one of its name, or the overload its parameters name.</summary>
    public static MethodInfo? Hook(HookTarget target) => SurfaceScan.Hook(target, ByName);
}
