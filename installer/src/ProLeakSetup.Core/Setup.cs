using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace ProLeakSetup.Core;

/// <summary>
/// Installs ProLeak and BepInEx 5 into the game's folder, and removes them, as ProLeak's
/// <c>install.ps1</c> does. BepInEx goes in only when the game has no <c>winhttp.dll</c> yet; every
/// file put in place is listed in <c>ProLeak/.installed</c>, so removing takes BepInEx too only when
/// the installer put it there. <c>BepInEx.cfg</c> gets <c>HideManagerGameObject = true</c>, which
/// ProLeak needs, and goes back as it was on removal.
/// </summary>
public static class Setup
{
    private const string Record = "ProLeak/.installed";
    private const string ConfigRecord = "ProLeak/.installed-config";
    private const string Config = "BepInEx/config/BepInEx.cfg";
    private const string Hidden = "HideManagerGameObject = true";
    private const string Shown = "HideManagerGameObject = false";
    // Folders that belong to ProLeak's release: replaced whole on each install.
    private static readonly string[] Owned = { "BepInEx/plugins/ProLeak", "ProLeak/lib", "ProLeak/python" };

    /// <summary>The installed ProLeak's version (X.Y.Z, its assembly's), or null when none is installed.</summary>
    public static string? InstalledVersion(string game)
    {
        var dll = At(game, "BepInEx/plugins/ProLeak/ProLeak.Game.dll");
        if (!File.Exists(dll)) { return null; }
        try { return System.Reflection.AssemblyName.GetAssemblyName(dll).Version?.ToString(3); }
        catch (Exception e) when (e is BadImageFormatException || e is IOException) { return null; }
    }

    /// <summary>Whether ProLeak is installed in the game at <paramref name="game"/>.</summary>
    public static bool Installed(string game) => File.Exists(At(game, Record));

    /// <summary>Whether the game at <paramref name="game"/> holds BepInEx's loader, which Proton loads only with the launch option.</summary>
    public static bool HasLoader(string game) => File.Exists(At(game, "winhttp.dll"));

    /// <summary>Installs (or upgrades) ProLeak from the payload; throws <see cref="InvalidOperationException"/> with why it cannot.</summary>
    public static void Install(string game, Payload payload)
    {
        if (!GameFolder.IsGame(game)) { throw new InvalidOperationException($"{game} is not Legion TD 2's folder"); }
        if (payload.Check() is { } bad) { throw new InvalidOperationException(bad); }
        var bepFiles = new List<string>();
        if (!File.Exists(At(game, "winhttp.dll")))
        {
            Extract(payload.BepInExZip, game);
            // BepInEx came from here, so removing ProLeak removes it too.
            bepFiles.AddRange(Files(payload.BepInExZip));
        }
        else if (Installed(game))
        {
            bepFiles.AddRange(File.ReadAllLines(At(game, Record)).Where(l => !l.StartsWith("BepInEx/plugins/ProLeak/", StringComparison.Ordinal)
                && !l.StartsWith("ProLeak/", StringComparison.Ordinal)));
        }
        var configState = File.Exists(At(game, ConfigRecord)) ? File.ReadAllText(At(game, ConfigRecord)).Trim() : "";
        var config = At(game, Config);
        if (File.Exists(config))
        {
            var lines = File.ReadAllLines(config);
            if (lines.Contains(Shown))
            {
                File.WriteAllLines(config, lines.Select(l => l == Shown ? Hidden : l));
                // A file this installer created stays "created" through upgrades.
                if (configState != "created") { configState = "flipped"; }
            }
        }
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(config)!);
            File.WriteAllText(config, "[Chainloader]\r\n" + Hidden + "\r\n");
            configState = "created";
        }
        foreach (var d in new[] { "ProLeak/plugins", "ProLeak/config" }) { Directory.CreateDirectory(At(game, d)); }
        if (configState.Length > 0) { File.WriteAllText(At(game, ConfigRecord), configState); }
        foreach (var d in Owned) { DeleteDir(At(game, d)); }
        var files = Files(payload.ProLeakZip).Where(f => f.StartsWith("BepInEx/", StringComparison.Ordinal) || f.StartsWith("ProLeak/", StringComparison.Ordinal)).ToList();
        Extract(payload.ProLeakZip, game, files.Contains);
        File.WriteAllLines(At(game, Record), bepFiles.Concat(files));
    }

    /// <summary>Removes what the installer put in place; <paramref name="purge"/> also removes the whole ProLeak folder (plugins and settings).</summary>
    public static void Uninstall(string game, bool purge)
    {
        var configRecord = At(game, ConfigRecord);
        var configState = File.Exists(configRecord) ? File.ReadAllText(configRecord).Trim() : "";
        var config = At(game, Config);
        if (configState == "created") { DeleteFile(config); }
        else if (configState == "flipped" && File.Exists(config))
        {
            File.WriteAllLines(config, File.ReadAllLines(config).Select(l => l == Hidden ? Shown : l));
        }
        DeleteFile(configRecord);
        if (Installed(game))
        {
            var listed = File.ReadAllLines(At(game, Record));
            foreach (var f in listed) { DeleteFile(At(game, f)); }
            DeleteFile(At(game, Record));
            foreach (var d in Owned) { DeleteDir(At(game, d)); }
            var bepinex = At(game, "BepInEx");
            if (listed.Contains("winhttp.dll") && Directory.Exists(bepinex))
            {
                foreach (var dir in Directory.GetDirectories(bepinex, "*", SearchOption.AllDirectories).OrderByDescending(d => d.Length))
                {
                    if (!Directory.EnumerateFileSystemEntries(dir).Any()) { Directory.Delete(dir); }
                }
                if (!Directory.EnumerateFileSystemEntries(bepinex).Any()) { Directory.Delete(bepinex); }
            }
        }
        if (purge) { DeleteDir(At(game, "ProLeak")); }
    }

    private static string At(string game, string relative) => Path.Combine(game, relative.Replace('/', Path.DirectorySeparatorChar));

    // The files of a zip, with forward slashes.
    private static List<string> Files(string zip)
    {
        using var archive = ZipFile.OpenRead(zip);
        return archive.Entries.Where(e => e.Name.Length > 0).Select(e => e.FullName.Replace('\\', '/')).ToList();
    }

    // Extracts the zip's files (those <paramref name="keep"/> takes) into <paramref name="dest"/>,
    // refusing any entry that would land outside it.
    private static void Extract(string zip, string dest, Func<string, bool>? keep = null)
    {
        var root = Path.GetFullPath(dest) + Path.DirectorySeparatorChar;
        using var archive = ZipFile.OpenRead(zip);
        foreach (var entry in archive.Entries)
        {
            var name = entry.FullName.Replace('\\', '/');
            if (entry.Name.Length == 0 || (keep != null && !keep(name))) { continue; }
            var target = Path.GetFullPath(Path.Combine(dest, name.Replace('/', Path.DirectorySeparatorChar)));
            if (!target.StartsWith(root, StringComparison.Ordinal)) { throw new InvalidOperationException($"{Path.GetFileName(zip)}: {name} lies outside the game folder"); }
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            entry.ExtractToFile(target, overwrite: true);
        }
    }

    private static void DeleteFile(string path)
    {
        if (File.Exists(path)) { File.Delete(path); }
    }

    private static void DeleteDir(string path)
    {
        if (Directory.Exists(path)) { Directory.Delete(path, true); }
    }
}
