using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;

namespace ProLeak.Core.Net;

public sealed class MessageInfo
{
    public MessageInfo(Type type, byte tag, ushort subject)
    {
        Type = type;
        Tag = tag;
        Subject = subject;
    }

    public Type Type { get; }
    public byte Tag { get; }
    public ushort Subject { get; }
    public string Name => Type.Name;
}

/// <summary>
/// Builds event schemas from message classes. Works on runtime types and on
/// MetadataLoadContext types alike, so it compares type names, never type identity.
/// </summary>
public static class MessageSchema
{
    public const string GenericMessageFullName = "aag.Natives.Lib.Networking.Common.GenericMessage";
    public const byte HandshakeTag = 0;
    public const byte ClientToServerTag = 1;
    public const byte ServerToClientTag = 2;

    public static bool IsMessage(Type t)
    {
        if (!t.IsClass || t.IsAbstract) { return false; }
        for (var b = t.BaseType; b != null; b = b.BaseType)
        {
            if (b.FullName == GenericMessageFullName) { return true; }
        }
        return false;
    }

    public static string InName(Type t) => "net.in." + t.Name;
    public static string OutName(Type t) => "net.out." + t.Name;

    public static FieldType Kind(Type t)
    {
        if (t.IsEnum) { return FieldType.Enum; }
        switch (t.FullName)
        {
            case "System.Boolean":
                return FieldType.Bool;
            case "System.SByte": case "System.Byte": case "System.Int16": case "System.UInt16":
            case "System.Int32": case "System.UInt32": case "System.Int64": case "System.UInt64":
                return FieldType.Integer;
            case "System.Single": case "System.Double":
                return FieldType.Float;
            case "System.String":
                return FieldType.String;
        }
        if (t.IsArray || t.GetInterfaces().Any(i => i.FullName == "System.Collections.IEnumerable"))
        {
            return FieldType.List;
        }
        return FieldType.Object;
    }

    public static IReadOnlyList<FieldSpec> Fields(Type message, CosmeticTable cosmetics) =>
        message.GetFields(BindingFlags.Public | BindingFlags.Instance)
            .OrderBy(f => f.MetadataToken)
            .Select(f =>
            {
                var kind = Kind(f.FieldType);
                return new FieldSpec(f.Name, kind, f.FieldType,
                    editable: kind != FieldType.Object && kind != FieldType.List,
                    cosmetic: cosmetics.IsCosmeticField(message.Name, f.Name),
                    enumNames: kind == FieldType.Enum ? f.FieldType.GetEnumNames() : null,
                    doc: $"{TypeName(f.FieldType)} field of {message.Name}.");
            })
            .ToList();

    // A type as a reader writes it: List of Int32, rather than the runtime's List`1.
    private static string TypeName(Type t)
    {
        if (t.IsArray) { return TypeName(t.GetElementType()!) + "[]"; }
        if (!t.IsGenericType) { return t.Name; }
        var name = t.Name.Substring(0, t.Name.IndexOf('`'));
        return $"{name} of {string.Join(" and ", t.GetGenericArguments().Select(TypeName))}";
    }

    public static IReadOnlyList<EventSpec> Events(IEnumerable<MessageInfo> messages, CosmeticTable cosmetics)
    {
        var specs = new List<EventSpec>();
        foreach (var m in messages.OrderBy(m => m.Name, StringComparer.Ordinal))
        {
            var fields = Fields(m.Type, cosmetics);
            var cosmetic = cosmetics.IsCosmeticMessage(m.Name);
            if (m.Tag == ServerToClientTag || m.Tag == HandshakeTag)
            {
                specs.Add(new EventSpec(InName(m.Type), EventOrigin.Generated, fields, cancellable: true,
                    Capability.Observe, Capability.Observe, cosmetic,
                    $"Server message {m.Name} (subject {m.Subject}), after decoding and before the game handles it. Cancel to hide it from the client."));
            }
            if (m.Tag == ClientToServerTag || m.Tag == HandshakeTag)
            {
                specs.Add(new EventSpec(OutName(m.Type), EventOrigin.Generated, fields, cancellable: true,
                    Capability.Actions, Capability.Actions, cosmetic,
                    $"Client message {m.Name} (subject {m.Subject}), before it is sent. Cancel to drop it."));
            }
        }
        return specs;
    }
}
