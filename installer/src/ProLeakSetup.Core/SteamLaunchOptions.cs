using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ProLeakSetup.Core;

/// <summary>
/// The game's launch options in Steam on Linux, where Proton loads BepInEx's <c>winhttp.dll</c>
/// only with <c>WINEDLLOVERRIDES="winhttp=n,b"</c>. Steam keeps them in each account's
/// <c>userdata/&lt;id&gt;/config/localconfig.vdf</c> and writes that file again as it closes, so
/// they change only while Steam is closed.
/// </summary>
public static class SteamLaunchOptions
{
    public const string AppId = "469600";
    public const string Override = "winhttp=n,b";
    public const string Wanted = "WINEDLLOVERRIDES=\"winhttp=n,b\" %command%";
    public const string BackupSuffix = ".proleak-backup";

    private const string Variable = "WINEDLLOVERRIDES=\"";
    private static readonly string[] AppPath = { "UserLocalConfigStore", "Software", "Valve", "Steam", "apps", AppId };

    /// <summary>
    /// What a change did: changed the files, found them as wanted, wrote nothing because Steam
    /// runs, or found no account that has played the game.
    /// </summary>
    public enum Outcome { Changed, Unchanged, SteamRunning, NoEntry }

    /// <summary>
    /// The launch options with the override in them: <paramref name="current"/> as it is when it
    /// already has it, the override added to its <c>WINEDLLOVERRIDES</c>, put before its
    /// <c>%command%</c>, or put before the game's own arguments.
    /// </summary>
    public static string With(string? current)
    {
        var options = (current ?? "").Trim();
        if (options.Length == 0) { return Wanted; }
        if (options.Contains(Override, StringComparison.Ordinal)) { return options; }
        var at = options.IndexOf(Variable, StringComparison.Ordinal);
        if (at >= 0)
        {
            var end = options.IndexOf('"', at + Variable.Length);
            if (end >= 0)
            {
                var listed = options.Substring(at + Variable.Length, end - at - Variable.Length);
                return options.Substring(0, at + Variable.Length) + (listed.Length == 0 ? Override : listed + ";" + Override) + options.Substring(end);
            }
        }
        if (options.Contains("%command%", StringComparison.Ordinal)) { return Variable + Override + "\" " + options; }
        return Wanted + " " + options;
    }

    /// <summary>
    /// The launch options without the override: <paramref name="current"/> as it is when it lacks
    /// it, its <c>WINEDLLOVERRIDES</c> without the override (dropped when that leaves it empty), and
    /// "" for a bare <c>%command%</c>, which is what Steam runs without launch options.
    /// </summary>
    public static string Without(string? current)
    {
        var options = (current ?? "").Trim();
        var at = options.IndexOf(Variable, StringComparison.Ordinal);
        var end = at < 0 ? -1 : options.IndexOf('"', at + Variable.Length);
        if (end < 0) { return options; }
        var listed = options.Substring(at + Variable.Length, end - at - Variable.Length).Split(';');
        var kept = listed.Where(o => o.Trim() != Override).ToArray();
        if (kept.Length == listed.Length) { return options; }
        var rest = kept.Length > 0
            ? options.Substring(0, at + Variable.Length) + string.Join(";", kept) + options.Substring(end)
            : (options.Substring(0, at).TrimEnd() + " " + options.Substring(end + 1).TrimStart()).Trim();
        return rest == "%command%" ? "" : rest;
    }

    /// <summary>The game's launch options in a <c>localconfig.vdf</c> text ("" when it has none), or null when it has no entry for the game.</summary>
    public static string? Current(string vdf)
    {
        var app = Find(Parse(vdf), AppPath);
        if (app == null) { return null; }
        return app.Children.FirstOrDefault(c => IsKey(c, "LaunchOptions") && c.Value != null)?.Value ?? "";
    }

    /// <summary>The text with the game's launch options set to <see cref="With"/> of its own, or null when it has no entry for the game.</summary>
    public static string? Set(string vdf) => Edit(vdf, With);

    /// <summary>The text with the game's launch options set to <see cref="Without"/> of its own, or null when it has no entry for the game.</summary>
    public static string? Unset(string vdf) => Edit(vdf, Without);

    private static string? Edit(string vdf, Func<string?, string> edit)
    {
        var app = Find(Parse(vdf), AppPath);
        if (app == null) { return null; }
        var key = app.Children.FirstOrDefault(c => IsKey(c, "LaunchOptions") && c.Value != null);
        var edited = edit(key?.Value);
        var value = Quote(edited);
        if (key != null) { return vdf.Substring(0, key.ValueStart) + value + vdf.Substring(key.ValueEnd); }
        if (edited.Length == 0) { return vdf; }
        // A line of its own just before the entry's closing brace, one tab deeper.
        var lineStart = vdf.LastIndexOf('\n', app.BlockEnd - 1) + 1;
        var indent = vdf.Substring(lineStart, app.BlockEnd - lineStart);
        if (indent.Trim().Length != 0) { indent = ""; lineStart = app.BlockEnd; }
        return vdf.Substring(0, lineStart) + indent + "\t\"LaunchOptions\"\t\t" + value + "\n" + vdf.Substring(lineStart);
    }

    /// <summary>Each account's <c>localconfig.vdf</c> under the Steam folders of <paramref name="home"/>, each file once.</summary>
    public static IReadOnlyList<string> ConfigFiles(string home)
    {
        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var root in GameFolder.LinuxSteamRoots(home))
        {
            var userdata = Path.Combine(root, "userdata");
            if (!Directory.Exists(userdata)) { continue; }
            foreach (var account in Directory.GetDirectories(userdata).OrderBy(d => d, StringComparer.Ordinal))
            {
                var file = Path.Combine(account, "config", "localconfig.vdf");
                if (File.Exists(file) && seen.Add(Real(file))) { found.Add(file); }
            }
        }
        return found;
    }

    /// <summary>
    /// Whether every account that has played the game already starts it with the override.
    /// False when none has an entry for the game.
    /// </summary>
    public static bool AlreadySet(string home)
    {
        var options = ConfigFiles(home).Select(f => Current(File.ReadAllText(f))).Where(o => o != null).ToList();
        return options.Count > 0 && options.All(o => o!.Contains(Override, StringComparison.Ordinal));
    }

    /// <summary>
    /// Adds the override to the game's launch options in every account that has played it, each
    /// file kept first as <c>localconfig.vdf.proleak-backup</c>. Nothing is written while Steam runs.
    /// </summary>
    public static Outcome Apply(string home, bool steamRunning) => Change(home, steamRunning, With);

    /// <summary>Takes the override out of the game's launch options, as <see cref="Apply"/> puts it in.</summary>
    public static Outcome Remove(string home, bool steamRunning) => Change(home, steamRunning, Without);

    private static Outcome Change(string home, bool steamRunning, Func<string?, string> edit)
    {
        var files = ConfigFiles(home).Select(f => (File: f, Text: File.ReadAllText(f))).Where(f => Current(f.Text) != null).ToList();
        if (files.Count == 0) { return Outcome.NoEntry; }
        var stale = files.Where(f => edit(Current(f.Text)) != Current(f.Text)!.Trim()).ToList();
        if (stale.Count == 0) { return Outcome.Unchanged; }
        if (steamRunning) { return Outcome.SteamRunning; }
        foreach (var (file, text) in stale)
        {
            File.Copy(file, file + BackupSuffix, overwrite: true);
            var written = file + ".proleak-new";
            File.WriteAllText(written, Edit(text, edit)!, new UTF8Encoding(false));
            File.Move(written, file, overwrite: true);
        }
        return Outcome.Changed;
    }

    private static string Real(string path)
    {
        var full = Path.GetFullPath(path);
        var parts = full.Split(Path.DirectorySeparatorChar);
        var built = parts[0].Length == 0 ? Path.DirectorySeparatorChar.ToString() : parts[0] + Path.DirectorySeparatorChar;
        foreach (var part in parts.Skip(1).Where(p => p.Length > 0))
        {
            built = Path.Combine(built, part);
            var link = new DirectoryInfo(built).LinkTarget ?? (File.Exists(built) ? new FileInfo(built).LinkTarget : null);
            if (link != null) { built = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(built)!, link)); }
        }
        return built;
    }

    private static string Quote(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    private static bool IsKey(Node n, string key) => string.Equals(n.Key, key, StringComparison.OrdinalIgnoreCase);

    private static Node? Find(Node root, IEnumerable<string> path)
    {
        var at = root;
        foreach (var key in path)
        {
            at = at.Children.FirstOrDefault(c => IsKey(c, key) && c.Value == null);
            if (at == null) { return null; }
        }
        return at;
    }

    private sealed class Node
    {
        public string Key = "";
        public string? Value;
        public int ValueStart;
        public int ValueEnd;
        public int BlockEnd;
        public readonly List<Node> Children = new();
    }

    // KeyValues text: quoted (or bare) keys, each followed by a quoted value or a braced block.
    private static Node Parse(string text)
    {
        var root = new Node { BlockEnd = text.Length };
        var stack = new Stack<Node>();
        stack.Push(root);
        string? key = null;
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < text.Length && text[i] != '\n') { i++; }
                continue;
            }
            if (c == '{')
            {
                var block = new Node { Key = key ?? "" };
                stack.Peek().Children.Add(block);
                stack.Push(block);
                key = null;
                i++;
                continue;
            }
            if (c == '}')
            {
                if (stack.Count > 1) { stack.Pop().BlockEnd = i; }
                key = null;
                i++;
                continue;
            }
            var start = i;
            var token = c == '"' ? ReadQuoted(text, ref i) : ReadBare(text, ref i);
            if (key == null) { key = token; continue; }
            stack.Peek().Children.Add(new Node { Key = key, Value = token, ValueStart = start, ValueEnd = i });
            key = null;
        }
        return root;
    }

    private static string ReadQuoted(string text, ref int i)
    {
        var sb = new StringBuilder();
        i++;
        while (i < text.Length && text[i] != '"')
        {
            if (text[i] == '\\' && i + 1 < text.Length)
            {
                var next = text[i + 1];
                sb.Append(next == 'n' ? '\n' : next == 't' ? '\t' : next);
                i += 2;
                continue;
            }
            sb.Append(text[i++]);
        }
        i++;
        return sb.ToString();
    }

    private static string ReadBare(string text, ref int i)
    {
        var start = i;
        while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] != '{' && text[i] != '}' && text[i] != '"') { i++; }
        return text.Substring(start, i - start);
    }
}
