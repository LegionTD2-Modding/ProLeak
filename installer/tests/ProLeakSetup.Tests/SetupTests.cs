using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ProLeakSetup.Core;
using Xunit;

namespace ProLeakSetup.Tests;

public class SetupTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-setup-" + Guid.NewGuid().ToString("N"));

    private string Game => Path.Combine(_dir, "steamapps", "common", "Legion TD 2");
    private string PayloadDir => Path.Combine(_dir, "payload");

    public SetupTests()
    {
        Directory.CreateDirectory(Game);
        File.WriteAllText(Path.Combine(Game, GameFolder.Exe), "MZ");
        Directory.CreateDirectory(PayloadDir);
        Zip(Path.Combine(PayloadDir, "ProLeak_1.2.3.zip"), ("BepInEx/plugins/ProLeak/ProLeak.Game.dll", "game"),
            ("ProLeak/lib/proleak/__init__.py", ""), ("ProLeak/python/python.exe", "py"), ("install.ps1", "script"));
        Zip(Path.Combine(PayloadDir, "bepinex.zip"), ("winhttp.dll", "loader"), ("doorstop_config.ini", "ini"), ("BepInEx/core/BepInEx.dll", "core"));
        WriteSums();
    }

    public void Dispose() => Directory.Delete(_dir, true);

    private static void Zip(string path, params (string Name, string Text)[] entries)
    {
        using var z = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (name, text) in entries)
        {
            using var w = new StreamWriter(z.CreateEntry(name).Open());
            w.Write(text);
        }
    }

    private void WriteSums()
    {
        var lines = Directory.GetFiles(PayloadDir, "*.zip").OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(f))) + "  " + Path.GetFileName(f));
        File.WriteAllText(Path.Combine(PayloadDir, Payload.SumsFile), string.Join("\n", lines) + "\n");
    }

    private string At(string relative) => Path.Combine(Game, relative.Replace('/', Path.DirectorySeparatorChar));

    [Fact]
    public void TheGameIsFoundInTheSteamLibraryThatHoldsIt()
    {
        var steam = Path.Combine(_dir, "steam");
        Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
        var other = Path.Combine(_dir, "empty-library").Replace("\\", "\\\\");
        var library = _dir.Replace("\\", "\\\\");
        File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"),
            $"\"libraryfolders\"\n{{\n\t\"0\"\n\t{{\n\t\t\"path\"\t\t\"{other}\"\n\t}}\n\t\"1\"\n\t{{\n\t\t\"path\"\t\t\"{library}\"\n\t}}\n}}\n");
        Assert.Equal(Game, GameFolder.Find(steam));
        Assert.Null(GameFolder.Find(Path.Combine(_dir, "no-steam")));
        Assert.Null(GameFolder.Find(null));
    }

    [Fact]
    public void ThePayloadIsTheReleaseItCarriesAndRefusedWhenAFileWasChanged()
    {
        var payload = Payload.In(PayloadDir)!;
        Assert.Equal("1.2.3", payload.Version);
        Assert.Null(payload.Check());
        File.AppendAllText(Path.Combine(PayloadDir, "bepinex.zip"), "tampered");
        Assert.Contains("bepinex.zip", payload.Check());
        Assert.Null(Payload.In(Path.Combine(_dir, "nothing")));
    }

    [Fact]
    public void AnInstallPutsBepInExAndProLeakInPlaceAndRecordsThem()
    {
        Setup.Install(Game, Payload.In(PayloadDir)!);
        Assert.True(File.Exists(At("winhttp.dll")));
        Assert.Equal("game", File.ReadAllText(At("BepInEx/plugins/ProLeak/ProLeak.Game.dll")));
        Assert.True(Directory.Exists(At("ProLeak/plugins")));
        Assert.True(Directory.Exists(At("ProLeak/config")));
        Assert.False(File.Exists(At("install.ps1")));
        Assert.Equal("[Chainloader]\r\nHideManagerGameObject = true", File.ReadAllText(At("BepInEx/config/BepInEx.cfg")).TrimEnd());
        var record = File.ReadAllLines(At("ProLeak/.installed"));
        Assert.Contains("winhttp.dll", record);
        Assert.Contains("BepInEx/plugins/ProLeak/ProLeak.Game.dll", record);
        Assert.True(Setup.Installed(Game));
    }

    [Fact]
    public void AnInstallRefusesAFolderWithoutTheGameAndAChangedPayload()
    {
        Assert.Throws<InvalidOperationException>(() => Setup.Install(_dir, Payload.In(PayloadDir)!));
        File.AppendAllText(Path.Combine(PayloadDir, "ProLeak_1.2.3.zip"), "tampered");
        Assert.Throws<InvalidOperationException>(() => Setup.Install(Game, Payload.In(PayloadDir)!));
        Assert.False(File.Exists(At("winhttp.dll")));
    }

    [Fact]
    public void ABepInExAlreadyThereStaysThroughAnInstallAndAnUninstall()
    {
        File.WriteAllText(At("winhttp.dll"), "mine");
        Directory.CreateDirectory(At("BepInEx/config"));
        File.WriteAllText(At("BepInEx/config/BepInEx.cfg"), "[Chainloader]\nHideManagerGameObject = false\n");
        Setup.Install(Game, Payload.In(PayloadDir)!);
        Assert.Equal("mine", File.ReadAllText(At("winhttp.dll")));
        Assert.Contains("HideManagerGameObject = true", File.ReadAllText(At("BepInEx/config/BepInEx.cfg")));
        Setup.Uninstall(Game, purge: false);
        Assert.Equal("mine", File.ReadAllText(At("winhttp.dll")));
        // The launch option stays for the BepInEx that stays.
        Assert.True(Setup.HasLoader(Game));
        Assert.Contains("HideManagerGameObject = false", File.ReadAllText(At("BepInEx/config/BepInEx.cfg")));
        Assert.False(Directory.Exists(At("BepInEx/plugins/ProLeak")));
    }

    [Fact]
    public void AnUninstallRemovesWhatTheInstallPutThereAndKeepsThePlayersPluginsUnlessPurged()
    {
        Setup.Install(Game, Payload.In(PayloadDir)!);
        Directory.CreateDirectory(At("ProLeak/plugins/a.b"));
        File.WriteAllText(At("ProLeak/plugins/a.b/main.py"), "");
        Assert.True(Setup.HasLoader(Game));
        Setup.Uninstall(Game, purge: false);
        Assert.False(File.Exists(At("winhttp.dll")));
        Assert.False(Setup.HasLoader(Game));
        Assert.False(Directory.Exists(At("BepInEx")));
        Assert.False(Directory.Exists(At("ProLeak/python")));
        Assert.True(File.Exists(At("ProLeak/plugins/a.b/main.py")));
        Assert.False(Setup.Installed(Game));
        Setup.Uninstall(Game, purge: true);
        Assert.False(Directory.Exists(At("ProLeak")));
        Assert.True(File.Exists(At(GameFolder.Exe)));
    }

    [Fact]
    public void InstallingAgainUpgradesAndKeepsBepInExRecorded()
    {
        Setup.Install(Game, Payload.In(PayloadDir)!);
        File.WriteAllText(At("ProLeak/python/stale.txt"), "old");
        Setup.Install(Game, Payload.In(PayloadDir)!);
        Assert.False(File.Exists(At("ProLeak/python/stale.txt")));
        Assert.Contains("winhttp.dll", File.ReadAllLines(At("ProLeak/.installed")));
        Setup.Uninstall(Game, purge: false);
        Assert.False(File.Exists(At("winhttp.dll")));
    }

    [Fact]
    public void AReleaseWithAFileOutsideTheGameFolderIsRefused()
    {
        File.Delete(Path.Combine(PayloadDir, "ProLeak_1.2.3.zip"));
        Zip(Path.Combine(PayloadDir, "ProLeak_1.2.3.zip"), ("ProLeak/../../escaped.txt", "x"));
        WriteSums();
        Assert.Throws<InvalidOperationException>(() => Setup.Install(Game, Payload.In(PayloadDir)!));
        Assert.False(File.Exists(Path.Combine(Game, "..", "escaped.txt")));
    }

    [Fact]
    public void ADownloadedReleaseInstallsInPlaceOfTheOneCarriedAndIsCheckedToo()
    {
        var downloads = Path.Combine(_dir, "downloads");
        Directory.CreateDirectory(downloads);
        var zip = Path.Combine(downloads, "ProLeak_2.0.0.zip");
        Zip(zip, ("BepInEx/plugins/ProLeak/ProLeak.Game.dll", "newer"));
        var sum = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(zip)));
        var newer = Payload.In(PayloadDir)!.WithRelease(zip, sum, "2.0.0");
        Assert.Equal("2.0.0", newer.Version);
        Setup.Install(Game, newer);
        Assert.Equal("newer", File.ReadAllText(At("BepInEx/plugins/ProLeak/ProLeak.Game.dll")));
        var wrong = Payload.In(PayloadDir)!.WithRelease(zip, new string('0', 64), "2.0.0");
        Assert.Throws<InvalidOperationException>(() => Setup.Install(Game, wrong));
    }
}

