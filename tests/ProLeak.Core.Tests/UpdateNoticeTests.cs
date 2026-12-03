using System.Collections.Generic;
using ProLeak.Core.Distribution;
using ProLeak.Core.Text;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.Core.Tests;

public class UpdateNoticeTests
{
    [Fact]
    public void APluginNoticeIsItsNameVersionAndNotes()
    {
        var n = UpdateNotice.ForPlugin("Unit view", new RegistryVersion(SemVer.Parse("0.4.0"), new string('a', 40), "Adds a free camera."));
        Assert.Equal(("Unit view updated to 0.4.0", "Adds a free camera."), (n.Header, n.Text));
    }

    [Fact]
    public void AProLeakNoticeSaysOnlyToRestart()
    {
        var n = UpdateNotice.ForCore(SemVer.Parse("0.4.0"));
        Assert.Equal(("ProLeak updated to 0.4.0", "Restart the game to use it.", "Restart the game"), (n.Header, n.Text, n.Restart));
    }

    [Fact]
    public void OnlyAProLeakCardCarriesTheRestartButton()
    {
        var core = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(UpdateNotice.ForCore(SemVer.Parse("0.4.0")).ToastJson()));
        Assert.Equal("Restart the game", core["restart"]);
        var plugin = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(
            UpdateNotice.ForPlugin("Unit view", new RegistryVersion(SemVer.Parse("0.4.0"), new string('a', 40), "Adds a free camera.")).ToastJson()));
        Assert.False(plugin.ContainsKey("restart"));
    }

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
