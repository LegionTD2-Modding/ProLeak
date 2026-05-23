using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace ProLeak.Core.Recording;

/// <summary>What importing a recording did: the name it has in the recordings folder, or why it was left out.</summary>
public sealed class ImportResult
{
    private ImportResult(string? name, string? problem, bool already, ChainCheck? chain = null)
    {
        Chain = chain ?? new ChainCheck(ChainStatus.NotVerified, 0);
        Name = name;
        Problem = problem;
        Already = already;
    }

    /// <summary>The recording's file name in the folder; null when it was left out.</summary>
    public string? Name { get; }
    public string? Problem { get; }
    /// <summary>The folder already held this very file, under <see cref="Name"/>.</summary>
    public bool Already { get; }

    /// <summary>What the recording's chain shows (a local game's); not verified when it has none.</summary>
    public ChainCheck Chain { get; }

    public static ImportResult Copied(string name, ChainCheck? chain = null) => new(name, null, false, chain);
    public static ImportResult Held(string name, ChainCheck? chain = null) => new(name, null, true, chain);
    public static ImportResult Refused(string problem) => new(null, problem, false);
}

/// <summary>
/// A recording someone else made, brought into the recordings folder. It is read whole first: a
/// file that is no ProLeak recording, or holds no complete chunk, stays out. It keeps its own name
/// (a date, a time and a game id, as ProLeak names them), or is named by when it was imported. The
/// same file twice is left as it is; another file of the same name gets a number.
/// </summary>
public static class RecordingImport
{
    private static readonly Regex OwnName = new(@"^\d{8}-\d{6}-[A-Za-z0-9]{1,128}(-\d{1,4})?\.ltd2demo$", RegexOptions.CultureInvariant);
    private const int MostNumbers = 9999;

    public static ImportResult Copy(string source, string folder, DateTime now)
    {
        var from = Path.GetFullPath(source);
        if (string.Equals(Path.GetDirectoryName(from), Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar), StringComparison.Ordinal))
        {
            return ImportResult.Refused("it is already in your recordings");
        }
        var (problem, chain) = Check(from);
        if (problem != null) { return ImportResult.Refused(problem); }
        Directory.CreateDirectory(folder);
        var wanted = Path.GetFileName(from);
        var name = OwnName.IsMatch(wanted) ? wanted : now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-imported" + RecordingList.Extension;
        var stem = Path.GetFileNameWithoutExtension(name);
        for (var n = 1; n <= MostNumbers; n++)
        {
            var candidate = n == 1 ? name : $"{stem}-{n.ToString(CultureInfo.InvariantCulture)}{RecordingList.Extension}";
            var to = Path.Combine(folder, candidate);
            if (File.Exists(to))
            {
                if (Same(from, to)) { return ImportResult.Held(candidate, chain); }
                continue;
            }
            // Written aside, then given its name: the list never shows half a file.
            var part = Path.Combine(folder, "." + Guid.NewGuid().ToString("N") + ".importing");
            try
            {
                File.Copy(from, part);
                File.Move(part, to);
            }
            finally
            {
                if (File.Exists(part)) { File.Delete(part); }
            }
            return ImportResult.Copied(candidate, chain);
        }
        return ImportResult.Refused("the recordings folder holds too many recordings of that name");
    }

    // Why the file is no recording to play (or null), and what its chain shows.
    private static (string? Problem, ChainCheck? Chain) Check(string path)
    {
        try
        {
            using var reader = DemoReader.Open(File.OpenRead(path));
            var any = false;
            var chained = new List<DemoRecord>();
            foreach (var r in reader.Records())
            {
                any |= r.Kind == DemoKind.Server;
                if (r.Kind is DemoKind.Client or DemoKind.WaveState) { chained.Add(r); }
            }
            if (!any) { return ("it holds no part of a game" + (reader.Problem is { } p ? $" ({p})" : ""), null); }
            return (null, reader.Footer is { } f ? GameChain.Check(f.ChainSalt, f.ChainLinks, chained) : null);
        }
        catch (DemoFormatException e) { return (e.Message, null); }
    }

    private static bool Same(string a, string b)
    {
        if (new FileInfo(a).Length != new FileInfo(b).Length) { return false; }
        using var sha = SHA256.Create();
        byte[] Hash(string path)
        {
            using var s = File.OpenRead(path);
            return sha.ComputeHash(s);
        }
        return Hash(a).SequenceEqual(Hash(b));
    }
}
