using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ProLeak.Core.Net;

/// <summary>
/// Tag and subject of every message class, read from refs/messages.tsv. Used at run time so
/// ProLeak never constructs game messages (their constructors touch game state that is not
/// ready while plugins load).
/// </summary>
public static class MessageTable
{
    public static IReadOnlyDictionary<string, (byte Tag, ushort Subject)> Embedded()
    {
        using var s = typeof(MessageTable).Assembly.GetManifestResourceStream("ProLeak.Core.Net.messages.tsv")
            ?? throw new InvalidOperationException("messages.tsv is not embedded");
        using var r = new StreamReader(s);
        return Parse(r.ReadToEnd());
    }

    public static IReadOnlyDictionary<string, (byte Tag, ushort Subject)> Parse(string tsv)
    {
        var table = new Dictionary<string, (byte, ushort)>(StringComparer.Ordinal);
        foreach (var raw in tsv.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) { continue; }
            var parts = line.Split('\t');
            if (parts.Length != 3
                || !byte.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var tag)
                || !ushort.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var subject))
            {
                throw new FormatException($"messages.tsv: bad row '{line}'");
            }
            table[parts[0]] = (tag, subject);
        }
        return table;
    }
}
