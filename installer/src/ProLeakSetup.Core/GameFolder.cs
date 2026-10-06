using System.IO;
using System.Text.RegularExpressions;

namespace ProLeakSetup.Core;

/// <summary>Where Legion TD 2 is installed: the Steam library that holds it.</summary>
public static class GameFolder
{
    public const string Exe = "Legion TD 2.exe";

    private static readonly Regex LibraryPath = new("\"path\"\\s+\"([^\"]+)\"", RegexOptions.CultureInvariant);

    /// <summary>Where Steam keeps its libraries list on Linux, under the home folder <paramref name="home"/> (native, the older link, Flatpak).</summary>
    public static string[] LinuxSteamRoots(string home) => new[]
    {
        Path.Combine(home, ".steam", "steam"), Path.Combine(home, ".local", "share", "Steam"),
        Path.Combine(home, ".var", "app", "com.valvesoftware.Steam", ".local", "share", "Steam"),
    };

    /// <summary>Whether <paramref name="dir"/> is the game's folder.</summary>
    public static bool IsGame(string? dir) => !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, Exe));

    /// <summary>
    /// The game's folder in one of the libraries Steam (at <paramref name="steamPath"/>) lists in its
    /// <c>libraryfolders.vdf</c>, or null.
    /// </summary>
    public static string? Find(string? steamPath)
    {
        if (string.IsNullOrEmpty(steamPath)) { return null; }
        var vdf = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(vdf)) { return null; }
        foreach (Match m in LibraryPath.Matches(File.ReadAllText(vdf)))
        {
            var library = m.Groups[1].Value.Replace("\\\\", "\\");
            var dir = Path.Combine(library, "steamapps", "common", "Legion TD 2");
            if (IsGame(dir)) { return dir; }
        }
        return null;
    }
}
