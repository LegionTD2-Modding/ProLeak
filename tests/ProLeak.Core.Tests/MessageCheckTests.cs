using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Curated;
using ProLeak.Core.Requests;
using Xunit;

namespace ProLeak.Core.Tests;

[Collection("curated state")]
public class MessageCheckTests : IDisposable
{
    private readonly FakeRequestFacts _facts = new();

    public MessageCheckTests()
    {
        RequestFacts.Current = _facts;
        GameLookups.LocalPlayer = () => 3;
        GameLookups.ByDescription = d => d switch
        {
            "snail_desc" => ("units", "snail_unit_id"),
            "imp_desc" => ("units", "imp_unit_id"),
            "stash_desc" => ("researches", "upgrade_stash_research_id"),
            _ => null,
        };
        _facts.Signals["units/imp_unit_id"] = ("wants_to_hire_need_mythium", new[] { "icons/Imp.png", "|proper(imp_desc)", "30" });
        _facts.Signals["researches/upgrade_stash_research_id"] = ("wants_to_research", new[] { "icons/Stash.png", "|proper(stash_desc)", "" });
    }

    public void Dispose()
    {
        RequestFacts.Current = RequestFacts.Off;
        GameLookups.LocalPlayer = () => -1;
        GameLookups.ByDescription = _ => null;
    }

    private static Dictionary<string, object?> Ping(string kind, float x, float z) => new()
    {
        ["pingType"] = kind, ["point"] = new Dictionary<string, object?> { ["x"] = x, ["z"] = z },
    };

    private static float Coord(Dictionary<string, object?> m, string axis) => Convert.ToSingle((m["point"] as IDictionary<string, object?>)![axis]);

    private static Dictionary<string, object?> Emote(int index) => new()
    {
        ["emoteIndex"] = index, ["animationType"] = "bounce" + index, ["point"] = new Dictionary<string, object?> { ["x"] = 1f, ["z"] = 2f },
    };

    private static string HireSignal => Signal.Render("wants_to_hire", new[] { "icons/Snail.png", "|proper(snail_desc)", "" });

    private static Dictionary<string, object?> Chat(string text, bool all = false) => new()
    {
        ["allChat"] = all, ["messageType"] = "Standard", ["message"] = text,
    };

    [Fact]
    public void PingEditMovesThePointAndKeepsTheOtherAxis()
    {
        var m = Ping("Regular", 1f, 2f);
        Assert.Null(RequestEdits.Edit("SendMapPingMessage", m, "ping.sending", ev =>
        {
            ev.SetDouble("x", 5);
            ev.SetString("kind", "question");
        }));
        Assert.Equal(("Question", 5f, 2f), (m["pingType"], Coord(m, "x"), Coord(m, "z")));
    }

    [Fact]
    public void PingEditRefusesAKindTheClientNeverSendsAndAPointOffTheMap()
    {
        Assert.Equal("ping.sending: kind: the client sends only regular and question pings",
            RequestEdits.Edit("SendMapPingMessage", Ping("Regular", 1f, 2f), "ping.sending", ev => ev.SetString("kind", "help"))!.Message);
        Assert.Equal("ping.sending: z: (1, 99) is off the map",
            RequestEdits.Edit("SendMapPingMessage", Ping("Regular", 1f, 2f), "ping.sending", ev => ev.SetDouble("z", 99))!.Message);
        Assert.Equal("ping.sending: x: (NaN, 2) is off the map",
            RequestEdits.Edit("SendMapPingMessage", Ping("Regular", 1f, 2f), "ping.sending", ev => ev.SetDouble("x", double.NaN))!.Message);
    }

    [Fact]
    public void EmoteEditSetsTheAnimationOfTheNewSlot()
    {
        var m = Emote(0);
        Assert.Null(RequestEdits.Edit("SendEmoteMessage", m, "emote.sending", ev => ev.SetLong("emote", 2)));
        Assert.Equal((2, "bounce2"), (m["emoteIndex"], m["animationType"]));
        m = Emote(0);
        Assert.Null(RequestEdits.Edit("SendEmoteMessage", m, "emote.sending", ev => ev.SetLong("emote", 40)));
        Assert.Equal((40, "simple"), (m["emoteIndex"], m["animationType"]));
    }

    [Fact]
    public void EmoteEditRefusesASlotThePlayerCannotSend()
    {
        var m = Emote(0);
        Assert.Equal("emote.sending: emote: emote 7 is not on this player's wheel",
            RequestEdits.Edit("SendEmoteMessage", m, "emote.sending", ev => ev.SetLong("emote", 7))!.Message);
        Assert.Equal((0, "bounce0"), (m["emoteIndex"], m["animationType"]));
    }

    [Fact]
    public void SignalRenderRoundTripsParse()
    {
        var args = new[] { "icons/\"Odd\"\\Name.png", "|proper(snail_desc)", "", "tab\tand\u2028line" };
        var text = Signal.Render("wants_to_hire", args);
        var parsed = Signal.Parse(text)!;
        Assert.Equal("wants_to_hire", parsed.Key);
        Assert.Equal(args, parsed.Args);
        Assert.Equal("{\"apexId\":\"a\",\"customStringDynamicOverrides\":[\"x\",\"\"]}", Signal.Render("a", new[] { "x", "" }));
    }

    [Fact]
    public void SignalEditRewritesTheMessageAsTheHudWouldSendIt()
    {
        var m = Chat(HireSignal);
        Assert.Null(RequestEdits.Edit("SendGameChatMessage", m, "signal.sending", ev => ev.SetString("type", "imp_unit_id")));
        Assert.Equal(Signal.Render("wants_to_hire_need_mythium", new[] { "icons/Imp.png", "|proper(imp_desc)", "30" }), m["message"]);
        m = Chat(HireSignal);
        Assert.Null(RequestEdits.Edit("SendGameChatMessage", m, "signal.sending", ev => ev.SetString("research", "upgrade_stash_research_id")));
        Assert.Equal(Signal.Render("wants_to_research", new[] { "icons/Stash.png", "|proper(stash_desc)", "" }), m["message"]);
    }

    [Fact]
    public void SignalEditRefusesAnItemWithoutAHudButton()
    {
        var m = Chat(HireSignal);
        Assert.Equal("signal.sending: type: the HUD shows no button for kraken_unit_id",
            RequestEdits.Edit("SendGameChatMessage", m, "signal.sending", ev => ev.SetString("type", "kraken_unit_id"))!.Message);
        Assert.Equal(HireSignal, m["message"]);
    }

    [Fact]
    public void ChatEditWithPlainTextStillPasses()
    {
        var m = Chat("hello");
        Assert.Null(RequestEdits.Edit("SendGameChatMessage", m, "chat.send", ev =>
        {
            ev.SetString("text", "gl hf");
            ev.SetBool("all_chat", true);
        }));
        Assert.Equal<(object?, object?)>(("gl hf", true), (m["message"], m["allChat"]));
    }

    [Fact]
    public void ChatEditDropsSurrogatesAsTheClientDoes()
    {
        var m = Chat("hello");
        Assert.Null(RequestEdits.Edit("SendGameChatMessage", m, "chat.send", ev => ev.SetString("text", "gg \uD83D\uDE00")));
        Assert.Equal("gg ", m["message"]);
    }

    [Fact]
    public void ChatEditWithABannedWordIsRefused()
    {
        _facts.Filter = s => s.Replace("badword", "*******");
        var m = Chat("hello");
        Assert.Equal("chat.send: text: the game's word filter would hold it back",
            RequestEdits.Edit("SendGameChatMessage", m, "chat.send", ev => ev.SetString("text", "a badword"))!.Message);
        Assert.Equal("hello", m["message"]);
    }

    [Fact]
    public void ChatEditRefusesTextTheChatBoxCannotSend()
    {
        Assert.Equal("chat.send: text: empty text is never sent",
            RequestEdits.Edit("SendGameChatMessage", Chat("hi"), "chat.send", ev => ev.SetString("text", ""))!.Message);
        Assert.Equal("chat.send: text: longer than the 300 characters the chat box takes",
            RequestEdits.Edit("SendGameChatMessage", Chat("hi"), "chat.send", ev => ev.SetString("text", new string('a', 301)))!.Message);
    }

    [Fact]
    public void ChatEditSendsLinesStartingWithASlash()
    {
        var team = Chat("hi");
        Assert.Null(RequestEdits.Edit("SendGameChatMessage", team, "chat.send", ev => ev.SetString("text", " /kick")));
        Assert.Equal(" /kick", team["message"]);
        Assert.Null(RequestEdits.Edit("SendGameChatMessage", Chat("hi", all: true), "chat.send", ev => ev.SetString("text", "/shrug")));
    }

    [Fact]
    public void MessageFieldsAreEditableAsTheDesignLists()
    {
        Assert.Equal(new[] { "kind", "x", "z" }, PlayerActionSpecs.PingSending.Fields.Where(f => f.Editable).Select(f => f.Name));
        Assert.Equal(new[] { "emote" }, PlayerActionSpecs.EmoteSending.Fields.Where(f => f.Editable).Select(f => f.Name));
        Assert.Equal(new[] { "type", "research" }, PlayerActionSpecs.SignalSending.Fields.Where(f => f.Editable).Select(f => f.Name));
    }
}
