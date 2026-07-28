using System;
using System.IO;
using ProLeak.Core.Logging;
using ProLeak.Game.Recording;
using Xunit;

namespace ProLeak.Game.Tests;

public sealed class DebugReplayTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "proleak-debugreplay-" + Guid.NewGuid().ToString("N"));

    public DebugReplayTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Capture(string version)
    {
        var path = Path.Combine(_root, "20261105-100000-a.jsonl");
        File.WriteAllText(path, CaptureFormat.Header(new CaptureHeader { GameVersion = version, Map = "legiontd2", Slot = 1, SlotIds = new[] { "_closed", "A1B2C3D4E5F60718" } }) + "\n");
        return path;
    }

    [Fact]
    public void AGameOfAnotherVersionIsSkippedNamingBoth()
    {
        var game = DebugReplay.Of(Capture("26.09"), _root, "26.10a");
        Assert.Equal("recorded on game 26.09; this game is 26.10a", game["skipped"]);
        Assert.False(game.ContainsKey("matches"));
    }

    [Fact]
    public void AReplayThatFailsIsReportedNotThrown()
    {
        // No map zip in the folder: the replay throws, and the report says what threw.
        var game = DebugReplay.Of(Capture("26.10a"), _root, "26.10a");
        Assert.Contains("Exception", game["skipped"] as string);
        Assert.Equal("20261105-100000-a.jsonl", game["file"]);
    }

    [Fact]
    public void AFileThatIsNoCaptureIsSkipped()
    {
        var path = Path.Combine(_root, "notes.jsonl");
        File.WriteAllText(path, "hello");
        Assert.Equal("the file is no capture ProLeak can read", DebugReplay.Of(path, _root, "26.10a")["skipped"]);
    }
}
