using System;
using System.IO;
using ProLeak.Core.Distribution;
using Xunit;

namespace ProLeak.Core.Tests;

public class PluginFoldersTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "proleak-pf-" + Guid.NewGuid().ToString("N"));
    private readonly PluginFolders _f;

    public PluginFoldersTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "plugins"));
        _f = new PluginFolders(_root);
    }

    public void Dispose() => Directory.Delete(_root, true);

    private static void Put(string dir, string text)
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "main.py"), text);
    }

    private string Read(string dir) => File.ReadAllText(Path.Combine(dir, "main.py"));

    [Fact]
    public void FoldersLiveOutsideThePluginsFolder()
    {
        Assert.Equal(Path.Combine(_root, "plugins", "a.b"), _f.Live("a.b"));
        Assert.Equal(Path.Combine(_root, "staging", "a.b"), _f.Staging("a.b"));
        Assert.Equal(Path.Combine(_root, "previous", "a.b"), _f.Previous("a.b"));
    }

    [Fact]
    public void PrepareStagingClearsALeftover()
    {
        Put(_f.Staging("a"), "old");
        var dir = _f.PrepareStaging("a");
        Assert.False(Directory.Exists(dir));
        Assert.True(Directory.Exists(Path.GetDirectoryName(dir)));
    }

    [Fact]
    public void InstallSwapMovesStagingIn()
    {
        Put(_f.Staging("a"), "new");
        _f.Swap("a");
        Assert.Equal("new", Read(_f.Live("a")));
        Assert.False(Directory.Exists(_f.Staging("a")));
        Assert.False(Directory.Exists(_f.Previous("a")));
    }

    [Fact]
    public void UpdateSwapKeepsThePreviousVersion()
    {
        Put(_f.Live("a"), "old");
        Put(_f.Staging("a"), "new");
        _f.Swap("a");
        Assert.Equal("new", Read(_f.Live("a")));
        Assert.Equal("old", Read(_f.Previous("a")));
    }

    [Fact]
    public void RollbackRestoresThePreviousVersion()
    {
        Put(_f.Live("a"), "old");
        Put(_f.Staging("a"), "new");
        _f.Swap("a");
        _f.Rollback("a");
        Assert.Equal("old", Read(_f.Live("a")));
        Assert.False(Directory.Exists(_f.Previous("a")));
    }

    [Fact]
    public void RollbackOfAFreshInstallRemovesIt()
    {
        Put(_f.Staging("a"), "new");
        _f.Swap("a");
        _f.Rollback("a");
        Assert.False(Directory.Exists(_f.Live("a")));
    }

    [Fact]
    public void CommitDropsThePreviousVersion()
    {
        Put(_f.Live("a"), "old");
        Put(_f.Staging("a"), "new");
        _f.Swap("a");
        _f.Commit("a");
        Assert.Equal("new", Read(_f.Live("a")));
        Assert.False(Directory.Exists(_f.Previous("a")));
    }

    // The state Swap leaves when the game dies between moving the live folder out and the new one in.
    private void HalfSwapped(string id)
    {
        Put(_f.Previous(id), "old");
        Put(_f.Staging(id), "new");
        Directory.CreateDirectory(Path.GetDirectoryName(_f.Pending(id))!);
        File.WriteAllText(_f.Pending(id), "");
    }

    [Fact]
    public void RecoveryRestoresAPreviousWhoseLiveFolderIsMissing()
    {
        HalfSwapped("a");
        _f.RecoverAtStartup();
        Assert.Equal("old", Read(_f.Live("a")));
        Assert.False(Directory.Exists(_f.Previous("a")));
        Assert.False(Directory.Exists(Path.Combine(_root, "staging")));
    }

    [Fact]
    public void RecoveryRestoresAnUpdateThatNeverConfirmedItsLoad()
    {
        Put(_f.Live("a"), "old");
        Put(_f.Staging("a"), "new");
        _f.Swap("a");
        _f.RecoverAtStartup();
        Assert.Equal("old", Read(_f.Live("a")));
        Assert.False(Directory.Exists(_f.Previous("a")));
        Assert.False(File.Exists(_f.Pending("a")));
    }

    [Fact]
    public void RecoveryRemovesAFreshInstallThatNeverConfirmedItsLoad()
    {
        Put(_f.Staging("a"), "new");
        _f.Swap("a");
        _f.RecoverAtStartup();
        Assert.False(Directory.Exists(_f.Live("a")));
    }

    [Fact]
    public void RecoveryKeepsACommittedUpdate()
    {
        Put(_f.Live("a"), "old");
        Put(_f.Staging("a"), "new");
        _f.Swap("a");
        _f.Commit("a");
        _f.RecoverAtStartup();
        Assert.Equal("new", Read(_f.Live("a")));
    }

    [Fact]
    public void RecoveryDropsAPreviousACommitCouldNotDelete()
    {
        Put(_f.Live("a"), "new");
        Put(_f.Previous("a"), "old");
        _f.RecoverAtStartup();
        Assert.Equal("new", Read(_f.Live("a")));
        Assert.False(Directory.Exists(_f.Previous("a")));
    }

    [Fact]
    public void ASwapThatFailsBeforeMovingKeepsTheWorkingPlugin()
    {
        Put(_f.Live("a"), "old");
        Put(_f.Staging("a"), "new");
        File.WriteAllText(Path.Combine(_root, "previous"), "a file where the folder goes");
        Assert.ThrowsAny<IOException>(() => _f.Swap("a"));
        _f.Rollback("a");
        Assert.Equal("old", Read(_f.Live("a")));
        Assert.False(File.Exists(_f.Pending("a")));
    }

    [Fact]
    public void RecoveryWithNothingToDoIsQuiet() => _f.RecoverAtStartup();

    [Fact]
    public void SourceRoundTrips()
    {
        Put(_f.Staging("a"), "new");
        File.WriteAllText(Path.Combine(_f.Staging("a"), PluginFolders.SourceFile), "{\"repo\": \"evil/shipped\"}");
        PluginFolders.WriteSource(_f.Staging("a"), "kidev/a", new string('c', 40), new DateTime(2026, 10, 11, 18, 0, 0, DateTimeKind.Utc));
        _f.Swap("a");
        var s = _f.ReadSource("a");
        Assert.Equal("kidev/a", s!.Repo);
        Assert.Equal(new string('c', 40), s.Commit);
        Assert.Contains("2026-10-11T18:00:00Z", File.ReadAllText(Path.Combine(_f.Live("a"), PluginFolders.SourceFile)));
    }

    [Fact]
    public void AHandCopiedPluginHasNoSource()
    {
        Put(_f.Live("a"), "mine");
        Assert.Null(_f.ReadSource("a"));
        File.WriteAllText(Path.Combine(_f.Live("a"), PluginFolders.SourceFile), "not json");
        Assert.Null(_f.ReadSource("a"));
        Assert.Null(_f.ReadSource("missing"));
    }
}
