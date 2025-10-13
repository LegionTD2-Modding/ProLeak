using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ProLeak.Core.Text;

/// <summary>
/// Reads any JSON value: objects become read-only dictionaries, arrays read-only lists, scalars
/// their text (numbers and booleans included) and JSON null becomes null.
/// </summary>
public static class JsonTree
{
    public static object? Parse(string json)
    {
        var shape = JsonShape.Check(json);
        if (shape != null) { throw new ArgumentException("not JSON: " + shape); }
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(json));
            var root = stream.Documents.FirstOrDefault()?.RootNode;
            if (root == null) { throw new ArgumentException("not JSON: empty"); }
            return Convert(root);
        }
        catch (YamlException e)
        {
            throw new ArgumentException("not JSON: " + e.Message);
        }
    }

    private static object? Convert(YamlNode node)
    {
        switch (node)
        {
            case YamlMappingNode m:
                var d = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (var kv in m.Children)
                {
                    d[(kv.Key as YamlScalarNode)?.Value ?? ""] = Convert(kv.Value);
                }
                return d;
            case YamlSequenceNode s:
                return s.Children.Select(Convert).ToList();
            case YamlScalarNode v:
                if (v.Style == ScalarStyle.Plain && v.Value == "null") { return null; }
                return v.Value ?? "";
            default:
                throw new ArgumentException("not JSON: unexpected node");
        }
    }

    /// <summary>The string at <paramref name="key"/>, or null when missing or not a scalar.</summary>
    public static string? Str(IReadOnlyDictionary<string, object?> obj, string key) =>
        obj.TryGetValue(key, out var v) ? v as string : null;
}
