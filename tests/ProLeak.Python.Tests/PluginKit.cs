using System;
using System.IO;

namespace ProLeak.Python.Tests;

/// <summary>Writes plugin folders the way a user installs them.</summary>
public static class PluginKit
{
    public static string Write(string pluginsDir, string id, string main, string? manifestExtra = null,
        string version = "1.0.0", string core = ">=0.1,<0.2")
    {
        var dir = Path.Combine(pluginsDir, id);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "plugin.yml"),
            $"id: {id}\nname: {id}\nversion: {version}\nauthor: test\nproleak: \"{core}\"\n{manifestExtra ?? ""}");
        File.WriteAllText(Path.Combine(dir, "main.py"), main);
        return dir;
    }

    public static string UniqueId(string stem) => $"t{Guid.NewGuid().ToString("N").Substring(0, 8)}.{stem}";
}
