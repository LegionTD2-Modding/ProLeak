using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ProLeakSetup.Core;

/// <summary>
/// What an install downloads when it runs: ProLeak's latest release (checked against its
/// <c>SHA256SUMS</c>) and the BepInEx that release pins in its own <c>install.ps1</c> (checked
/// against the pinned sum), as a <see cref="Payload"/>.
/// </summary>
public static class Online
{
    private static readonly Regex Version = new("^\\$BepInEx = \"([0-9]+(\\.[0-9]+){1,3})\"\\s*$", RegexOptions.Multiline | RegexOptions.CultureInvariant);
    private static readonly Regex Sha = new("^\\$BepInExSha256 = \"([0-9a-f]{64})\"\\s*$", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    /// <summary>Where BepInEx 5 for Windows (the game runs its Windows build, under Proton on Linux) is downloaded from.</summary>
    public static string BepInExUrl(string version) =>
        $"https://github.com/BepInEx/BepInEx/releases/download/v{version}/BepInEx_win_x64_{version}.zip";

    /// <summary>The BepInEx version and SHA-256 sum a release's <c>install.ps1</c> pins, or null.</summary>
    public static (string Version, string Sha256)? BepInExPin(string script) =>
        Version.Match(script) is { Success: true } v && Sha.Match(script) is { Success: true } s ? (v.Groups[1].Value, s.Groups[1].Value) : null;

    /// <summary>
    /// Downloads ProLeak's latest release and its BepInEx into <paramref name="dir"/> through
    /// <paramref name="fetch"/> (a URL's bytes); throws <see cref="InvalidOperationException"/> when
    /// a file does not match its sum or the release pins no BepInEx.
    /// </summary>
    public static async Task<Payload> Latest(Func<string, Task<byte[]>> fetch, string dir)
    {
        var tag = LatestRelease.Tag(Encoding.UTF8.GetString(await fetch(LatestRelease.Api)))
            ?? throw new InvalidOperationException("GitHub names no latest ProLeak release");
        var version = tag.Substring(1);
        var name = $"ProLeak_{version}.zip";
        var sum = LatestRelease.Sum(Encoding.UTF8.GetString(await fetch(LatestRelease.Download(tag, "SHA256SUMS"))), name)
            ?? throw new InvalidOperationException($"SHA256SUMS of {tag} has no {name}");
        var release = await fetch(LatestRelease.Download(tag, name));
        if (Hex(release) != sum) { throw new InvalidOperationException($"{name} does not match its checksum"); }
        Directory.CreateDirectory(dir);
        var zip = Path.Combine(dir, name);
        await File.WriteAllBytesAsync(zip, release);
        var (bepVersion, bepSum) = BepInExPin(Script(release)) ?? throw new InvalidOperationException($"{name} pins no BepInEx version");
        var bepinex = await fetch(BepInExUrl(bepVersion));
        if (Hex(bepinex) != bepSum) { throw new InvalidOperationException($"BepInEx {bepVersion} does not match its checksum"); }
        var bepZip = Path.Combine(dir, Payload.BepInExFile);
        await File.WriteAllBytesAsync(bepZip, bepinex);
        return Payload.Of(zip, sum, bepZip, bepSum, version);
    }

    // The release's install.ps1, which pins its BepInEx.
    private static string Script(byte[] release)
    {
        using var archive = new ZipArchive(new MemoryStream(release, false), ZipArchiveMode.Read);
        var entry = archive.Entries.FirstOrDefault(e => e.FullName == "install.ps1");
        if (entry == null) { return ""; }
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }

    private static string Hex(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));
}
