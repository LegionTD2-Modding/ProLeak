using System;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class HistoryRecordingsTests
{
    private const string Official = "f2192237c9e0c404d682dcb4b7a71ab939eb335693da6d8c8199ed0b7f9f8a27";

    [Fact]
    public void ARecordingsNameGivesItsGameId()
    {
        Assert.Equal(Official, HistoryRecordings.GameIdOf("20261020-143230-" + Official + ".ltd2demo"));
        Assert.Equal("3d193d6a222e", HistoryRecordings.GameIdOf("20261020-140939-3d193d6a222e.ltd2demo"));
    }

    [Theory]
    [InlineData("notes.txt")]
    [InlineData("20261020-143230-.ltd2demo")]
    [InlineData("20261020-143230-not hex.ltd2demo")]
    [InlineData("2026102-0143230-abcdef.ltd2demo")]
    public void AnotherNameHasNone(string name)
    {
        Assert.Null(HistoryRecordings.GameIdOf(name));
    }

    [Fact]
    public void OnlyRowsWithARecordingGetOneAndTheNewestWins()
    {
        var files = new[] { "20261019-100000-aaaa.ltd2demo", "20261020-100000-aaaa.ltd2demo", "20261020-110000-bbbb.ltd2demo", "readme.md" };
        var rows = HistoryRecordings.Rows(new string?[] { "cccc", "AAAA", null, "bbbb" }, files);
        Assert.Equal(2, rows.Count);
        Assert.Equal("20261020-100000-aaaa.ltd2demo", rows[2]);
        Assert.Equal("20261020-110000-bbbb.ltd2demo", rows[0]);
    }

    [Fact]
    public void TheNewestStoredMatchIsTheTopRow()
    {
        // Stored oldest first; the game shows the newest on top.
        var rows = HistoryRecordings.Rows(new string?[] { "aaaa", "bbbb", "cccc" }, new[] { "20261026-074031-cccc.ltd2demo" });
        Assert.Equal("20261026-074031-cccc.ltd2demo", Assert.Single(rows).Value);
        Assert.Equal(0, Assert.Single(rows).Key);
    }
}
