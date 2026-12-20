using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Lobby;
using ProLeak.Server;
using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

// A mode with a seat function: it places the lobby on lanes, its card shows the refusal, and its
// setup reads the lanes but cannot change them.
[Collection("python")]
public sealed class ModeSeatingTests : IDisposable
{
    private const string LeaAccount = "LLLLLLLLLLLLLLLL";
    private const string AnnAccount = "AAAAAAAAAAAAAAAA";
    private readonly PythonFixture _f;

    public ModeSeatingTests(PythonFixture f)
    {
        _f = f;
        _f.Game.ModePlayed = null;
        _f.Main.Run(() =>
        {
            using (Py.GIL()) { PythonEngine.Exec("import proleak._runtime as r\nr._mode_seen = []"); }
        });
    }

    public void Dispose() => _f.Runtime.Bridge.GameModes.LobbyView = () => LobbyView.None;

    private string Plugin(string stem, string main)
    {
        var id = PluginKit.UniqueId(stem);
        PluginKit.Write(_f.Runtime.Paths.Plugins, id, "import proleak._runtime as r\nfrom proleak import modes\nseen = r._mode_seen\n" + main);
        _f.Main.Run(() => _f.Runtime.Plugins.DiscoverAndLoad());
        Assert.True(_f.Runtime.Plugins.IsRunning(id), string.Join("\n", _f.Errors.Select(e => e.Tb)));
        return id;
    }

    private string Seen() => _f.Main.Run(() =>
    {
        using (Py.GIL()) { return PythonEngine.Eval("','.join(__import__('proleak._runtime').__dict__['_runtime']._mode_seen)").ToString() ?? ""; }
    });

    private static LobbyMember Member(ulong steam, string name, string account, int slot, bool leader, MemberState state = MemberState.Menu) =>
        new(steam, name, account, slot, state, Array.Empty<PluginHeld>(), leader, "0.8.0", true);

    private void Lobby(params LobbyMember[] members) =>
        _f.Runtime.Bridge.GameModes.LobbyView = () => new LobbyView(9000, 1, LobbyRole.Leader, InvitePolicy.Leader, members, "", "", false, false, null);

    private void Pair(string annAccount = AnnAccount, MemberState annState = MemberState.Menu) =>
        Lobby(Member(1, "Lea", LeaAccount, 1, true), Member(2, "Ann", annAccount, 5, false, annState));

    private string? PlayAsCore(string mode) => _f.Main.Run(() => _f.Host.Run(() =>
    {
        using var caller = _f.Host.Caller.Enter(ProLeak.Core.Logging.LogHub.CoreSource);
        return _f.Runtime.Bridge.ModePlay(mode);
    }));

    private string Reason(string id, string name) => _f.Main.Run(() =>
    {
        var modes = _f.Runtime.Bridge.GameModes;
        return modes.Card(modes.Catalog.Find($"{id}:{name}", null)!).Reason;
    });

    private string? Prepare(MatchOptions o) => _f.Main.Run(() => _f.Game.ModePlayed!.Value.Prepare(o));

    [Fact]
    public void ASeatModeGetsItsLanesBeforeSetup()
    {
        var id = Plugin("seatfirst", @"
@modes.mode('duel', title='Duel', subtitle='One a side.', seat=modes.seat_default)
def setup(game):
    seen.append(game.lanes[1].kind + ' ' + game.lanes[5].kind + ' ' + game.lanes[2].kind)
");
        Pair();
        Assert.Null(PlayAsCore($"{id}:duel"));
        var o = new MatchOptions();
        Assert.Null(Prepare(o));
        Assert.Equal("human human closed", Seen());
        Assert.Equal(1, o.HostSlot);
        Assert.Equal(AnnAccount, o.Guests[5].PlayFabId);
        Assert.True(o.LanesFixed);
    }

    [Fact]
    public void ABotTheSeatFunctionPlacesPlaysItsLane()
    {
        var id = Plugin("seatbot", @"
@modes.mode('bot', title='Bot', subtitle='One bot.', seat=lambda lobby: {1: lobby.players[0], 5: modes.bots.basic(king_heal=0.5)})
def setup(game):
    pass
");
        Assert.Null(PlayAsCore($"{id}:bot"));
        var o = new MatchOptions();
        Assert.Null(Prepare(o));
        Assert.Equal(new[] { (1, SlotKind.Human), (5, SlotKind.Bot) }, o.Slots.Select(s => (s.Slot, s.Kind)));
        Assert.Equal(0.5f, o.BotKingHeal[5]);
    }

    [Fact]
    public void APlayerAloneIsTheLobbysOnlyOtherAndPlaysAlone()
    {
        var id = Plugin("seatsolo", @"
def seat(lobby):
    seen.append(f'{lobby.solo} {len(lobby.others)} {lobby.others[0].me}')
    return modes.seat_default(lobby)

@modes.mode('alone', title='Alone', subtitle='Solo.', seat=seat)
def setup(game):
    pass
");
        Assert.Null(PlayAsCore($"{id}:alone"));
        var o = new MatchOptions();
        Assert.Null(Prepare(o));
        Assert.StartsWith("True 1 True", Seen());
        Assert.Equal(new[] { (1, SlotKind.Human) }, o.Slots.Select(s => (s.Slot, s.Kind)));
        Assert.Empty(o.Guests);
    }

    [Fact]
    public void ASeatModesSetupCannotChangeLanes()
    {
        var id = Plugin("seatlock", @"
@modes.mode('locked', title='Locked', subtitle='Fixed.', seat=modes.seat_default)
def setup(game):
    game.lanes[2].human()
");
        Assert.Null(PlayAsCore($"{id}:locked"));
        Assert.Equal($"the mode {id}:locked could not be set up: lanes come from the mode's seat function", Prepare(new MatchOptions()));
    }

    [Fact]
    public void TheCardShowsTheSeatFunctionsRefusal()
    {
        var id = Plugin("seatno", @"
@modes.mode('one', title='One', subtitle='One.', seat=lambda lobby: modes.refuse('One is for one player.') if len(lobby.players) > 1 else {1: lobby.players[0]})
def setup(game):
    pass
");
        Assert.Equal("", Reason(id, "one"));
        Pair();
        Assert.Equal("One is for one player.", Reason(id, "one"));
        Assert.Equal("One is for one player.", PlayAsCore($"{id}:one"));
        Assert.Null(_f.Game.ModePlayed);
    }

    [Theory]
    [InlineData("raise ValueError('oops')")]
    [InlineData("return 'text'")]
    [InlineData("return {9: lobby.players[0], 1: lobby.players[1]}")]
    [InlineData("return {1: lobby.players[0]}")]
    [InlineData("return {1: lobby.players[0], 5: lobby.players[0]}")]
    [InlineData("return {1: lobby.players[1], 5: lobby.players[0], 2: lobby.players[1]}")]
    public void ABrokenSeatResultDisablesTheCard(string body)
    {
        var id = Plugin("seatbad", $@"
def seat(lobby):
    {body}

@modes.mode('bad', title='Bad', subtitle='Broken.', seat=seat)
def setup(game):
    pass
");
        Pair();
        Assert.Equal("This mode could not seat the lobby.", Reason(id, "bad"));
        Assert.Contains(_f.Ring.Snapshot(id), r => r.Level == ProLeak.Core.Logging.LogLevel.Warning && r.Message.StartsWith($"the mode {id}:bad could not seat the lobby: ", StringComparison.Ordinal));
    }

    [Fact]
    public void TheCardWaitsForEveryoneToSignIn()
    {
        var id = Plugin("seatsign", @"
@modes.mode('duel', title='Duel', subtitle='Two.', seat=modes.seat_default)
def setup(game):
    pass
");
        Pair(annAccount: "");
        Assert.Equal("Ann is not signed in to Legion TD 2 yet.", Reason(id, "duel"));
    }

    [Fact]
    public void TheMembersChecksStillApply()
    {
        var id = Plugin("seatbusy", @"
@modes.mode('duel', title='Duel', subtitle='Two.', seat=modes.seat_default)
def setup(game):
    pass
");
        Pair(annState: MemberState.Busy);
        Assert.Equal("Ann is in another game.", Reason(id, "duel"));
    }

    [Fact]
    public void AModeWithoutSeatKeepsItsLaneTable()
    {
        var id = Plugin("seatnone", @"
@modes.mode('table', title='Table', subtitle='Own lanes.')
def setup(game):
    game.lanes[1].human()
    game.lanes[2].bot(modes.bots.basic())
");
        Assert.Null(PlayAsCore($"{id}:table"));
        var o = new MatchOptions();
        Assert.Null(Prepare(o));
        Assert.False(o.LanesFixed);
        Assert.Equal(new[] { 1, 2 }, o.Slots.Select(s => s.Slot));
    }
}
