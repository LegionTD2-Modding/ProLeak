using System;
using System.Linq;
using ProLeak.Core.Config;
using ProLeak.Core.Lobby;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class LocalPlayBridgeTests : IDisposable
{
    private readonly PythonFixture _f;

    public LocalPlayBridgeTests(PythonFixture f)
    {
        _f = f;
        _f.Game.LocalPlays = 0;
        _f.Game.Local = null;
    }

    public void Dispose()
    {
        _f.Runtime.Bridge.GameModes.LobbyView = () => LobbyView.None;
        _f.Runtime.Config.Dev = false;
        _f.Runtime.Config.LocalGameElo = null;
        _f.Runtime.Config.LocalMap = null;
        _f.Runtime.Config.LocalAutoPick = null;
        LocalChoice.Parse(Plain).Choice!.ApplyTo(_f.Runtime.Config);
    }

    private const string Plain = "{\"teams\":null,\"cheats\":false,\"experimental\":[],\"special_mode\":null,\"arcade_modes\":[],\"gold_rush\":false,\"income_and_chill\":false}";

    private string? AsCore(Func<string?> call) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
        return call();
    }));

    [Fact]
    public void OnlyTheModsMenuStartsALocalGame()
    {
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Equal(0, _f.Game.LocalPlays);
        Assert.Null(AsCore(() => _f.Runtime.Bridge.PlayLocally()));
        Assert.Equal(1, _f.Game.LocalPlays);
    }

    [Fact]
    public void LocalGamesPlayOutsideDeveloperMode()
    {
        _f.Runtime.Config.Dev = false;
        Assert.Null(AsCore(() => _f.Runtime.Bridge.PlayLocally()));
        Assert.Null(AsCore(() => _f.Runtime.Bridge.PlayClassic(Plain)));
        Assert.Equal(2, _f.Game.LocalPlays);
    }

    [Fact]
    public void TheConfiguredGameEloReachesTheLocalGame()
    {
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Null(_f.Game.Local?.GameElo);
        _f.Runtime.Config.LocalGameElo = 2400;
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Equal(2400, _f.Game.Local?.GameElo);
    }

    [Fact]
    public void TheConfiguredMapReachesTheLocalGame()
    {
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Null(_f.Game.Local?.Map);
        _f.Runtime.Config.LocalMap = "legiontd2_2v2";
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Equal("legiontd2_2v2", _f.Game.Local?.Map);
    }

    [Fact]
    public void TheConfiguredAutoPickReachesTheLocalGame()
    {
        _f.Runtime.Config.LocalAutoPick = "random:random";
        _f.Runtime.Config.LocalAutoPickSeconds = 15;
        AsCore(() => _f.Runtime.Bridge.PlayLocally());
        Assert.Equal(("random:random", 15), (_f.Game.Local?.AutoPick, _f.Game.Local?.AutoPickSeconds));
    }

    [Fact]
    public void TheLegionTd2CardsChoicePlaysAndIsKeptForTheNextGame()
    {
        const string choice = "{\"teams\":2,\"cheats\":true,\"experimental\":[\"random_spawns\",\"shared_luck\"],\"special_mode\":\"giga_mercs\",\"arcade_modes\":[\"fog\",\"x2\"],"
            + "\"gold_rush\":false,\"income_and_chill\":true}";
        Assert.Throws<ArgumentException>(() => _f.Runtime.Bridge.PlayClassic(choice));
        Assert.Equal(0, _f.Game.LocalPlays);
        Assert.Null(AsCore(() => _f.Runtime.Bridge.PlayClassic(choice)));
        var local = _f.Game.Local!;
        Assert.Equal((2, true, "giga_mercs", true, false), (local.Teams, local.Sandbox, local.SpecialMode, local.IncomeAndChill, local.GoldRush));
        Assert.Equal(new[] { "random_spawns", "shared_luck" }, local.Experimental);
        Assert.Equal(new[] { "fog", "x2" }, local.ArcadeModes);
        var saved = CoreConfig.Load(_f.Runtime.Paths.CoreConfigPath);
        Assert.Equal((2, true, "giga_mercs"), (saved.LocalTeams, saved.LocalSandbox, saved.LocalSpecialMode));
        Assert.Equal(new[] { "fog", "x2" }, saved.LocalArcadeModes);
        // The card opens on it next time.
        Assert.Contains("\"special_mode\":\"giga_mercs\"", _f.Runtime.Bridge.ModesJson());
    }

    // A lobby this player leads (or not), with this many others in the menus.
    private void InLobby(int others, LobbyRole role = LobbyRole.Leader, MemberState state = MemberState.Menu, Team team = Team.None)
    {
        var members = Enumerable.Range(0, others + 1).Select(i => new LobbyMember(1UL + Convert.ToUInt64(i), "P" + i, "",
            team == Team.West ? 1 + i : team == Team.East ? 5 + i : 0, i == 0 ? MemberState.Menu : state,
            Array.Empty<PluginHeld>(), i == 0, "1.0.0", true)).ToList();
        _f.Runtime.Bridge.GameModes.LobbyView = () => new LobbyView(9000, role == LobbyRole.Leader ? 1UL : 2UL, role, InvitePolicy.Leader, members, "", "", false, false, null);
    }

    private string ClassicCard() => AsCore(() => ProLeak.Core.Text.Json.Write((ProLeak.Core.Text.JsonTree.Parse(_f.Runtime.Bridge.ModesJson())
        as System.Collections.Generic.IReadOnlyList<object?>)!.Cast<System.Collections.Generic.IReadOnlyDictionary<string, object?>>().First()["card"]))!;

    [Fact]
    public void TheLocalCardOpensForAnyLobbyAndTheChosenTableMustSeatIt()
    {
        InLobby(others: 3);
        Assert.Contains("\"reason\":\"\"", ClassicCard());
        Assert.Equal("ProLeak Local is for 1 player. The lobby has 4.", AsCore(() => _f.Runtime.Bridge.PlayClassic(Plain)));
        Assert.Equal("ProLeak Local is for 2 players. The lobby has 4.", AsCore(() => _f.Runtime.Bridge.PlayClassic(Plain.Replace("\"teams\":null", "\"teams\":1"))));
        Assert.Equal(0, _f.Game.LocalPlays);
        Assert.Null(_f.Runtime.Config.LocalTeams);
        Assert.Null(AsCore(() => _f.Runtime.Bridge.PlayClassic(Plain.Replace("\"teams\":null", "\"teams\":2"))));
        Assert.Equal(1, _f.Game.LocalPlays);
    }

    [Fact]
    public void TheLaneFeaturesDecideTheSeatsOfTheLobby()
    {
        string? Play(int teams, string features) => AsCore(() => _f.Runtime.Bridge.PlayClassic(
            Plain.Replace("\"teams\":null", "\"teams\":" + teams).Replace("\"experimental\":[]", "\"experimental\":[" + features + "]")));
        InLobby(others: 2);
        Assert.Equal("ProLeak Local is for 2 players. The lobby has 3.", Play(2, "\"no_enemy_team\""));
        Assert.Equal("ProLeak Local is for 1 player. The lobby has 3.", Play(4, "\"no_enemy_team\",\"every_lane\""));
        Assert.Equal(0, _f.Game.LocalPlays);
        // One player has the west, and friends may play the east.
        Assert.Null(Play(2, "\"every_lane\""));
        Assert.Equal(new[] { "every_lane" }, _f.Game.Local!.Experimental);
        InLobby(others: 1);
        Assert.Null(Play(2, "\"no_enemy_team\""));
        Assert.Equal(2, _f.Game.LocalPlays);
    }

    [Fact]
    public void TwoFriendsMayBothPlayEast()
    {
        InLobby(others: 1, team: Team.East);
        Assert.Contains("\"reason\":\"\"", ClassicCard());
        Assert.Equal("This mode has 1 seat on the East team. 2 players picked the East team.", AsCore(() => _f.Runtime.Bridge.PlayClassic(Plain.Replace("\"teams\":null", "\"teams\":1"))));
        Assert.Null(AsCore(() => _f.Runtime.Bridge.PlayClassic(Plain.Replace("\"teams\":null", "\"teams\":2"))));
        Assert.Equal(1, _f.Game.LocalPlays);
    }

    [Fact]
    public void TheLocalGameIsTheLeadersToStartWithEveryoneFree()
    {
        var twos = Plain.Replace("\"teams\":null", "\"teams\":2");
        _f.Runtime.Config.LocalTeams = 2;
        InLobby(others: 1, role: LobbyRole.Member);
        Assert.Contains("Only the leader starts a game.", ClassicCard());
        Assert.Equal("Only the leader starts a game.", AsCore(() => _f.Runtime.Bridge.PlayClassic(twos)));
        Assert.Equal("Only the leader starts a game.", AsCore(() => _f.Runtime.Bridge.PlayLocally()));
        InLobby(others: 1, state: MemberState.Busy);
        Assert.Equal("P1 is in another game.", AsCore(() => _f.Runtime.Bridge.PlayClassic(twos)));
        Assert.Equal(0, _f.Game.LocalPlays);
    }

    [Fact]
    public void AChoiceTheConfigWouldRefuseNeitherPlaysNorIsKept()
    {
        var problem = AsCore(() => _f.Runtime.Bridge.PlayClassic(Plain.Replace("\"special_mode\":null", "\"special_mode\":\"turbo\"")));
        Assert.Contains("special_mode", problem);
        Assert.Equal(0, _f.Game.LocalPlays);
        Assert.Null(_f.Runtime.Config.LocalSpecialMode);
    }
}
