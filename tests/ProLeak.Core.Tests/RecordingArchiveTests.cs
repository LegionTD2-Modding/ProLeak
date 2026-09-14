using System;
using System.IO;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public sealed class RecordingArchiveTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-archive-" + Guid.NewGuid().ToString("N"));

    public RecordingArchiveTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string File(string name)
    {
        var path = Path.Combine(_dir, name);
        System.IO.File.WriteAllText(path, name);
        return path;
    }

    [Fact]
    public void TheRecordingsThatNoLongerPlayGoToOldAndLeaveTheList()
    {
        File("20261001-old.ltd2demo");
        File("20261116-new.ltd2demo");
        var playing = File("20261002-old.ltd2demo");
        File("notes.txt");
        var (moved, failed) = RecordingArchive.MoveRefused(_dir, p => p.Contains("-old"), keep: playing);
        Assert.Equal(1, moved);
        Assert.Empty(failed);
        Assert.True(System.IO.File.Exists(Path.Combine(_dir, ".old", "20261001-old.ltd2demo")));
        Assert.True(System.IO.File.Exists(playing));
        Assert.Equal(2, RecordingList.Count(_dir));
        Assert.True(System.IO.File.Exists(Path.Combine(_dir, "notes.txt")));
    }

    [Fact]
    public void ANameAlreadyInOldGetsANumberAndNothingIsOverwritten()
    {
        Directory.CreateDirectory(Path.Combine(_dir, ".old"));
        System.IO.File.WriteAllText(Path.Combine(_dir, ".old", "a.ltd2demo"), "first");
        File("a.ltd2demo");
        Assert.Equal(1, RecordingArchive.MoveRefused(_dir, _ => true).Moved);
        Assert.Equal("first", System.IO.File.ReadAllText(Path.Combine(_dir, ".old", "a.ltd2demo")));
        Assert.Equal("a.ltd2demo", System.IO.File.ReadAllText(Path.Combine(_dir, ".old", "a-2.ltd2demo")));
    }
}
