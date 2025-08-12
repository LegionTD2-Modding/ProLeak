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
    }

    public string GameRoot { get; }
    public string Root { get; }
    public string PythonDir { get; }
    public string PythonDll { get; }
    public string Lib { get; }
    public string Logs { get; }
    public string GameVersionFile { get; }
}
