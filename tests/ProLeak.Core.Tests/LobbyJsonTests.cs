using System;
using System.Linq;
using System.Text.Json;
using ProLeak.Core.Lobby;
using Xunit;

namespace ProLeak.Core.Tests;

public class LobbyJsonTests
{
    private static JsonElement Read(string json) => JsonDocument.Parse(json).RootElement;

    [Fact]
    public void NoLobbyIsAnEmptyViewSteamCanOpen()
    {
        var j = Read(LobbyJson.Write(LobbyView.None, _ => ""));
        Assert.True(j.GetProperty("available").GetBoolean());
        Assert.Equal("none", j.GetProperty("role").GetString());
        Assert.Equal(0, j.GetProperty("members").GetArrayLength());
        Assert.False(j.GetProperty("running").GetBoolean());
    }

    [Fact]
    public void AViewCarriesItsMembersAndRules()
    {
        var members = new[]
        {
            new LobbyMember(76561198000000001UL, "Lea", "AAAAAAAAAAAAAAAA", 2, MemberState.Game, Array.Empty<PluginHeld>(), true, "0.7.0", true),
            new LobbyMember(76561198000000002UL, "Ann", "BBBBBBBBBBBBBBBB", 0, MemberState.Installing, Array.Empty<PluginHeld>(), false, "0.6.9", false),
        };
        var view = new LobbyView(9000, 76561198000000002UL, LobbyRole.Member, InvitePolicy.All, members, "p.x:duel", "tok", true, true, "0.7.0", new[] { 3, 7 }, new[] { 4 },
            new[] { new LobbyChat(1, 76561198000000001UL, "Lea", "gl hf") }, everyonePauses: false);
        var j = Read(LobbyJson.Write(view, id => id == 76561198000000001UL ? "https://avatars/lea.png" : ""));
        Assert.Equal(("member", "all", "p.x:duel", true, true, "0.7.0"),
            (j.GetProperty("role").GetString(), j.GetProperty("policy").GetString(), j.GetProperty("mode").GetString(), j.GetProperty("running").GetBoolean(),
                j.GetProperty("rejoin").GetBoolean(), j.GetProperty("update_to").GetString()));
        var lea = j.GetProperty("members")[0];
        Assert.Equal(("76561198000000001", "AAAAAAAAAAAAAAAA"), (lea.GetProperty("steam").GetString(), lea.GetProperty("playfab").GetString()));
        Assert.Equal(new[] { 3, 7 }, j.GetProperty("bots").EnumerateArray().Select(b => b.GetInt32()));
        Assert.False(j.GetProperty("everyone_pauses").GetBoolean());
        Assert.Equal(new[] { 4 }, j.GetProperty("locked").EnumerateArray().Select(b => b.GetInt32()));
        var said = j.GetProperty("chat")[0];
        Assert.Equal(("76561198000000001", "Lea", "gl hf", false),
            (said.GetProperty("steam").GetString(), said.GetProperty("name").GetString(), said.GetProperty("text").GetString(), said.GetProperty("me").GetBoolean()));
        Assert.Equal(2, lea.GetProperty("slot").GetInt32());
        Assert.Equal(("Lea", "west", "game", true, true, "0.7.0", "https://avatars/lea.png", false),
            (lea.GetProperty("name").GetString(), lea.GetProperty("team").GetString(), lea.GetProperty("state").GetString(), lea.GetProperty("leader").GetBoolean(),
                lea.GetProperty("same_version").GetBoolean(), lea.GetProperty("version").GetString(), lea.GetProperty("avatar").GetString(), lea.GetProperty("me").GetBoolean()));
        var ann = j.GetProperty("members")[1];
        Assert.Equal(0, ann.GetProperty("slot").GetInt32());
        Assert.Equal(("none", "installing", false, false, true),
            (ann.GetProperty("team").GetString(), ann.GetProperty("state").GetString(), ann.GetProperty("leader").GetBoolean(),
                ann.GetProperty("same_version").GetBoolean(), ann.GetProperty("me").GetBoolean()));
    }
}
