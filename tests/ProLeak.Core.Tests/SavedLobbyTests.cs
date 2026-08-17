using System;
using System.IO;
using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

public sealed class SavedLobbyTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-lobby-" + Guid.NewGuid().ToString("N"));
    private string File_ => Path.Combine(_dir, "cache", "friends-lobby.txt");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) { Directory.Delete(_dir, recursive: true); }
    }

    [Fact]
    public void ALobbyKeptIsReadAtTheNextStartAndForgottenOnLeaving()
    {
        new SavedLobby(File_).Write(109775241234567890UL);
        Assert.Equal(109775241234567890UL, new SavedLobby(File_).Read());
        new SavedLobby(File_).Write(null);
        Assert.Null(new SavedLobby(File_).Read());
        Assert.False(File.Exists(File_));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("lobby")]
    public void AFileHoldingNoIdKeepsNoLobby(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(File_)!);
        File.WriteAllText(File_, text);
        Assert.Null(new SavedLobby(File_).Read());
    }
}
