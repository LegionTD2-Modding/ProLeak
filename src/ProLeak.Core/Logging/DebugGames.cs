using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Logging;

/// <summary>
/// The debug games: every game captured in full detail (<c>capture:</c>, developer mode) in their
/// own folder, apart from the recordings Record games keeps. What they take on disk, which were
/// played on the official servers, a zip of those to share, and clearing them. The game being
/// captured is never shared nor removed.
/// </summary>
public static class DebugGames
{
    /// <summary>A capture's file extension.</summary>
    public const string Extension = ".jsonl";

    /// <summary>The captures in <paramref name="folder"/> but the one being written (<paramref name="current"/>), oldest first.</summary>
    public static IReadOnlyList<string> Files(string folder, string? current) =>
        Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*" + Extension).Where(f => !Same(f, current)).OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal).ToList()
            : Array.Empty<string>();

    /// <summary>How many captures there are (the one being written among them), how many are official, and their bytes.</summary>
    public static (int Games, int Official, long Bytes) Usage(string folder, string? current) => Usage(folder, current, new CaptureHeaders());

    /// <summary>
    /// <see cref="Usage(string, string?)"/>, reading only the headers <paramref name="headers"/>
    /// has not read yet (it forgets the files gone).
    /// </summary>
    public static (int Games, int Official, long Bytes) Usage(string folder, string? current, CaptureHeaders headers)
    {
        if (!Directory.Exists(folder)) { return (0, 0, 0); }
        var all = Directory.GetFiles(folder, "*" + Extension);
        headers.Keep(all);
        var official = all.Count(f => !Same(f, current) && headers.Of(f) is { Local: false });
        return (all.Length, official, all.Sum(f => new FileInfo(f).Length));
    }

    /// <summary>The finished captures of games played on the official servers (not ProLeak's local server), oldest first.</summary>
    public static IReadOnlyList<string> Official(string folder, string? current) =>
        Files(folder, current).Where(f => Header(f) is { Local: false }).ToList();

    /// <summary>A capture's header, or null when the file is no capture.</summary>
    public static CaptureHeader? Header(string file)
    {
        try
        {
            using var text = new StreamReader(file);
            return CaptureReader.Open(text).Header;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is CaptureFormatException) { return null; }
    }

    /// <summary>A capture's footer (its result and waves), or null when it has none (cut) or is no capture.</summary>
    public static CaptureFooter? Footer(string file)
    {
        try
        {
            using var text = new StreamReader(file);
            var reader = CaptureReader.Open(text);
            foreach (var _ in reader.Lines()) { }
            return reader.Footer;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is CaptureFormatException) { return null; }
    }

    /// <summary>Removes every capture but the one being written; how many went.</summary>
    public static int Clear(string folder, string? current)
    {
        var gone = 0;
        foreach (var file in Files(folder, current))
        {
            File.Delete(file);
            gone++;
        }
        return gone;
    }

    /// <summary>Writes <paramref name="files"/> into a zip at <paramref name="to"/>, each under its own name; how many.</summary>
    public static int Zip(IReadOnlyList<string> files, string to)
    {
        var temp = to + ".part";
        if (File.Exists(temp)) { File.Delete(temp); }
        // ZipArchive alone (no ZipFile helpers): the game's runtime has it.
        using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach (var file in files)
            {
                using var into = zip.CreateEntry(Path.GetFileName(file), CompressionLevel.Optimal).Open();
                using var from = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                from.CopyTo(into);
            }
        }
        if (File.Exists(to)) { File.Delete(to); }
        File.Move(temp, to);
        return files.Count;
    }

    private static bool Same(string file, string? current) =>
        current != null && string.Equals(Path.GetFullPath(file), Path.GetFullPath(current), StringComparison.Ordinal);
}

/// <summary>
/// Capture headers already read, by file, size and last write: a finished capture's header never
/// changes, so counting the debug games again reads only the new ones. One thread at a time.
/// </summary>
public sealed class CaptureHeaders
{
    private readonly Dictionary<string, (long Length, DateTime Written, CaptureHeader? Header)> _known = new(StringComparer.Ordinal);

    /// <summary>How many files it knows.</summary>
    public int Count => _known.Count;

    /// <summary>The header of <paramref name="file"/>, or null when it is no capture.</summary>
    public CaptureHeader? Of(string file)
    {
        var info = new FileInfo(file);
        if (!info.Exists) { return null; }
        var (length, written) = (info.Length, info.LastWriteTimeUtc);
        if (_known.TryGetValue(file, out var known) && known.Length == length && known.Written == written) { return known.Header; }
        var header = DebugGames.Header(file);
        _known[file] = (length, written, header);
        return header;
    }

    /// <summary>Forgets every file but <paramref name="files"/>.</summary>
    public void Keep(IReadOnlyCollection<string> files)
    {
        var present = new HashSet<string>(files, StringComparer.Ordinal);
        foreach (var gone in _known.Keys.Where(f => !present.Contains(f)).ToList()) { _known.Remove(gone); }
    }
}

/// <summary>
/// The report shared to improve ProLeak: for each official game captured, how ProLeak's local
/// server, playing the same commands, differs from what the official server did (the replay
/// harness's summary), or why it could not be compared. It names no player and holds no account
/// id: of a game, only its file name, game version, map, queue, the recorder's slot, ProLeak
/// version, result and waves.
/// </summary>
public static class DebugReport
{
    /// <summary>The report's format, raised when its fields change.</summary>
    public const int Format = 1;

    /// <summary>One game of the report: its summary (<paramref name="summary"/>), or why it was skipped.</summary>
    public static Dictionary<string, object?> Game(string file, CaptureHeader header, CaptureFooter? footer, IReadOnlyDictionary<string, object?>? summary,
        string? skipped)
    {
        var game = new Dictionary<string, object?>
        {
            // The recorder's lane: the only one whose commands the capture holds, so the only one
            // ProLeak can play the same way (a slot number, no identity).
            ["file"] = Path.GetFileName(file), ["game_version"] = header.GameVersion, ["map"] = header.Map, ["queue"] = header.Queue, ["slot"] = header.Slot,
            ["recorded_with"] = header.ProLeakVersion, ["result"] = footer?.Result ?? "", ["waves"] = footer?.Waves ?? 0,
        };
        if (skipped != null) { game["skipped"] = skipped; }
        if (summary != null)
        {
            foreach (var kv in summary) { game[kv.Key] = kv.Value; }
        }
        return game;
    }

    /// <summary>The report as JSON: who made it, when, the totals, then each game.</summary>
    public static string Compose(string proleakVersion, string gameVersion, DateTime made, IReadOnlyList<Dictionary<string, object?>> games) =>
        Json.Write(new Dictionary<string, object?>
        {
            ["format"] = Format, ["proleak_version"] = proleakVersion, ["game_version"] = gameVersion,
            ["made"] = made.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            ["games"] = games.Count,
            ["compared"] = games.Count(g => !g.ContainsKey("skipped")),
            ["matching"] = games.Count(g => g.TryGetValue("matches", out var m) && m is true),
            ["skipped"] = games.Count(g => g.ContainsKey("skipped")),
            ["reports"] = games.Select<Dictionary<string, object?>, object?>(g => g).ToList(),
        });
}
