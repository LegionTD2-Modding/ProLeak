using System.IO;

namespace ProLeak.Game;

public sealed class GamePaths
{
    public const string PythonDllName = "python312.dll";

    public GamePaths(string gameRoot)
    {
        GameRoot = gameRoot;
        Root = Path.Combine(gameRoot, "ProLeak");
        PythonDir = Path.Combine(Root, "python");
        PythonDll = Path.Combine(PythonDir, PythonDllName);
        Lib = Path.Combine(Root, "lib");
        Logs = Path.Combine(Root, "logs");
        GameVersionFile = Path.Combine(gameRoot, "gameversion.txt");
        Managed = Path.Combine(gameRoot, "Legion TD 2_Data", "Managed");
        Maps = Path.Combine(gameRoot, "Legion TD 2_Data", "StreamingAssets", "Maps");
    }

    public string GameRoot { get; }
    public string Root { get; }
    public string PythonDir { get; }
    public string PythonDll { get; }
    public string Lib { get; }
    public string Logs { get; }
    public string GameVersionFile { get; }
    /// <summary>The game's own assemblies.</summary>
    public string Managed { get; }
    /// <summary>The game's maps, one zip archive each.</summary>
    public string Maps { get; }
}
