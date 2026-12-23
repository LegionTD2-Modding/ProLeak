using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class UiProtocolTests
{
    [Theory]
    [InlineData("{\"op\":\"menu.click\",\"id\":\"kidev.a/menu/1\"}", "menu.click", "kidev.a")]
    [InlineData("{\"op\":\"event\",\"page\":\"core/mods\",\"wid\":\"core/mods/3\",\"kind\":\"click\"}", "event", "core")]
    [InlineData("{\"op\":\"ready\"}", "ready", "")]
    [InlineData("{\"op\":\"postgame.reopen\"}", "postgame.reopen", "")]
    [InlineData("{\"op\":\"playback.control\",\"id\":\"core/playback\",\"button\":\"pause\"}", "playback.control", "core")]
    [InlineData("{\"op\":\"unitmenu.pick\",\"id\":\"core/unitmenu/4\"}", "unitmenu.pick", "core")]
    [InlineData("{\"op\":\"fit\",\"page\":\"core/mods\",\"name\":\"recordings\",\"rows\":6}", "fit", "core")]
    [InlineData("{\"op\":\"page.shown\",\"page\":\"core/mods\"}", "page.shown", "core")]
    public void AcceptsKnownMessagesAndFindsTheOwner(string json, string op, string owner)
    {
        var m = UiProtocol.Incoming(json)!;
        Assert.Equal((op, owner), (m.Op, m.Owner));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("{\"op\":\"eval\",\"id\":\"a.b/x\"}")]
    [InlineData("{\"op\":\"menu.click\"}")]
    [InlineData("{\"op\":\"menu.click\",\"id\":\"no-owner\"}")]
    [InlineData("{\"op\":\"menu.click\",\"id\":\"BAD ID/x\"}")]
    [InlineData("{\"op\":\"event\",\"page\":\"a.b/p\",\"wid\":\"c.d/p/1\",\"kind\":\"click\"}")]
    [InlineData("{\"op\":\"menu.click\",\"id\":\"kidev.a/menu/1\"}\n---\n{\"op\":\"ready\"}")]
    [InlineData("{\"op\":\"js\",\"id\":\"kidev.a/x\",\"evt\":\"e\",\"data\":!!binary aGk=}")]
    [InlineData("{op: menu.click, id: kidev.a/menu/1}")]
    [InlineData("{\"op\":\"menu.click\",\"id\":\"kidev.a/menu/1\",}")]
    public void RefusesMalformedOrHostileIncoming(string json) => Assert.Null(UiProtocol.Incoming(json));

    // Every message the game's page sends ProLeak is one the protocol knows: an op it does not is
    // dropped before Python hears it.
    [Fact]
    public void EveryOpThePageSendsIsKnown()
    {
        var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "versions.yml"))) { dir = dir.Parent; }
        Assert.NotNull(dir);
        var sent = System.IO.Directory.GetFiles(System.IO.Path.Combine(dir!.FullName, "ui"), "*.js")
            .SelectMany(f => System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(f), "op: '([a-z._]+)'").Select(m => m.Groups[1].Value))
            .Concat(new[] { "history.watch", "history.share" })
            .Distinct().ToList();
        Assert.Contains("fit", sent);
        Assert.Equal(new string[0], sent.Where(op => !UiProtocol.IncomingOps.Contains(op)).ToArray());
    }

    [Fact]
    public void APageOverTheIncomingLimitGoesOutWhole() =>
        Assert.Null(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"page.set\",\"id\":\"a.b/p\",\"title\":\"T\",\"tree\":{\"type\":\"text\",\"props\":{\"text\":\""
            + new string('x', 200000) + "\"}}}"));

    [Fact]
    public void RefusesAnOutgoingMessageOverItsLimitAndSaysHowBig() =>
        Assert.StartsWith("message too large (", UiProtocol.CheckOutgoing("a.b", "{\"op\":\"page.set\",\"id\":\"a.b/p\",\"title\":\"T\",\"tree\":{\"type\":\"text\",\"props\":{\"text\":\""
            + new string('x', UiProtocol.MaxOutgoingBytes) + "\"}}}"));

    [Fact]
    public void RefusesOversizedIncoming() =>
        Assert.Null(UiProtocol.Incoming("{\"op\":\"js\",\"id\":\"a.b/x\",\"evt\":\"e\",\"data\":\"" + new string('x', 70000) + "\"}"));

    [Fact]
    public void OutgoingIdsMustBelongToTheSender()
    {
        Assert.Null(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"menu.add\",\"menu\":\"main\",\"item\":{\"id\":\"a.b/menu/1\",\"label\":\"X\"}}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"menu.add\",\"menu\":\"main\",\"item\":{\"id\":\"c.d/menu/1\",\"label\":\"X\"}}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"page.remove\",\"id\":\"core/mods\"}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"exec\",\"id\":\"a.b/x\"}"));
        Assert.Null(UiProtocol.CheckOutgoing("core", "{\"op\":\"playback.bar\",\"id\":\"core/playback\",\"show\":true}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"playback.bar\",\"id\":\"core/playback\",\"show\":true}"));
        Assert.Null(UiProtocol.CheckOutgoing("core", "{\"op\":\"waves.debug\",\"id\":\"core/waves\",\"on\":true}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"waves.debug\",\"id\":\"core/waves\",\"on\":true}"));
        Assert.Equal("core", UiProtocol.Incoming("{\"op\":\"waves.cheat\",\"id\":\"core/waves\",\"wave\":7}")!.Owner);
        foreach (var op in new[] { "overview.shown", "overview.layout", "overview.hover", "overview.players", "overview.waves", "overview.key" })
        {
            Assert.Null(UiProtocol.CheckOutgoing("core", "{\"op\":\"" + op + "\",\"id\":\"core/overview\"}"));
            Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"" + op + "\",\"id\":\"core/overview\"}"));
        }
        // What the server tells for the HUD goes on as text in `data`, which is no id.
        foreach (var op in new[] { "hud.cooldowns", "hud.unit_spells" })
        {
            Assert.Null(UiProtocol.CheckOutgoing("core", "{\"op\":\"" + op + "\",\"id\":\"core/x\",\"data\":\"{\\\"lines\\\":[],\\\"rate\\\":1}\"}"));
            Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"" + op + "\",\"id\":\"core/x\",\"data\":\"{}\"}"));
        }
        Assert.Null(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"hud.end_banner\",\"id\":\"a.b/endbanner\",\"text\":\"12:34\",\"image\":\"proleak/modes/a.b/time.png\"}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"hud.end_banner\",\"id\":\"c.d/endbanner\",\"text\":\"12:34\"}"));
        Assert.Null(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"hud.image_popup\",\"id\":\"a.b/popup\",\"image\":\"proleak/modes/a.b/won.png\"}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"hud.image_popup\",\"id\":\"c.d/popup\",\"image\":\"proleak/modes/a.b/won.png\"}"));
        Assert.Equal("core", UiProtocol.Incoming("{\"op\":\"hud.spell\",\"id\":\"core/unit_spells\",\"key\":\"health\",\"unit\":7}")!.Owner);
        foreach (var op in new[] { "board.set", "board.remove", "waves.set", "hud.king_bar", "hud.buttons", "hud.objectives", "hud.hide", "hud.screen", "hud.ready" })
        {
            Assert.Null(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"" + op + "\",\"id\":\"a.b/x\"}"));
            Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"" + op + "\",\"id\":\"c.d/x\"}"));
        }
        Assert.Equal("core", UiProtocol.Incoming("{\"op\":\"overview.hover\",\"id\":\"core/overview\",\"player\":3}")!.Owner);
        Assert.Equal("a.b", UiProtocol.Incoming("{\"op\":\"hud.click\",\"id\":\"a.b/buttons\",\"key\":\"start\"}")!.Owner);
        Assert.Equal("core", UiProtocol.Incoming("{\"op\":\"overview.go\",\"id\":\"core/overview\",\"player\":3}")!.Owner);
        Assert.Equal("core", UiProtocol.Incoming("{\"op\":\"overview.point\",\"id\":\"core/overview\",\"x\":0.5,\"y\":0.5}")!.Owner);
        Assert.Equal("core", UiProtocol.Incoming("{\"op\":\"chat.muted\",\"id\":\"core/chat\",\"muted\":true}")!.Owner);
        Assert.Equal("core", UiProtocol.Incoming("{\"op\":\"cursor.point\",\"id\":\"core/playback\",\"on\":true}")!.Owner);
        Assert.Equal("core", UiProtocol.Incoming("{\"op\":\"cameras.tune\",\"id\":\"core/cameras\",\"key\":\"width\",\"step\":1}")!.Owner);
        Assert.Equal("core", UiProtocol.Incoming("{\"op\":\"gamemenu.through\",\"id\":\"core/gamemenu\",\"on\":true}")!.Owner);
        Assert.Equal("core", UiProtocol.Incoming("{\"op\":\"core.restart\",\"id\":\"core/restart\"}")!.Owner);
        Assert.Null(UiProtocol.CheckOutgoing("core", "{\"op\":\"page.open\",\"id\":\"core/mods\"}"));
        Assert.Null(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"toast\",\"header\":\"h\",\"text\":\"t\",\"seconds\":3}"));
    }

    [Fact]
    public void OnlyTheCoreOpensTheUnitMenu()
    {
        const string Menu = "{\"op\":\"unitmenu.open\",\"id\":\"core/unitmenu/2\",\"header\":\"Peewee\",\"x\":0.5,\"y\":0.5,\"items\":[]}";
        Assert.Null(UiProtocol.CheckOutgoing("core", Menu));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", Menu));
    }

    [Fact]
    public void OnlyTheCoreShowsItsLogo()
    {
        const string Logo = "{\"op\":\"logo.loading\",\"id\":\"core/logo\",\"show\":true}";
        Assert.Null(UiProtocol.CheckOutgoing("core", Logo));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", Logo));
    }

    [Fact]
    public void OnlyTheCoreShowsTheLoadingPopup()
    {
        const string Screen = "{\"op\":\"loading\",\"id\":\"core/loading\",\"show\":true,\"startup\":true}";
        Assert.Null(UiProtocol.CheckOutgoing("core", Screen));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", Screen));
    }

    [Fact]
    public void RefusesDeepNestingBeforeParsing()
    {
        var deep = "{\"op\":\"js\",\"id\":\"kidev.a/x\",\"evt\":\"e\",\"data\":" + new string('[', 3000) + new string(']', 3000) + "}";
        Assert.Null(UiProtocol.Incoming(deep));
        Assert.Contains("nested", UiProtocol.LastRefusal);
        Assert.NotNull(UiProtocol.CheckOutgoing("kidev.a", "{\"op\":\"toast\",\"text\":" + new string('[', 100) + new string(']', 100) + "}"));
    }

    [Fact]
    public void AcceptsNestingUpToTheLimit()
    {
        var ok = "{\"op\":\"js\",\"id\":\"kidev.a/x\",\"evt\":\"e\",\"data\":" + new string('[', 60) + "1" + new string(']', 60) + "}";
        Assert.NotNull(UiProtocol.Incoming(ok));
    }
}

public class ModesScreenProtocolTests
{
    [Fact]
    public void OnlyTheCoreShowsTheModesScreen()
    {
        Assert.Null(ProLeak.Core.Ui.UiProtocol.CheckOutgoing("core", "{\"op\":\"modes.cards\",\"id\":\"core/modes\",\"cards\":[]}"));
        Assert.NotNull(ProLeak.Core.Ui.UiProtocol.CheckOutgoing("a.b", "{\"op\":\"modes.cards\",\"id\":\"core/modes\",\"cards\":[]}"));
    }

    [Fact]
    public void ACardClickBelongsToTheOwnerOfItsId()
    {
        Assert.Equal("core", ProLeak.Core.Ui.UiProtocol.Incoming("{\"op\":\"modes.play\",\"id\":\"core/modes\",\"mode\":\"a.b:rev\"}")!.Owner);
        Assert.Null(ProLeak.Core.Ui.UiProtocol.Incoming("{\"op\":\"modes.play\",\"mode\":\"a.b:rev\"}"));
    }

    [Fact]
    public void TheMatchHistorysRecordingsGoOutAndItsWatchComesBackForTheCoreOnly()
    {
        Assert.Null(ProLeak.Core.Ui.UiProtocol.CheckOutgoing("core", "{\"op\":\"history.recordings\",\"id\":\"core/history\",\"rows\":{}}"));
        Assert.NotNull(ProLeak.Core.Ui.UiProtocol.CheckOutgoing("a.b", "{\"op\":\"history.recordings\",\"id\":\"core/history\",\"rows\":{}}"));
        Assert.Equal("core", ProLeak.Core.Ui.UiProtocol.Incoming("{\"op\":\"history.watch\",\"id\":\"core/history\",\"file\":\"x.ltd2demo\"}")!.Owner);
        Assert.Null(ProLeak.Core.Ui.UiProtocol.Incoming("{\"op\":\"history.watch\",\"file\":\"x.ltd2demo\"}"));
        Assert.Equal("core", ProLeak.Core.Ui.UiProtocol.Incoming("{\"op\":\"history.share\",\"id\":\"core/history\",\"file\":\"x.ltd2demo\"}")!.Owner);
        Assert.Null(ProLeak.Core.Ui.UiProtocol.Incoming("{\"op\":\"history.share\",\"file\":\"x.ltd2demo\"}"));
    }
}
