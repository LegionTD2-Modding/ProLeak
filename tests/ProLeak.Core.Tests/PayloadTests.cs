using System;
using System.Collections.Generic;
using ProLeak.Core.Events;
using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

public class PayloadTests
{
    private sealed class Node { public int v; public Node? next; }

    private static EventSpec Spec() => MessageSchema.Events(new[] { new MessageInfo(typeof(TestOutMessage), 1, 1) }, CosmeticTable.Parse("{}"))[0];

    [Fact]
    public void ObjectPayloadReadsPlainValuesAndEnumNames()
    {
        var m = new TestOutMessage { message = "hi", color = TestColor.Blue, inner = new Inner { x = 3 }, list = new[] { 1, 2 } };
        var p = new ObjectPayload(m, Spec());
        Assert.Equal("hi", p.Get("message"));
        Assert.Equal("Blue", p.Get("color"));
        Assert.Equal(new Dictionary<string, object?> { ["x"] = 3 }, p.Get("inner"));
        Assert.Equal(new List<object?> { 1, 2 }, p.Get("list"));
    }

    [Fact]
    public void ObjectPayloadWritesRecordsAndReplaysEdits()
    {
        var first = new TestOutMessage { message = "a" };
        var p = new ObjectPayload(first, Spec());
        Assert.Null(p.Edits);
        p.Set("message", "b");
        p.Set("count", Convert.ToUInt16(4));
        Assert.Equal("b", first.message);
        var second = new TestOutMessage { message = "a" };
        p.ApplyEditsTo(second);
        Assert.Equal(("b", Convert.ToUInt16(4)), (second.message, second.count));
    }

    [Fact]
    public void PlainValueHandlesCyclesDepthAndDictionaries()
    {
        var a = new Node { v = 1 };
        a.next = a;
        var plain = Assert.IsType<Dictionary<string, object?>>(PlainValue.Of(a));
        Assert.Equal("<cycle>", plain["next"]);
        Node deep = new() { v = 0 };
        var cur = deep;
        for (var i = 1; i < 20; i++) { cur.next = new Node { v = i }; cur = cur.next; }
        var s = Text.Json.Write(PlainValue.Of(deep));
        Assert.Contains("<depth>", s);
        Assert.Equal(new Dictionary<string, object?> { ["1"] = "x" }, PlainValue.Of(new Dictionary<int, string> { [1] = "x" }));
        Assert.Equal("c", PlainValue.Of('c'));
    }

    [Fact]
    public void MappedPayloadRenamesAndRefusesConstants()
    {
        var inner = new DictionaryPayload(new Dictionary<string, object?> { ["message"] = "m" });
        var p = new MappedPayload(inner, new Dictionary<string, string> { ["text"] = "message" },
            new Dictionary<string, object?> { ["channel"] = "room" });
        Assert.Equal("m", p.Get("text"));
        Assert.Equal("room", p.Get("channel"));
        p.Set("text", "z");
        Assert.Equal("z", inner.Get("message"));
        Assert.Throws<ReadOnlyFieldException>(() => p.Set("channel", "game"));
    }

    [Fact]
    public void AMappingPicksItsMessagesAndComputesReadOnlyFields()
    {
        var m = new ProLeak.Core.Curated.CuratedMapping("ping.sending", "SendMapPingMessage",
            new Dictionary<string, string>(), new Dictionary<string, object?>(),
            new Dictionary<string, System.Func<IEventPayload, object?>> { ["kind"] = q => (Assert.IsType<string>(q.Get("pingType"))).ToLowerInvariant() },
            q => (q.Get("pingType") as string) != "None");
        var warning = new DictionaryPayload(new Dictionary<string, object?> { ["pingType"] = "Warning" });
        Assert.True(m.Applies(warning));
        Assert.False(m.Applies(new DictionaryPayload(new Dictionary<string, object?> { ["pingType"] = "None" })));
        var p = m.Wrap(warning);
        Assert.Equal("warning", p.Get("kind"));
        Assert.Throws<ReadOnlyFieldException>(() => p.Set("kind", "help"));
    }
}
