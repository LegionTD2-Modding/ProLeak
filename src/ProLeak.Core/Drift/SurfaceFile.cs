using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Drift;

/// <summary>
/// What a game build looked like to ProLeak: its version, the hashes of its assemblies, the
/// members ProLeak depends on, its messages' formats and its types' fingerprints. The parts live
/// in <c>refs/</c> (assemblies, fingerprints, types) and in
/// <c>catalog/history/&lt;version&gt;.json</c>; every part is optional when read.
/// </summary>
public sealed class SurfaceFile
{
    public SurfaceFile(string game, IReadOnlyDictionary<string, string>? assemblies = null, IReadOnlyDictionary<string, SurfaceMember>? members = null,
        IReadOnlyDictionary<string, MessageFormat>? messages = null, IReadOnlyDictionary<string, string>? types = null)
    {
        Game = game;
        Assemblies = assemblies ?? new Dictionary<string, string>();
        Members = members ?? new Dictionary<string, SurfaceMember>();
        Messages = messages ?? new Dictionary<string, MessageFormat>();
        Types = types ?? new Dictionary<string, string>();
    }

    public string Game { get; }
    /// <summary>Each game assembly's file name and the SHA-256 of its bytes (lowercase hex).</summary>
    public IReadOnlyDictionary<string, string> Assemblies { get; }
    /// <summary>By <see cref="SurfaceMember.Key"/>.</summary>
    public IReadOnlyDictionary<string, SurfaceMember> Members { get; }
    /// <summary>By the message type's full name.</summary>
    public IReadOnlyDictionary<string, MessageFormat> Messages { get; }
    /// <summary>Every game type's fingerprint, by full name, for the advanced API.</summary>
    public IReadOnlyDictionary<string, string> Types { get; }

    public static string Write(SurfaceFile f, bool assemblies = true, bool members = true, bool messages = true, bool types = true)
    {
        var o = new SortedDictionary<string, object?>(StringComparer.Ordinal) { ["game"] = f.Game };
        if (assemblies) { o["assemblies"] = new SortedDictionary<string, string>(f.Assemblies.ToDictionary(kv => kv.Key, kv => kv.Value), StringComparer.Ordinal); }
        if (members)
        {
            o["members"] = new SortedDictionary<string, object?>(f.Members.ToDictionary(kv => kv.Key, kv => Boxed(new SortedDictionary<string, object?>(StringComparer.Ordinal)
            {
                ["kind"] = kv.Value.Kind, ["assembly"] = kv.Value.Assembly, ["type"] = kv.Value.Type, ["name"] = kv.Value.Name,
                ["canonical"] = kv.Value.Canonical, ["print"] = kv.Value.Print, ["features"] = kv.Value.Features.ToList(),
            })), StringComparer.Ordinal);
        }
        if (messages)
        {
            o["messages"] = new SortedDictionary<string, object?>(f.Messages.ToDictionary(kv => kv.Key, kv => Boxed(FormatJson(kv.Value))), StringComparer.Ordinal);
        }
        if (types) { o["types"] = new SortedDictionary<string, string>(f.Types.ToDictionary(kv => kv.Key, kv => kv.Value), StringComparer.Ordinal); }
        return Json.Write(o) + "\n";
    }

    public static SortedDictionary<string, object?> FormatJson(MessageFormat m) => new(StringComparer.Ordinal)
    {
        ["name"] = m.Name, ["tag"] = Convert.ToInt32(m.Tag), ["subject"] = Convert.ToInt32(m.Subject), ["print"] = m.Print,
        ["read"] = m.Read?.Select(s => Boxed(new SortedDictionary<string, object?>(StringComparer.Ordinal)
        {
            ["reader"] = s.Reader, ["field"] = s.Field, ["type"] = s.FieldType, ["args"] = s.Args.ToList(), ["then"] = s.Then.ToList(),
            ["reader_print"] = s.ReaderPrint,
        })).ToList(),
    };

    private static object? Boxed(object value) => value;

    public static MessageFormat ParseFormat(IReadOnlyDictionary<string, object?> o)
    {
        var read = o.TryGetValue("read", out var r) && r is IReadOnlyList<object?> steps
            ? steps.OfType<IReadOnlyDictionary<string, object?>>().Select(s => new ReadStep(Str(s, "reader"), Str(s, "field"), Str(s, "type"),
                Strings(s, "args").Select(a => long.Parse(a, CultureInfo.InvariantCulture)).ToList(), Strings(s, "then"), Str(s, "reader_print"))).ToList()
            : null;
        return new MessageFormat(Str(o, "name"), Convert.ToByte(Str(o, "tag"), CultureInfo.InvariantCulture),
            Convert.ToUInt16(Str(o, "subject"), CultureInfo.InvariantCulture), Str(o, "print"), read, new Dictionary<string, string>());
    }

    /// <summary>Reads any of the parts; a part missing reads empty. A file that is not one is a FormatException.</summary>
    public static SurfaceFile Parse(string json)
    {
        object? tree;
        try { tree = JsonTree.Parse(json); }
        catch (ArgumentException e) { throw new FormatException("not a surface file: " + e.Message); }
        if (tree is not IReadOnlyDictionary<string, object?> o || Str(o, "game").Length == 0) { throw new FormatException("not a surface file: no game"); }
        var members = (o.TryGetValue("members", out var m) ? m as IReadOnlyDictionary<string, object?> : null)?
            .Where(kv => kv.Value is IReadOnlyDictionary<string, object?>)
            .ToDictionary(kv => kv.Key, kv =>
            {
                var v = (kv.Value as IReadOnlyDictionary<string, object?>)!;
                return new SurfaceMember(Str(v, "kind"), Str(v, "assembly"), Str(v, "type"), Str(v, "name"), Str(v, "canonical"), Str(v, "print"), Strings(v, "features"));
            }, StringComparer.Ordinal);
        var messages = (o.TryGetValue("messages", out var g) ? g as IReadOnlyDictionary<string, object?> : null)?
            .Where(kv => kv.Value is IReadOnlyDictionary<string, object?>)
            .ToDictionary(kv => kv.Key, kv => ParseFormat((kv.Value as IReadOnlyDictionary<string, object?>)!), StringComparer.Ordinal);
        return new SurfaceFile(Str(o, "game"), Map(o, "assemblies"), members, messages, Map(o, "types"));
    }

    /// <summary>One of ProLeak.Core's embedded surface files (<c>assemblies.json</c>...), or null when this build has none.</summary>
    public static SurfaceFile? Embedded(string name)
    {
        using var s = typeof(SurfaceFile).Assembly.GetManifestResourceStream("ProLeak.Core.Drift." + name);
        if (s == null) { return null; }
        using var r = new StreamReader(s);
        return Parse(r.ReadToEnd());
    }

    private static string Str(IReadOnlyDictionary<string, object?> o, string key) => JsonTree.Str(o, key) ?? "";

    private static IReadOnlyList<string> Strings(IReadOnlyDictionary<string, object?> o, string key) =>
        o.TryGetValue(key, out var v) && v is IReadOnlyList<object?> list ? list.OfType<string>().ToList() : Array.Empty<string>();

    private static IReadOnlyDictionary<string, string> Map(IReadOnlyDictionary<string, object?> o, string key) =>
        o.TryGetValue(key, out var v) && v is IReadOnlyDictionary<string, object?> d
            ? d.Where(kv => kv.Value is string).ToDictionary(kv => kv.Key, kv => (kv.Value as string)!, StringComparer.Ordinal)
            : new Dictionary<string, string>();
}
