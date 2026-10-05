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

    private Payload(string dir, string proLeakZip, string version)
    {
        Dir = dir;
        ProLeakZip = proLeakZip;
        Version = version;
    }

    public string Dir { get; }
    public string ProLeakZip { get; }
    public string BepInExZip => Path.Combine(Dir, BepInExFile);

    /// <summary>The ProLeak version it holds.</summary>
    public string Version { get; }

    /// <summary>The payload the installer carries in <paramref name="dir"/>, or null when it holds no ProLeak release.</summary>
    public static Payload? In(string dir)
    {
        if (!Directory.Exists(dir)) { return null; }
        var zip = Directory.GetFiles(dir, "ProLeak_*.zip").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault();
        if (zip == null) { return null; }
        var name = Path.GetFileNameWithoutExtension(zip);
        return new Payload(dir, zip, name.Substring("ProLeak_".Length));
    }

    /// <summary>Null when every file matches its sum, else why not.</summary>
    public string? Check()
    {
        var sums = Path.Combine(Dir, SumsFile);
        if (!File.Exists(sums)) { return SumsFile + " is missing"; }
        var lines = File.ReadAllLines(sums);
        foreach (var file in new[] { ProLeakZip, BepInExZip })
        {
            var name = Path.GetFileName(file);
            var line = lines.FirstOrDefault(l => l.EndsWith("  " + name, StringComparison.Ordinal));
            if (line == null || !File.Exists(file)) { return $"{name} is missing"; }
            var expected = line.Substring(0, line.IndexOf(' ', StringComparison.Ordinal));
            using var stream = File.OpenRead(file);
            if (!string.Equals(Convert.ToHexStringLower(SHA256.HashData(stream)), expected, StringComparison.Ordinal))
            {
                return $"{name} does not match its checksum";
            }
        }
        return null;
    }
}
