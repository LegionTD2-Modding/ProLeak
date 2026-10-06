using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using ProLeakSetup.Core;
using Xunit;

namespace ProLeakSetup.Tests;

public class OnlineTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-online-" + Guid.NewGuid().ToString("N"));
    private readonly Dictionary<string, byte[]> _served = new(StringComparer.Ordinal);

    public OnlineTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, true);

    private static byte[] Zip(params (string Name, string Text)[] entries)
    {
        var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            foreach (var (name, text) in entries)
            {
                using var w = new StreamWriter(z.CreateEntry(name).Open());
                w.Write(text);
            }
        }
        return ms.ToArray();
    }

    private static string Sum(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

    private Task<byte[]> Fetch(string url) =>
        _served.TryGetValue(url, out var data) ? Task.FromResult(data) : Task.FromException<byte[]>(new IOException("404 " + url));

    // A release v2.1.0 whose install.ps1 pins BepInEx 5.4.99.
    private void Serve(bool goodBepInEx = true)
    {
        var bepinex = Zip(("winhttp.dll", "loader"));
        var script = "$BepInEx = \"5.4.99\"\n$BepInExSha256 = \"" + Sum(goodBepInEx ? bepinex : new byte[] { 1 }) + "\"\n";
        var release = Zip(("install.ps1", script), ("BepInEx/plugins/ProLeak/ProLeak.Game.dll", "game"));
        _served[LatestRelease.Api] = Encoding.UTF8.GetBytes("{\"tag_name\": \"v2.1.0\"}");
        _served[LatestRelease.Download("v2.1.0", "ProLeak_2.1.0.zip")] = release;
        _served[LatestRelease.Download("v2.1.0", "SHA256SUMS")] = Encoding.UTF8.GetBytes(Sum(release) + "  ProLeak_2.1.0.zip\n");
        _served[Online.BepInExUrl("5.4.99")] = bepinex;
    }

    [Fact]
    public async Task TheLatestReleaseAndTheBepInExItPinsAreDownloadedAndChecked()
    {
        Serve();
        var payload = await Online.Latest(Fetch, _dir);
        Assert.Equal("2.1.0", payload.Version);
        Assert.Null(payload.Check());
        Assert.True(File.Exists(payload.BepInExZip));
    }

    [Fact]
    public async Task ABepInExThatDoesNotMatchThePinIsRefused()
    {
        Serve(goodBepInEx: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Online.Latest(Fetch, _dir));
    }

    [Fact]
    public async Task AReleaseThatDoesNotMatchItsSumsIsRefused()
    {
        Serve();
        var url = LatestRelease.Download("v2.1.0", "ProLeak_2.1.0.zip");
        _served[url] = Zip(("install.ps1", "tampered"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Online.Latest(Fetch, _dir));
        Assert.False(File.Exists(Path.Combine(_dir, "ProLeak_2.1.0.zip")));
    }

    [Fact]
    public void TheBepInExPinIsReadFromTheReleasesScript()
    {
        var sha = new string('c', 64);
        Assert.Equal(("5.4.23.5", sha), Online.BepInExPin($"$Repo = \"x\"\n$BepInEx = \"5.4.23.5\"\n$BepInExSha256 = \"{sha}\"\n"));
        Assert.Null(Online.BepInExPin("$BepInEx = \"5.4.23.5\"\n"));
    }

    [Fact]
    public void SteamIsLookedForWhereItInstallsOnLinux()
    {
        var roots = GameFolder.LinuxSteamRoots("/home/me");
        Assert.Contains("/home/me/.steam/steam", roots);
        Assert.Contains("/home/me/.local/share/Steam", roots);
        Assert.Contains("/home/me/.var/app/com.valvesoftware.Steam/.local/share/Steam", roots);
    }

    [Fact]
    public void TheInstalledVersionIsTheVersionOfProLeaksAssembly()
    {
        var game = Path.Combine(_dir, "game");
        Assert.Null(Setup.InstalledVersion(game));
        var dll = Path.Combine(game, "BepInEx", "plugins", "ProLeak", "ProLeak.Game.dll");
        Directory.CreateDirectory(Path.GetDirectoryName(dll)!);
        File.Copy(typeof(Setup).Assembly.Location, dll);
        Assert.Equal(typeof(Setup).Assembly.GetName().Version!.ToString(3), Setup.InstalledVersion(game));
    }
}
