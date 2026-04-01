using System;
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using ProLeak.Core.Drift;

namespace ProLeak.Game.Recording;

/// <summary>
/// A game message as the game encodes it on the wire, through the game's own DarkRift1 writer and
/// reader. Everything is found by reflection from the message's own assembly, so it works for the
/// game's types in any load context.
/// </summary>
internal static class WireBytes
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly ConcurrentDictionary<Type, MethodInfo> Serializers = new();
    private static readonly ConcurrentDictionary<Type, MethodInfo> Deserializers = new();

    /// <summary>The bytes <c>SerializePayload</c> writes for <paramref name="message"/>.</summary>
    public static byte[] Encode(object message)
    {
        var type = message.GetType();
        var serialize = Serializers.GetOrAdd(type, t => Method(t, "message.serialize"));
        return Write(type.Assembly, writer => serialize.Invoke(message, new[] { writer }));
    }

    /// <summary>The bytes <paramref name="write"/> puts through the game's writer (from <paramref name="natives"/>).</summary>
    public static byte[] Write(Assembly natives, Action<object> write)
    {
        var writer = Activator.CreateInstance(Find(natives, "wire.writer"), nonPublic: true)
            ?? throw new InvalidOperationException("the game's writer could not be made");
        write(writer);
        var binary = Surface.Property(writer.GetType(), "wire.writer.base")?.GetValue(writer) as BinaryWriter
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
        Deserializers.GetOrAdd(messageType, t => Method(t, "message.deserialize")).Invoke(message, new[] { wrapper });
        return message;
    }

    /// <summary>The game's network reader (its DarkRift1 wrapper) over <paramref name="payload"/>.</summary>
    public static object Reader(Assembly natives, byte[] payload)
    {
        var wrapperType = Find(natives, "wire.reader");
        var readerType = Surface.Field(wrapperType, "wire.reader.inner")?.FieldType
            ?? throw new InvalidOperationException("the game's reader wrapper has no reader");
        var reader = Activator.CreateInstance(readerType, Instance, null, new object[] { new MemoryStream(payload) }, null);
        return Activator.CreateInstance(wrapperType, Instance, null, new[] { reader }, null)
            ?? throw new InvalidOperationException("the game's reader could not be made");
    }

    private static Type Find(Assembly natives, string id) =>
        Surface.TypeIn(natives, id) ?? throw new InvalidOperationException($"this game version has no {Surface.Entry(id).TypeName}");

    private static MethodInfo Method(Type type, string id) =>
        Surface.Method(type, id) ?? throw new InvalidOperationException($"{type.Name} has no {Surface.Entry(id).Member}");
}
