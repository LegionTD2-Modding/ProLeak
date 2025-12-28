using System;
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;

namespace ProLeak.Game.Recording;

/// <summary>
/// A game message as the game encodes it on the wire, through the game's own DarkRift1 writer and
/// reader. Everything is found by reflection from the message's own assembly, so it works for the
/// game's types in any load context.
/// </summary>
internal static class WireBytes
{
    private const string WriterWrapper = "aag.Natives.Lib.Networking.Wrappers.DarkRift1WriterWrapper";
    private const string ReaderWrapper = "aag.Natives.Lib.Networking.Wrappers.DarkRift1ReaderWrapper";
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly ConcurrentDictionary<Type, MethodInfo> Serializers = new();
    private static readonly ConcurrentDictionary<Type, MethodInfo> Deserializers = new();

    /// <summary>The bytes <c>SerializePayload</c> writes for <paramref name="message"/>.</summary>
    public static byte[] Encode(object message)
    {
        var type = message.GetType();
        var writer = Activator.CreateInstance(Find(type, WriterWrapper), nonPublic: true)
            ?? throw new InvalidOperationException("the game's writer could not be made");
        var serialize = Serializers.GetOrAdd(type, t => Method(t, "SerializePayload"));
        serialize.Invoke(message, new[] { writer });
        var binary = writer.GetType().GetProperty("BaseWriter", Instance)?.GetValue(writer) as BinaryWriter
            ?? throw new InvalidOperationException("the game's writer has no binary writer");
        binary.Flush();
        var stream = binary.BaseStream as MemoryStream
            ?? throw new InvalidOperationException("the game's writer does not write to memory");
        return stream.ToArray();
    }

    /// <summary>A new <paramref name="messageType"/> read from <paramref name="payload"/> by <c>DeserializePayload</c>.</summary>
    public static object Decode(Type messageType, byte[] payload)
    {
        var wrapper = Reader(messageType.Assembly, payload);
        var message = Activator.CreateInstance(messageType)
            ?? throw new InvalidOperationException($"{messageType.Name} could not be made");
        Deserializers.GetOrAdd(messageType, t => Method(t, "DeserializePayload")).Invoke(message, new[] { wrapper });
        return message;
    }

    /// <summary>The game's network reader (its DarkRift1 wrapper) over <paramref name="payload"/>.</summary>
    public static object Reader(Assembly natives, byte[] payload)
    {
        var wrapperType = natives.GetType(ReaderWrapper) ?? throw new InvalidOperationException($"this game version has no {ReaderWrapper}");
        var readerType = wrapperType.GetField("reader", Instance)?.FieldType
            ?? throw new InvalidOperationException("the game's reader wrapper has no reader");
        var reader = Activator.CreateInstance(readerType, Instance, null, new object[] { new MemoryStream(payload) }, null);
        return Activator.CreateInstance(wrapperType, Instance, null, new[] { reader }, null)
            ?? throw new InvalidOperationException("the game's reader could not be made");
    }

    private static Type Find(Type message, string name) =>
        message.Assembly.GetType(name) ?? throw new InvalidOperationException($"this game version has no {name}");

    private static MethodInfo Method(Type type, string name) =>
        type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public)
        ?? throw new InvalidOperationException($"{type.Name} has no {name}");
}
