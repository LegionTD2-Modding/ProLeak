using System;
using System.IO;
using ProLeak.Core.Distribution;
using Xunit;

namespace ProLeak.Core.Tests;

public class StartupCleanupTests : IDisposable
{
    private readonly string _game = Path.Combine(Path.GetTempPath(), "proleak-sc-" + Guid.NewGuid().ToString("N"));

    public StartupCleanupTests() => Directory.CreateDirectory(Path.Combine(_game, "ProLeak", "plugins"));

    public void Dispose()
    {
        var core = Path.Combine(_game, "BepInEx", "plugins", "ProLeak");
        if (!OperatingSystem.IsWindows() && Directory.Exists(core))
        {
            File.SetUnixFileMode(core, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        Directory.Delete(_game, true);
    }

    private void Put(string rel, string text)
    {
        var p = Path.Combine(_game, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, text);
    }

    [Fact]
    public void ACleanStartMayGoOn()
    {
        var r = StartupCleanup.Run(_game);
        Assert.True(r.MayStart);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void AnInterruptedProLeakUpdateStopsThisSession()
    {
        Put("BepInEx/plugins/ProLeak/ProLeak.Core.dll", "new");
        Put("BepInEx/plugins/ProLeak/ProLeak.Core.dll.old", "old");
        Put("ProLeak/update/0.2.0/x", "");
        Put(SelfUpdate.ApplyingMarker, Path.Combine(_game, "ProLeak", "update", "0.2.0") + "\nBepInEx/plugins/ProLeak/ProLeak.Core.dll");
        var r = StartupCleanup.Run(_game);
        Assert.False(r.MayStart);
        Assert.Contains("Restart the game", r.Note);
        Assert.Equal("old", File.ReadAllText(Path.Combine(_game, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll")));
    }

    [Fact]
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    public void PluginRecoveryRunsWhenTheProLeakCleanupFails()
    {
        var folders = new PluginFolders(Path.Combine(_game, "ProLeak"));
        Directory.CreateDirectory(folders.Previous("a"));
        File.WriteAllText(Path.Combine(folders.Previous("a"), "main.py"), "old");
        Directory.CreateDirectory(Path.GetDirectoryName(folders.Pending("a"))!);
        File.WriteAllText(folders.Pending("a"), "");
        var core = Path.Combine(_game, "BepInEx", "plugins", "ProLeak");
        Directory.CreateDirectory(core);
        File.SetUnixFileMode(core, UnixFileMode.None);
        var r = StartupCleanup.Run(_game);
        Assert.Single(r.Warnings);
        Assert.Equal("old", File.ReadAllText(Path.Combine(folders.Live("a"), "main.py")));
    }
}
