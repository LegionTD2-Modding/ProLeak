using System.Linq;
using System.Text;
using ProLeak.Core.Lobby;
using Xunit;

namespace ProLeak.Core.Tests;

public class LobbyDataTests
{
    [Fact]
    public void PluginsRoundTripWithTheirDeveloperMark()
    {
        var held = new[] { new PluginHeld("kidev.weekly-revenge", "1.1.0", false), new PluginHeld("kidev.gate-breaker", "1.0.2", true) };
        var text = MemberData.WritePlugins(held);
        Assert.Equal("kidev.weekly-revenge@1.1.0,kidev.gate-breaker@1.0.2*", text);
        var back = MemberData.ReadPlugins(text);
        Assert.Equal(held.Select(p => (p.Id, p.Version, p.Dev)), back.Select(p => (p.Id, p.Version, p.Dev)));
    }

    [Fact]
    public void PluginsTruncateWholeEntries()
    {
        var many = Enumerable.Range(0, 400).Select(i => new PluginHeld("author.some-long-plugin-name-" + i, "10.20.30", false)).ToList();
        var text = MemberData.WritePlugins(many);
        Assert.True(Encoding.UTF8.GetByteCount(text) <= MemberData.MostPluginBytes);
        var back = MemberData.ReadPlugins(text);
        Assert.NotEmpty(back);
        Assert.Equal(many.Take(back.Count).Select(p => p.Id), back.Select(p => p.Id));
        Assert.All(back, p => Assert.Equal("10.20.30", p.Version));
    }

    [Fact]
    public void BrokenPluginEntriesAreSkipped()
    {
        Assert.Equal(new[] { "a" }, MemberData.ReadPlugins("a@1.0.0,@2,b@,c").Select(p => p.Id));
        Assert.Empty(MemberData.ReadPlugins(""));
    }

    [Theory]
    [InlineData(1, "1")]
    [InlineData(8, "8")]
    [InlineData(0, "")]
    public void SlotsRoundTrip(int slot, string text)
    {
        Assert.Equal(text, MemberData.WriteSlot(slot));
        Assert.Equal(slot, MemberData.ReadSlot(text));
    }

    [Theory]
    [InlineData("9")]
    [InlineData("0")]
    [InlineData("red")]
    [InlineData("01")]
    [InlineData(" 3")]
    public void AnythingButASlotIsNoTeam(string text) => Assert.Equal(0, MemberData.ReadSlot(text));

    [Fact]
    public void ASlotNamesItsTeam()
    {
        Assert.Equal(new[] { Team.None, Team.West, Team.West, Team.East, Team.East },
            new[] { 0, 1, 4, 5, 8 }.Select(MemberData.TeamOf));
    }

    [Theory]
    [InlineData(MemberState.Menu, "menu")]
    [InlineData(MemberState.Busy, "busy")]
    [InlineData(MemberState.Installing, "installing")]
    [InlineData(MemberState.Game, "game")]
    public void StatesRoundTrip(MemberState state, string text)
    {
        Assert.Equal(text, MemberData.WriteState(state));
        Assert.Equal(state, MemberData.ReadState(text));
    }

    [Fact]
    public void AnUnknownStateIsMenu() => Assert.Equal(MemberState.Menu, MemberData.ReadState("dancing"));

    [Fact]
    public void IdsRoundTripAndSkipJunk()
    {
        Assert.Equal("76561198000000001,76561198000000002", MemberData.WriteIds(new[] { 76561198000000001UL, 76561198000000002UL }));
        Assert.Equal(new[] { 76561198000000001UL, 76561198000000002UL }, MemberData.ReadIds("76561198000000001,x,0,76561198000000002"));
        Assert.Empty(MemberData.ReadIds(""));
    }

    [Fact]
    public void LinesRoundTrip()
    {
        var line = new LobbyLine(LobbyLine.Install, new[] { 1UL, 2UL }, new[] { "kidev.weekly-revenge", "1.1.0", "kidev.weekly-revenge:revenge" });
        Assert.Equal("pl1 install 1,2 kidev.weekly-revenge 1.1.0 kidev.weekly-revenge:revenge", line.Format());
        var back = LobbyLine.Parse(line.Format())!;
        Assert.Equal(LobbyLine.Install, back.Op);
        Assert.Equal(new[] { 1UL, 2UL }, back.To);
        Assert.Equal(line.Args, back.Args);
    }

    [Fact]
    public void ALineToNobodyInParticularGoesToEveryone()
    {
        var line = new LobbyLine(LobbyLine.Declined, System.Array.Empty<ulong>(), new[] { "kidev.weekly-revenge" });
        Assert.Equal("pl1 declined - kidev.weekly-revenge", line.Format());
        Assert.Empty(LobbyLine.Parse(line.Format())!.To);
    }

    [Theory]
    [InlineData("pl2 install 1 x 1 y")]
    [InlineData("pl1 dance 1")]
    [InlineData("pl1 leave x removed")]
    [InlineData("pl1 leave 1")]
    [InlineData("pl1 install 1 a b")]
    [InlineData("hello")]
    [InlineData("")]
    public void MalformedLinesAreNull(string text) => Assert.Null(LobbyLine.Parse(text));

    [Fact]
    public void LongLinesAreNull() => Assert.Null(LobbyLine.Parse("pl1 declined - " + new string('a', LobbyLine.MostBytes)));
}
