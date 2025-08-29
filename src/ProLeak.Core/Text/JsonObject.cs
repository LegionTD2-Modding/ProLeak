using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ProLeak.Core.Text;

/// <summary>Reads a flat JSON object of scalars (JSON is YAML, so YamlDotNet parses it).</summary>
public static class JsonObject
{
    public static IDictionary<string, string> Strings(string json)
    {
        var shape = JsonShape.Check(json);
        if (shape != null) { throw new ArgumentException("not JSON: " + shape); }
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(json));
            if (stream.Documents.FirstOrDefault()?.RootNode is not YamlMappingNode m)
            {
                throw new ArgumentException("expected a JSON object");
            }
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in m.Children)
            {
                if (kv.Key is YamlScalarNode k && kv.Value is YamlScalarNode v) { d[k.Value ?? ""] = v.Value ?? ""; }
                else { throw new ArgumentException("expected only scalar values"); }
            }
            return d;
        }
        catch (YamlException e)
        {
            throw new ArgumentException("not JSON: " + e.Message);
        }
    }

    public static IDictionary<string, double> Numbers(string json) =>
        Strings(json).ToDictionary(kv => kv.Key, kv =>
            double.TryParse(kv.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)
                ? d : throw new ArgumentException($"{kv.Key} must be a number"));
}
