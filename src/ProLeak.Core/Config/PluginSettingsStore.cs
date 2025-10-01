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
    public SettingsLoad(IDictionary<string, object?> values, IReadOnlyList<string> warnings, IDictionary<string, string?>? unknown = null)
    {
        Values = values;
        Warnings = warnings;
        Unknown = unknown ?? new Dictionary<string, string?>(StringComparer.Ordinal);
    }

    public IDictionary<string, object?> Values { get; }
    public IReadOnlyList<string> Warnings { get; }

    /// <summary>Saved values of keys plugin.yml does not declare: settings the plugin declares from code when it loads.</summary>
    public IDictionary<string, string?> Unknown { get; }
}

public static class PluginSettingsStore
{
    public static SettingsLoad Load(string path, IReadOnlyList<SettingSpec> specs)
    {
        var values = specs.ToDictionary(s => s.Key, s => s.Default, StringComparer.Ordinal);
        var warnings = new List<string>();
        var unknown = new Dictionary<string, string?>(StringComparer.Ordinal);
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
            var raw = (kv.Value as YamlScalarNode)?.Value;
            if (spec == null)
            {
                unknown[key] = raw;
                continue;
            }
            if (spec.TryCoerce(raw, out var v, out var reason))
            {
                values[key] = v;
            }
            else
            {
                warnings.Add($"{key}: {reason}, using default");
            }
        }
        return new SettingsLoad(values, warnings, unknown);
    }

    /// <summary>
    /// Declares a setting from the plugin's code. Its value is the one saved earlier when that is
    /// still valid, else its default. Declaring the same setting again changes nothing; a different
    /// one under a key already taken is refused. Returns a warning when a saved value was dropped.
    /// </summary>
    public static string? Define(List<SettingSpec> declared, IReadOnlyList<SettingSpec> fromManifest,
        IDictionary<string, object?> values, IDictionary<string, string?> unknown, SettingSpec spec)
    {
        if (fromManifest.Any(s => s.Key == spec.Key)) { throw new ArgumentException($"{spec.Key}: already declared in plugin.yml"); }
        var known = declared.FirstOrDefault(s => s.Key == spec.Key);
        if (known != null)
        {
            if (known.SameAs(spec)) { return null; }
            throw new ArgumentException($"{spec.Key}: already declared with another type, range or default");
        }
        if (!spec.TryCoerce(spec.Default, out var fallback, out var bad))
        {
            throw new ArgumentException($"{spec.Key}: default {bad}");
        }
        declared.Add(spec);
        values[spec.Key] = fallback;
        if (!unknown.TryGetValue(spec.Key, out var raw)) { return null; }
        unknown.Remove(spec.Key);
        if (spec.TryCoerce(raw, out var saved, out var reason))
        {
            values[spec.Key] = saved;
            return null;
        }
        return $"{spec.Key}: {reason}, using default";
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

    /// <param name="unknown">Saved values of settings not declared in this session, written back unchanged.</param>
    public static void Save(string path, IDictionary<string, object?> values, IDictionary<string, string?>? unknown = null)
    {
        var root = new YamlMappingNode();
        var all = new Dictionary<string, object?>(values, StringComparer.Ordinal);
        foreach (var kv in unknown ?? new Dictionary<string, string?>())
        {
            if (!all.ContainsKey(kv.Key)) { all[kv.Key] = kv.Value; }
        }
        foreach (var kv in all.OrderBy(k => k.Key, StringComparer.Ordinal))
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
