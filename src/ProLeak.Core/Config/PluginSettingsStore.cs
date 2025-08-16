using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ProLeak.Core.Manifest;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ProLeak.Core.Config;

public sealed class SettingsLoad
{
    public SettingsLoad(IDictionary<string, object?> values, IReadOnlyList<string> warnings)
    {
        Values = values;
        Warnings = warnings;
    }

    public IDictionary<string, object?> Values { get; }
    public IReadOnlyList<string> Warnings { get; }
}

public static class PluginSettingsStore
{
    public static SettingsLoad Load(string path, IReadOnlyList<SettingSpec> specs)
    {
        var values = specs.ToDictionary(s => s.Key, s => s.Default, StringComparer.Ordinal);
        var warnings = new List<string>();
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            return new SettingsLoad(values, warnings);
        }
        YamlMappingNode root;
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(File.ReadAllText(path)));
            root = stream.Documents.FirstOrDefault()?.RootNode as YamlMappingNode ?? new YamlMappingNode();
        }
        catch (Exception e) when (e is YamlException || e is IOException || e is UnauthorizedAccessException)
        {
            warnings.Add($"{Path.GetFileName(path)}: unreadable, using defaults ({e.Message})");
            return new SettingsLoad(values, warnings);
        }
        foreach (var kv in root.Children)
        {
            var key = (kv.Key as YamlScalarNode)?.Value ?? "";
            var spec = specs.FirstOrDefault(s => s.Key == key);
            if (spec == null)
            {
                warnings.Add($"{key}: not a setting of this plugin, ignored");
                continue;
            }
            var raw = (kv.Value as YamlScalarNode)?.Value;
            if (spec.TryCoerce(raw, out var v, out var reason))
            {
                values[key] = v;
            }
            else
            {
                warnings.Add($"{key}: {reason}, using default");
            }
        }
        return new SettingsLoad(values, warnings);
    }

    public static void Set(IReadOnlyList<SettingSpec> specs, IDictionary<string, object?> values, string key, object? raw)
    {
        var spec = specs.FirstOrDefault(s => s.Key == key) ?? throw new ArgumentException($"no setting named '{key}'");
        if (!spec.TryCoerce(raw, out var v, out var reason))
        {
            throw new ArgumentException($"{key}: {reason}");
        }
        values[key] = v;
    }

    public static void Save(string path, IDictionary<string, object?> values)
    {
        var root = new YamlMappingNode();
        foreach (var kv in values.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            var text = kv.Value switch
            {
                null => "",
                bool b => b ? "true" : "false",
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => kv.Value.ToString() ?? "",
            };
            root.Add(kv.Key, new YamlScalarNode(text) { Style = kv.Value is string ? ScalarStyle.DoubleQuoted : ScalarStyle.Plain });
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var w = new StringWriter(CultureInfo.InvariantCulture);
        new YamlStream(new YamlDocument(root)).Save(w, assignAnchors: false);
        File.WriteAllText(path, w.ToString());
    }
}
