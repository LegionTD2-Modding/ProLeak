using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace ProLeakSetup.Core;

/// <summary>
/// What an install puts in place: a ProLeak release (<c>ProLeak_&lt;version&gt;.zip</c>) and BepInEx 5
/// (<c>bepinex.zip</c>), each with its SHA-256 sum. The installer carries one in its <c>payload</c>
/// folder (with the sums in <c>SHA256SUMS</c>); a newer ProLeak release downloaded when it runs
/// takes the carried one's place (<see cref="WithRelease"/>).
/// </summary>
public sealed class Payload
{
    public const string SumsFile = "SHA256SUMS";
    public const string BepInExFile = "bepinex.zip";

    private readonly string? _proLeakSum;
    private readonly string? _bepInExSum;

    private Payload(string proLeakZip, string? proLeakSum, string bepInExZip, string? bepInExSum, string version)
    {
        ProLeakZip = proLeakZip;
        _proLeakSum = proLeakSum;
        BepInExZip = bepInExZip;
        _bepInExSum = bepInExSum;
        Version = version;
    }

    public string ProLeakZip { get; }
    public string BepInExZip { get; }

    /// <summary>The ProLeak version it holds.</summary>
    public string Version { get; }

    /// <summary>The payload the installer carries in <paramref name="dir"/>, or null when it holds no ProLeak release.</summary>
    public static Payload? In(string dir)
    {
        if (!Directory.Exists(dir)) { return null; }
        var zip = Directory.GetFiles(dir, "ProLeak_*.zip").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault();
        if (zip == null) { return null; }
        var sumsPath = Path.Combine(dir, SumsFile);
        var sums = File.Exists(sumsPath) ? File.ReadAllText(sumsPath) : "";
        var version = Path.GetFileNameWithoutExtension(zip).Substring("ProLeak_".Length);
        return new Payload(zip, LatestRelease.Sum(sums, Path.GetFileName(zip)), Path.Combine(dir, BepInExFile),
            LatestRelease.Sum(sums, BepInExFile), version);
    }

    /// <summary>A payload of the given files and their SHA-256 sums.</summary>
    public static Payload Of(string proLeakZip, string proLeakSum, string bepInExZip, string bepInExSum, string version) =>
        new(proLeakZip, proLeakSum, bepInExZip, bepInExSum, version);

    /// <summary>This payload with another ProLeak release (a downloaded one) in place of its own.</summary>
    public Payload WithRelease(string zip, string sum, string version) => new(zip, sum, BepInExZip, _bepInExSum, version);

    /// <summary>Null when every file matches its sum, else why not.</summary>
    public string? Check()
    {
        foreach (var (file, sum) in new[] { (ProLeakZip, _proLeakSum), (BepInExZip, _bepInExSum) })
        {
            var name = Path.GetFileName(file);
            if (sum == null || !File.Exists(file)) { return $"{name} is missing"; }
            using var stream = File.OpenRead(file);
            if (!string.Equals(Convert.ToHexStringLower(SHA256.HashData(stream)), sum, StringComparison.Ordinal))
            {
                return $"{name} does not match its checksum";
            }
        }
        return null;
    }
}
