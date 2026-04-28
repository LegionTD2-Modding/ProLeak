using System.Collections.Generic;
using ProLeak.Core.Distribution;
using ProLeak.Core.Text;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.Core.Tests;

public class UpdateNoticeTests
{
    private static Release Rel(string body) => Release.Parse(Json.Write(new Dictionary<string, object?>
    {
        ["tag_name"] = "v0.4.0",
        ["zipball_url"] = "https://api.github.com/repos/a/b/zipball/v0.4.0",
        ["html_url"] = "https://github.com/a/b/releases/tag/v0.4.0",
        ["body"] = body,
        ["assets"] = new List<object?>(),
    }), allowFile: false).Release!;

    [Fact]
    public void APluginNoticeIsItsNameVersionAndNotes()
    {
        var n = UpdateNotice.ForPlugin("Unit view", new RegistryVersion(SemVer.Parse("0.4.0"), new string('a', 40), "Adds a free camera."));
        Assert.Equal(("Unit view updated to 0.4.0", "Adds a free camera."), (n.Header, n.Text));
    }

    [Fact]
    public void AProLeakNoticeIsTheFirstParagraphAsPlainText()
    {
        var n = UpdateNotice.ForCore(Rel("## What's new\r\n\r\nFaster **replays** and [a new site](https://x.example) for `plugins`.\n\nSecond paragraph."));
        Assert.Equal("ProLeak updated to 0.4.0", n.Header);
        Assert.Equal("Faster replays and a new site for plugins. Restart the game to use it.", n.Text);
    }

    [Fact]
    public void ALongProLeakNoticeIsCutOnAWord()
    {
        var n = UpdateNotice.ForCore(Rel(string.Join(" ", System.Linq.Enumerable.Repeat("word", 100))));
        Assert.EndsWith("word... Restart the game to use it.", n.Text);
        Assert.True(n.Text.Length <= 300 + "... Restart the game to use it.".Length);
    }

    [Fact]
    public void AProLeakReleaseWithoutNotesSaysOnlyToRestart() =>
        Assert.Equal("Restart the game to use it.", UpdateNotice.ForCore(Rel("")).Text);

    [Fact]
    public void TheCardStaysUntilClosedInTheUpdateTone()
    {
        var card = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(
            UpdateNotice.ForPlugin("Unit view", new RegistryVersion(SemVer.Parse("0.4.0"), new string('a', 40), "Adds a free camera.")).ToastJson()));
        Assert.Equal("toast", card["op"]);
        Assert.Equal("Unit view updated to 0.4.0", card["header"]);
        Assert.Equal("Adds a free camera.", card["text"]);
        Assert.Equal("true", card["until_closed"]);
        Assert.Equal("update", card["tone"]);
        Assert.Equal("15", card["seconds"]);
    }
}
