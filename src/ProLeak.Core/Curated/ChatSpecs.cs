using System.Collections.Generic;
using ProLeak.Core.Events;

namespace ProLeak.Core.Curated;

public sealed class CuratedMapping
{
    public CuratedMapping(string ev, string messageName, IReadOnlyDictionary<string, string> map,
        IReadOnlyDictionary<string, object?> constants)
    {
        Event = ev;
        MessageName = messageName;
        Map = map;
        Constants = constants;
    }

    public string Event { get; }
    public string MessageName { get; }
    public IReadOnlyDictionary<string, string> Map { get; }
    public IReadOnlyDictionary<string, object?> Constants { get; }
}

/// <summary>Chat events with names that stay stable across game updates.</summary>
public static class ChatSpecs
{
    public static readonly EventSpec Send = new("chat.send", EventOrigin.Curated, new[]
    {
        new FieldSpec("text", FieldType.String, typeof(string), editable: true, doc: "Message text."),
        new FieldSpec("all_chat", FieldType.Bool, typeof(bool), editable: true,
            doc: "True for all chat, false for team chat. Fixed to false in lobby chat rooms."),
        new FieldSpec("channel", FieldType.String, typeof(string), doc: "\"game\" for in-game chat, \"room\" for lobby chat rooms."),
    }, cancellable: true, doc: "The player sends a chat message. Cancel to keep it from being sent; edit text to change it.");

    public static readonly EventSpec Received = new("chat.received", EventOrigin.Curated, new[]
    {
        new FieldSpec("text", FieldType.String, typeof(string), editable: true, doc: "Message text as it will be shown."),
        new FieldSpec("sender", FieldType.String, typeof(string), doc: "Sender display name (empty for in-game chat; use player)."),
        new FieldSpec("player", FieldType.Integer, typeof(int), doc: "Sender player slot in game, -1 in lobby rooms."),
        new FieldSpec("all_chat", FieldType.Bool, typeof(bool), doc: "True for all chat."),
        new FieldSpec("channel", FieldType.String, typeof(string), doc: "\"game\" or \"room\"."),
        new FieldSpec("timestamp", FieldType.Integer, typeof(long), doc: "Server timestamp of the message."),
    }, cancellable: true, doc: "A chat message arrives. Cancel to hide it; edit text to change what you see.");

    public static readonly IReadOnlyList<CuratedMapping> Mappings = new[]
    {
        new CuratedMapping("chat.send", "SendGameChatMessage",
            new Dictionary<string, string> { ["text"] = "message", ["all_chat"] = "allChat" },
            new Dictionary<string, object?> { ["channel"] = "game" }),
        new CuratedMapping("chat.send", "SendChatRoomChatMessage",
            new Dictionary<string, string> { ["text"] = "message" },
            new Dictionary<string, object?> { ["all_chat"] = false, ["channel"] = "room" }),
        new CuratedMapping("chat.received", "UpdateChatTimelineMessage",
            new Dictionary<string, string> { ["text"] = "message", ["player"] = "player", ["all_chat"] = "allChat", ["timestamp"] = "timestamp" },
            new Dictionary<string, object?> { ["sender"] = "", ["channel"] = "game" }),
        new CuratedMapping("chat.received", "ChatRoomChatMessage",
            new Dictionary<string, string> { ["text"] = "message", ["sender"] = "displayName", ["timestamp"] = "timestamp" },
            new Dictionary<string, object?> { ["player"] = -1, ["all_chat"] = false, ["channel"] = "room" }),
    };
}
