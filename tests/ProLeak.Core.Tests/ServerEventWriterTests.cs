using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using Xunit;

namespace ProLeak.Core.Tests;

[Collection("curated state")]
public class ServerEventWriterTests : IDisposable
{
    public ServerEventWriterTests()
    {
        WaveChanges.Reset();
        GameLookups.LocalPlayer = () => 3;
        GameLookups.ByDescription = d => d switch
        {
            "snail_desc" => ("units", "snail_unit_id"),
            "imp_desc" => ("units", "imp_unit_id"),
            "stash_desc" => ("researches", "upgrade_stash_research_id"),
            _ => null,
        };
        GameLookups.HudItem = (module, id) => (module, id) switch
        {
            ("units", "imp_unit_id") => ("icons/Imp.png", "imp_desc"),
            ("researches", "upgrade_stash_research_id") => ("icons/Stash.png", "stash_desc"),
            _ => null,
        };
    }

    public void Dispose()
    {
        WaveChanges.Reset();
        GameLookups.LocalPlayer = () => -1;
        GameLookups.ByDescription = _ => null;
        GameLookups.HudItem = (_, _) => null;
    }

    private static void Edit(string message, Dictionary<string, object?> fields, string ev, Action<EventContext> edit) =>
        Assert.Null(RequestEdits.Raise(message, fields, ev, edit));

    private static string HireSignal(string amount) => Signal.Render("wants_to_hire_need_mythium", new[] { "icons/Snail.png", "|proper(snail_desc)", amount });

    [Fact]
    public void ChatReceivedEditsTextSenderNameAndAllChat()
    {
        var game = new Dictionary<string, object?> { ["message"] = "hi", ["player"] = 2, ["allChat"] = false, ["timestamp"] = 5L };
        Edit("UpdateChatTimelineMessage", game, "chat.received", ev =>
        {
            ev.SetString("text", "hello");
            ev.SetBool("all_chat", true);
        });
        Assert.Equal<(object?, object?)>(("hello", true), (game["message"], game["allChat"]));
        var room = new Dictionary<string, object?> { ["message"] = "hi", ["displayName"] = "Ann", ["timestamp"] = 5L };
        Edit("ChatRoomChatMessage", room, "chat.received", ev => ev.SetString("sender_name", "Bob"));
        Assert.Equal("Bob", room["displayName"]);
    }

    [Fact]
    public void EmoteReceivedEditsPlayerAndEmote()
    {
        var m = new Dictionary<string, object?> { ["player"] = 2, ["emoteIndex"] = 1 };
        Edit("ReceiveEmoteMessage", m, "emote.received", ev =>
        {
            ev.SetLong("player", 4);
            ev.SetLong("emote", 6);
        });
        Assert.Equal((4, 6), (m["player"], m["emoteIndex"]));
    }

    [Fact]
    public void PingReceivedEditsSenderKindAndPoint()
    {
        var m = new Dictionary<string, object?>
        {
            ["player"] = 2, ["pingType"] = "Regular", ["point"] = new Dictionary<string, object?> { ["x"] = 1f, ["z"] = 2f },
        };
        Edit("MapPingMessage", m, "ping.received", ev =>
        {
            ev.SetLong("sender", 5);
            ev.SetString("kind", "leaked_them");
            ev.SetDouble("z", -7.5);
        });
        var point = (m["point"] as IDictionary<string, object?>)!;
        Assert.Equal((5, "LeakedThem", 1f, -7.5f), (m["player"], m["pingType"], point["x"], point["z"]));
    }

    [Fact]
    public void UnknownPingKindIsRefused()
    {
        var m = new Dictionary<string, object?>
        {
            ["player"] = 2, ["pingType"] = "Regular", ["point"] = new Dictionary<string, object?> { ["x"] = 1f, ["z"] = 2f },
        };
        Assert.IsType<FieldTypeException>(RequestEdits.Raise("MapPingMessage", m, "ping.received", ev => ev.SetString("kind", "none")));
        Assert.IsType<FieldTypeException>(RequestEdits.Raise("MapPingMessage", m, "ping.received", ev => ev.SetString("kind", "dance")));
        Assert.Equal("Regular", m["pingType"]);
    }

    [Fact]
    public void SignalReceivedEditsRerenderTheText()
    {
        var m = new Dictionary<string, object?> { ["player"] = 2, ["message"] = HireSignal("12"), ["allChat"] = false };
        Edit("UpdateChatTimelineMessage", m, "signal.received", ev =>
        {
            ev.SetLong("player", 6);
            ev.SetString("type", "imp_unit_id");
            ev.SetLong("amount", 0);
        });
        Assert.Equal(6, m["player"]);
        Assert.Equal(Signal.Render("wants_to_hire_need_mythium", new[] { "icons/Imp.png", "|proper(imp_desc)", "" }), m["message"]);
        Edit("UpdateChatTimelineMessage", m, "signal.received", ev => ev.SetString("research", "upgrade_stash_research_id"));
        Assert.Equal(Signal.Render("wants_to_hire_need_mythium", new[] { "icons/Stash.png", "|proper(stash_desc)", "" }), m["message"]);
    }

    [Fact]
    public void SignalReceivedRefusesAnItemTheGameLacksAndASignalWithoutOne()
    {
        var m = new Dictionary<string, object?> { ["player"] = 2, ["message"] = HireSignal("12"), ["allChat"] = false };
        Assert.IsType<FieldTypeException>(RequestEdits.Raise("UpdateChatTimelineMessage", m, "signal.received", ev => ev.SetString("type", "nope_unit_id")));
        Assert.Equal(HireSignal("12"), m["message"]);
        var gold = Signal.Render("ping_player_gold", new[] { "Ann", "120" });
        var plain = new Dictionary<string, object?> { ["player"] = 2, ["message"] = gold, ["allChat"] = false };
        Assert.IsType<ReadOnlyFieldException>(RequestEdits.Raise("UpdateChatTimelineMessage", plain, "signal.received", ev => ev.SetLong("amount", 5)));
        Assert.Equal(gold, plain["message"]);
    }

    [Fact]
    public void SendModeChangedEditsModeAndPreview()
    {
        var m = new Dictionary<string, object?> { ["player"] = 2, ["sendDecision"] = 1, ["sendPreview"] = new[] { "snail_unit_id" } };
        Edit("RefreshAutoSendMercsMessage", m, "send_mode.changed", ev =>
        {
            ev.SetString("mode", "power");
            ev.SetStrings("preview", new[] { "imp_unit_id", "imp_unit_id" });
            ev.SetLong("player", 7);
        });
        Assert.Equal((3, 7), (m["sendDecision"], m["player"]));
        Assert.Equal(new[] { "imp_unit_id", "imp_unit_id" }, (string[])m["sendPreview"]!);
        Assert.IsType<FieldTypeException>(RequestEdits.Raise("RefreshAutoSendMercsMessage", m, "send_mode.changed", ev => ev.SetString("mode", "turbo")));
        Assert.IsType<FieldTypeException>(RequestEdits.Raise("RefreshAutoSendMercsMessage", m, "send_mode.changed",
            ev => ev.Set("preview", new object?[] { "a", 3 })));
        Assert.Equal(3, m["sendDecision"]);
    }

    [Fact]
    public void GameStartedAndEndedEditEveryField()
    {
        var start = new Dictionary<string, object?> { ["tick"] = 1L, ["missionId"] = "" };
        Edit("GameStartedMessage", start, "game.started", ev =>
        {
            ev.SetLong("tick", 40);
            ev.SetString("mission_id", "m1");
        });
        Assert.Equal<(object?, object?)>((40L, "m1"), (start["tick"], start["missionId"]));
        var end = new Dictionary<string, object?> { ["gameResult"] = "Lost", ["wave"] = 9, ["gameTimeSeconds"] = 600, ["gameId"] = "g" };
        Edit("PostGameStatsMessage", end, "game.ended", ev =>
        {
            ev.SetString("result", "Won");
            ev.SetLong("wave", 21);
            ev.SetLong("seconds", 1800);
            ev.SetString("game_id", "h");
        });
        Assert.Equal<(object?, object?, object?, object?)>(("Won", 21, 1800, "h"), (end["gameResult"], end["wave"], end["gameTimeSeconds"], end["gameId"]));
    }

    [Fact]
    public void WaveTrainHireAndLeakEditEveryField()
    {
        var wave = new Dictionary<string, object?> { ["waveNumber"] = 4 };
        Edit("SetWaveNumberMessage", wave, "wave.started", ev => ev.SetLong("wave", 30));
        Assert.Equal(30, wave["waveNumber"]);
        var trained = new Dictionary<string, object?> { ["player"] = 2, ["unit"] = 9, ["unitType"] = "worker_unit_id", ["canceled"] = false };
        Edit("ConfirmUnitTrainedMessage", trained, "unit.trained", ev =>
        {
            ev.SetLong("player", 1);
            ev.SetLong("unit", 8);
            ev.SetString("type", "snail_unit_id");
            ev.SetBool("canceled", true);
        });
        Assert.Equal<(object?, object?, object?, object?)>((1, 8, "snail_unit_id", true), (trained["player"], trained["unit"], trained["unitType"], trained["canceled"]));
        var hired = new Dictionary<string, object?> { ["player"] = 2, ["unit"] = 9, ["unitType"] = "snail_unit_id", ["fromQueue"] = false };
        Edit("ConfirmUnitHiredMessage", hired, "mercenary.hired", ev =>
        {
            ev.SetLong("player", 1);
            ev.SetLong("unit", 8);
            ev.SetString("type", "imp_unit_id");
            ev.SetBool("from_queue", true);
        });
        Assert.Equal<(object?, object?, object?, object?)>((1, 8, "imp_unit_id", true), (hired["player"], hired["unit"], hired["unitType"], hired["fromQueue"]));
        var leaked = new Dictionary<string, object?> { ["player"] = 2, ["waveNumber"] = 4, ["percent"] = 10f };
        Edit("UpdatePlayerLeakedPercentOnWaveMessage", leaked, "player.leaked", ev =>
        {
            ev.SetLong("player", 1);
            ev.SetLong("wave", 5);
            ev.SetDouble("percent", 42.5);
        });
        Assert.Equal((1, 5, 42.5f), (leaked["player"], leaked["waveNumber"], leaked["percent"]));
    }

    [Fact]
    public void ServerEventsEditTheTableFieldsInEveryGame()
    {
        var table = new Dictionary<string, string[]>
        {
            ["chat.received"] = new[] { "text", "sender_name", "all_chat" },
            ["emote.received"] = new[] { "player", "emote" },
            ["ping.received"] = new[] { "sender", "kind", "x", "z" },
            ["signal.received"] = new[] { "player", "type", "research", "amount" },
            ["send_mode.changed"] = new[] { "player", "mode", "preview" },
            ["game.started"] = new[] { "tick", "mission_id" },
            ["game.ended"] = new[] { "result", "wave", "seconds", "game_id" },
            ["wave.started"] = new[] { "wave" },
            ["unit.trained"] = new[] { "player", "unit", "type", "canceled" },
            ["mercenary.hired"] = new[] { "player", "unit", "type", "from_queue" },
            ["player.leaked"] = new[] { "player", "wave", "percent" },
        };
        foreach (var (name, fields) in table)
        {
            var spec = CuratedEvents.Specs.Single(s => s.Name == name);
            Assert.Equal(fields, spec.Fields.Where(f => f.Editable).Select(f => f.Name));
            Assert.Equal((Capability.Observe, Capability.Observe), (spec.EditCapability, spec.CancelCapability));
        }
    }
}
