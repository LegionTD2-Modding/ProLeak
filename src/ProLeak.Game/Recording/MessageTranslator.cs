using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ProLeak.Core.Drift;

namespace ProLeak.Game.Recording;

/// <summary>
/// A recorded payload in the running game's format. The recorded read steps are replayed with
/// the running game's reader to find the bytes each field took; the new payload is those bytes
/// in the running format's order, without the fields it no longer has, and with the game
/// writer's default for the plain fields it gained. Values are never decoded into objects (the
/// game reads some messages into other fields than it writes them from).
/// </summary>
internal static class MessageTranslator
{
    public static byte[] Translate(Assembly natives, MessageFormat old, MessageFormat live, byte[] payload)
    {
        var oldSteps = old.Read ?? throw new InvalidOperationException($"{old.Name}'s recorded format has branches or loops");
        var liveSteps = live.Read ?? throw new InvalidOperationException($"{live.Name}'s format on this game has branches or loops");
        var reader = WireBytes.Reader(natives, payload);
        var spans = new Dictionary<string, (int Start, int Length)>(StringComparer.Ordinal);
        foreach (var step in oldSteps.Where(s => !s.Constant))
        {
            var method = MessageFormat.FindReader(natives, step.Reader) ?? throw new InvalidOperationException($"this game has no {step.Reader}");
            var before = ReceivedBytes.Left(reader) ?? throw new InvalidOperationException("the game's reader cannot tell its position");
            method.Invoke(method.IsStatic ? null : reader, Arguments(method, reader, step));
            var after = ReceivedBytes.Left(reader) ?? 0;
            spans[step.Field] = (Convert.ToInt32(payload.Length - before), Convert.ToInt32(before - after));
        }
        using var output = new MemoryStream();
        foreach (var step in liveSteps.Where(s => !s.Constant))
        {
            if (spans.TryGetValue(step.Field, out var span)) { output.Write(payload, span.Start, span.Length); }
            else
            {
                var bytes = MessageFormat.DefaultBytes(natives, step);
                output.Write(bytes, 0, bytes.Length);
            }
        }
        return output.ToArray();
    }

    /// <summary>The running game's print of a reader a step names; null when it has none.</summary>
    public static string? LiveReaderPrint(Assembly natives, ReadStep step) =>
        MessageFormat.FindReader(natives, step.Reader) is { } m ? MessageFormat.ReaderPrintOf(m) : null;

    // An extension takes the reader first, then the step's constants; an interface method only the constants.
    private static object?[] Arguments(MethodBase method, object reader, ReadStep step)
    {
        var parameters = method.GetParameters();
        var constants = method.IsStatic ? parameters.Skip(1) : parameters;
        var values = constants.Select((p, i) => i < step.Args.Count ? Convert.ChangeType(step.Args[i], p.ParameterType.IsByRef ? p.ParameterType.GetElementType()! : p.ParameterType) : null);
        return (method.IsStatic ? new object?[] { reader }.Concat(values) : values).ToArray();
    }
}
