using System.Collections.Generic;
using ProLeak.Core.Events;
using ProLeak.Core.Requests;

namespace ProLeak.Core.Curated;

/// <summary>Chat events with names that stay stable across game updates.</summary>
public static class ChatSpecs
{
    public static readonly EventSpec Send = new("chat.send", EventOrigin.Curated, new[]
    {
        new FieldSpec("text", FieldType.String, typeof(string), editable: true,
            doc: "Message text. An edit is text the chat box could send: at most 300 characters and past the game's word filter."),
        new FieldSpec("all_chat", FieldType.Bool, typeof(bool), editable: true,
            doc: "True for all chat, false for team chat. Fixed to false in lobby chat rooms."),
        new FieldSpec("channel", FieldType.String, typeof(string), doc: "\"game\" for in-game chat, \"room\" for lobby chat rooms."),
    }, cancellable: true, doc: "The player sends a chat message. Cancel to keep it from being sent, or edit text to change it.");

    public static readonly EventSpec Received = new("chat.received", EventOrigin.Curated, new[]
    {
        new FieldSpec("text", FieldType.String, typeof(string), editable: true, doc: "Message text as it will be shown."),
        CuratedFields.Field("sender", FieldType.Integer, typeof(int), doc: "The player who sent it in a game, None in lobby rooms."),
        new FieldSpec("sender_name", FieldType.String, typeof(string), editable: true,
            doc: "The sender's display name in lobby rooms, empty in a game (sender names the player)."),
        new FieldSpec("all_chat", FieldType.Bool, typeof(bool), editable: true, doc: "True for all chat."),
        new FieldSpec("channel", FieldType.String, typeof(string), doc: "\"game\" or \"room\"."),
        new FieldSpec("timestamp", FieldType.Integer, typeof(long), doc: "Server timestamp of the message."),
    }, cancellable: true, doc: "A chat message arrives. Cancel to hide it, or edit it to change what you see.");

    public static readonly IReadOnlyList<CuratedMapping> Mappings = new[]
    {
        new CuratedMapping("chat.send", "SendGameChatMessage",
            new Dictionary<string, string> { ["text"] = "message", ["all_chat"] = "allChat" },
            new Dictionary<string, object?> { ["channel"] = "game" }, when: m => !Signal.IsSignal(m.Get("message")),
            check: MessageChecks.GameChat),
        new CuratedMapping("chat.send", "SendChatRoomChatMessage",
            new Dictionary<string, string> { ["text"] = "message" },
            new Dictionary<string, object?> { ["all_chat"] = false, ["channel"] = "room" }, check: MessageChecks.RoomChat),
        new CuratedMapping("chat.received", "UpdateChatTimelineMessage",
            new Dictionary<string, string> { ["text"] = "message", ["sender"] = "player", ["all_chat"] = "allChat", ["timestamp"] = "timestamp" },
            new Dictionary<string, object?> { ["sender_name"] = "", ["channel"] = "game" }, when: m => !Signal.IsSignal(m.Get("message"))),
        new CuratedMapping("chat.received", "ChatRoomChatMessage",
            new Dictionary<string, string> { ["text"] = "message", ["sender_name"] = "displayName", ["timestamp"] = "timestamp" },
            new Dictionary<string, object?> { ["sender"] = -1, ["all_chat"] = false, ["channel"] = "room" }),
    };
}
