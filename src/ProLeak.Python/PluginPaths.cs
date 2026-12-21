using System.IO;

namespace ProLeak.Python;

public sealed class PluginPaths
{
    public PluginPaths(string root)
    {
        Root = root;
        Plugins = Path.Combine(root, "plugins");
        Config = Path.Combine(root, "config");
        Data = Path.Combine(root, "data");
        Logs = Path.Combine(root, "logs");
        Cache = Path.Combine(root, "cache");
    }

    public string Root { get; }
    public string Plugins { get; }
    public string Config { get; }
    public string Data { get; }
    public string Logs { get; }
    public string Cache { get; }
    public string CoreConfigPath => Path.Combine(Config, "proleak.yml");
    public string SettingsPath(string id) => Path.Combine(Config, id + ".yml");

    /// <summary>Where the values of a plugin's mode's options are kept between games.</summary>
    public string ModeOptionsPath(string id, string mode) => Path.Combine(Config, id + ".mode." + mode + ".yml");

    public void EnsureCreated()
    {
        foreach (var d in new[] { Plugins, Config, Data, Logs, Cache }) { Directory.CreateDirectory(d); }
    }
}
