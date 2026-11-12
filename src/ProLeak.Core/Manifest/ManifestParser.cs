using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ProLeak.Core.Text;
using ProLeak.Core.Versioning;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ProLeak.Core.Manifest;

public static class ManifestParser
{
    private static readonly HashSet<string> Known = new()
    {
        "id", "name", "version", "author", "description", "proleak", "entry", "depends", "update", "settings", "icon", "card",
    };

    private static readonly Regex EntryPattern = new("^[A-Za-z0-9_]+\\.py$", RegexOptions.CultureInvariant);

    /// <summary>The largest <c>plugin.yml</c> read, in characters.</summary>
    public const int MaxBytes = 64 * 1024;

    /// <summary>The <c>id</c> a plugin.yml declares, or null when it declares none it could be read for.</summary>
    public static string? DeclaredId(string yaml)
    {
        if (YamlShape.Check(yaml, MaxBytes) != null) { return null; }
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(yaml));
            return stream.Documents.FirstOrDefault()?.RootNode is YamlMappingNode root
                && root.Children.TryGetValue(new YamlScalarNode("id"), out var id) && id is YamlScalarNode s ? s.Value : null;
        }
        catch (Exception e) when (e is YamlException || e is InvalidOperationException)
        {
            return null;
        }
    }

    public static ManifestResult Parse(string yaml, string folderName)
    {
        var shape = YamlShape.Check(yaml, MaxBytes);
        if (shape != null) { return new ManifestResult(null, new[] { new ManifestError("(yaml)", shape) }); }
        var errors = new List<ManifestError>();
        YamlMappingNode root;
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(yaml));
            root = stream.Documents.FirstOrDefault()?.RootNode as YamlMappingNode
                ?? throw new YamlException("top level must be a mapping");
        }
        // YamlDotNet throws InvalidOperationException on some malformed flow mappings.
        catch (Exception e) when (e is YamlException || e is InvalidOperationException)
        {
            return new ManifestResult(null, new[] { new ManifestError("(yaml)", e.Message) });
        }

        var map = new Dictionary<string, YamlNode>();
        foreach (var kv in root.Children)
        {
            var key = (kv.Key as YamlScalarNode)?.Value ?? "";
            if (!Known.Contains(key))
            {
                errors.Add(new ManifestError(key, "unknown key"));
                continue;
            }
            map[key] = kv.Value;
        }

        string? Scalar(string key, bool required)
        {
            if (!map.TryGetValue(key, out var node))
            {
                if (required) { errors.Add(new ManifestError(key, "required")); }
                return null;
            }
            if (node is YamlScalarNode s) { return s.Value ?? ""; }
            errors.Add(new ManifestError(key, "must be a single value"));
            return null;
        }

        var id = Scalar("id", true);
        if (id != null)
        {
            if (id.Length > PluginManifest.MaxIdLength)
            {
                errors.Add(new ManifestError("id", $"longer than {PluginManifest.MaxIdLength} characters"));
            }
            else if (!PluginManifest.IdPattern.IsMatch(id))
            {
                errors.Add(new ManifestError("id", "use lowercase letters, digits, and single '.' or '-' between them"));
            }
            else if (id == PluginManifest.ReservedId)
            {
                errors.Add(new ManifestError("id", $"'{id}' is reserved for ProLeak itself"));
            }
            else if (id != folderName)
            {
                errors.Add(new ManifestError("id", $"must equal the folder name '{folderName}'"));
            }
        }

        var name = Scalar("name", true);
        var author = Scalar("author", true);
        var description = Scalar("description", false) ?? "";

        var versionText = Scalar("version", true);
        var version = default(SemVer);
        if (versionText != null && !SemVer.TryParse(versionText, out version))
        {
            errors.Add(new ManifestError("version", $"'{versionText}' is not a semantic version"));
        }

        var rangeText = Scalar("proleak", true);
        SemVerRange? coreRange = null;
        if (rangeText != null && !SemVerRange.TryParse(rangeText, out coreRange))
        {
            errors.Add(new ManifestError("proleak", $"'{rangeText}' is not a version range"));
        }

        var entry = Scalar("entry", false) ?? "main.py";
        if (!EntryPattern.IsMatch(entry))
        {
            errors.Add(new ManifestError("entry", "must be a .py file name in the plugin folder"));
        }

        var depends = new List<Dependency>();
        if (map.TryGetValue("depends", out var depNode))
        {
            if (depNode is YamlSequenceNode seq)
            {
                var i = 0;
                foreach (var item in seq.Children)
                {
                    var field = $"depends[{i++}]";
                    var text = (item as YamlScalarNode)?.Value?.Trim() ?? "";
                    var space = text.IndexOf(' ');
                    var depId = space < 0 ? text : text.Substring(0, space);
                    var depRange = space < 0 ? ">=0" : text.Substring(space + 1);
                    if (!PluginManifest.IdPattern.IsMatch(depId))
                    {
                        errors.Add(new ManifestError(field, $"'{depId}' is not a plugin id"));
                    }
                    else if (!SemVerRange.TryParse(depRange, out var r))
                    {
                        errors.Add(new ManifestError(field, $"'{depRange}' is not a version range"));
                    }
                    else
                    {
                        depends.Add(new Dependency(depId, r));
                    }
                }
            }
            else
            {
                errors.Add(new ManifestError("depends", "must be a list"));
            }
        }

        string? github = null;
        if (map.TryGetValue("update", out var upNode))
        {
            if (upNode is YamlMappingNode up &&
                up.Children.TryGetValue(new YamlScalarNode("github"), out var gh) && gh is YamlScalarNode ghs &&
                Regex.IsMatch(ghs.Value ?? "", "^[A-Za-z0-9-]+/[A-Za-z0-9._-]+$"))
            {
                github = ghs.Value;
            }
            else
            {
                errors.Add(new ManifestError("update", "expected update.github: owner/repo"));
            }
        }

        var icon = Scalar("icon", false);
        if (icon != null && !PluginManifest.PicturePattern.IsMatch(icon))
        {
            errors.Add(new ManifestError("icon", "must be the path of a .png or .jpg file inside the plugin folder"));
        }

        var card = Scalar("card", false);
        if (card != null && !PluginManifest.PicturePattern.IsMatch(card))
        {
            errors.Add(new ManifestError("card", "must be the path of a .png or .jpg file inside the plugin folder"));
        }

        var settings = new List<SettingSpec>();
        if (map.TryGetValue("settings", out var setNode))
        {
            if (setNode is YamlMappingNode sm)
            {
                foreach (var kv in sm.Children)
                {
                    var key = (kv.Key as YamlScalarNode)?.Value ?? "";
                    var spec = ParseSetting(key, kv.Value, out var reason);
                    if (spec == null) { errors.Add(new ManifestError($"settings.{key}", reason)); }
                    else { settings.Add(spec); }
                }
            }
            else
            {
                errors.Add(new ManifestError("settings", "must be a mapping"));
            }
        }

        if (errors.Count > 0)
        {
            return new ManifestResult(null, errors);
        }
        return new ManifestResult(
            new PluginManifest(id!, name!, version, author!, description, coreRange!, entry, depends, github, settings, icon, card),
            errors);
    }

    private static SettingSpec? ParseSetting(string key, YamlNode node, out string reason)
    {
        reason = "";
        if (!Regex.IsMatch(key, "^[a-z][a-z0-9_]*$")) { reason = "key must be snake_case"; return null; }
        if (node is not YamlMappingNode m) { reason = "must be a mapping"; return null; }
        string? Get(string k) =>
            m.Children.TryGetValue(new YamlScalarNode(k), out var v) ? (v as YamlScalarNode)?.Value : null;
        double? Num(string k) =>
            Get(k) is { } s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;

        SettingType type;
        switch (Get("type"))
        {
            case "int": type = SettingType.Int; break;
            case "float": type = SettingType.Float; break;
            case "bool": type = SettingType.Bool; break;
            case "string": type = SettingType.String; break;
            case "choice": type = SettingType.Choice; break;
            case "color": type = SettingType.Color; break;
            case "multi": type = SettingType.Multi; break;
            case "key": type = SettingType.Key; break;
            default: reason = "type must be int, float, bool, string, choice, color, multi or key"; return null;
        }
        var values = new List<string>();
        if (m.Children.TryGetValue(new YamlScalarNode("values"), out var vn) && vn is YamlSequenceNode vs)
        {
            values.AddRange(vs.Children.OfType<YamlScalarNode>().Select(s => s.Value ?? ""));
        }
        if (type == SettingType.Choice && values.Count == 0) { reason = "choice needs values"; return null; }
        if (type == SettingType.Multi && values.Count == 0) { reason = "multi needs values"; return null; }
        if (type == SettingType.Multi && values.Any(v => v.Contains(","))) { reason = "multi values cannot contain a comma"; return null; }
        var min = Num("min");
        var max = Num("max");
        if (min.HasValue && max.HasValue && min > max) { reason = "min is above max"; return null; }

        var probe = new SettingSpec(key, type, Get("label") ?? key, null, min, max, values);
        object? rawDefault = Get("default");
        if (m.Children.TryGetValue(new YamlScalarNode("default"), out var dn) && dn is YamlSequenceNode ds)
        {
            rawDefault = ds.Children.Select(c => (c as YamlScalarNode)?.Value).ToList();
        }
        if (rawDefault == null) { reason = "default is required"; return null; }
        if (!probe.TryCoerce(rawDefault, out var def, out var why)) { reason = "default: " + why; return null; }
        return new SettingSpec(key, type, probe.Label, def, min, max, values, Get("subtitle") ?? "", Get("help") ?? "");
    }
}
