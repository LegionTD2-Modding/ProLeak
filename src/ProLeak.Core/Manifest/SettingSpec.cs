using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace ProLeak.Core.Manifest;

public enum SettingType { Int, Float, Bool, String, Choice, Color, Multi, Key }

public sealed class SettingSpec
{
    public SettingSpec(string key, SettingType type, string label, object? @default,
        double? min = null, double? max = null, IReadOnlyList<string>? values = null, string subtitle = "", string help = "")
    {
        Subtitle = subtitle;
        Help = help;
        Key = key;
        Type = type;
        Label = label;
        Default = @default;
        Min = min;
        Max = max;
        Values = values ?? Array.Empty<string>();
    }

    public string Key { get; }
    public SettingType Type { get; }
    public string Label { get; }
    public object? Default { get; }
    public double? Min { get; }
    public double? Max { get; }
    public IReadOnlyList<string> Values { get; }

    /// <summary>A short line shown under the label in the settings form, or "".</summary>
    public string Subtitle { get; }

    /// <summary>Longer help shown in a "?" box beside the label, or "".</summary>
    public string Help { get; }

    /// <summary>
    /// True when <paramref name="other"/> declares the same setting: key, type, label, subtitle,
    /// help, range, choices and default.
    /// </summary>
    public bool SameAs(SettingSpec other) =>
        Key == other.Key && Type == other.Type && Label == other.Label && Subtitle == other.Subtitle && Help == other.Help
        && Min == other.Min && Max == other.Max && Values.SequenceEqual(other.Values) && Text(Default) == Text(other.Default);

    /// <summary>A value as the settings file stores it; a multi-select is its items separated by commas.</summary>
    public static string Text(object? value) => value switch
    {
        null => "",
        string s => s,
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        IEnumerable<string> list => string.Join(",", list),
        _ => value.ToString() ?? "",
    };

    // Unity's key names: letters and digits, starting with a letter (A, F12, Alpha1, PageUp).
    private static readonly Regex KeyName = new("^[A-Za-z][A-Za-z0-9]*$", RegexOptions.CultureInvariant);

    /// <summary>Converts a YAML scalar or a stored value to this setting's type.</summary>
    public bool TryCoerce(object? raw, out object? value, out string reason)
    {
        value = null;
        reason = "";
        var text = raw switch
        {
            null => null,
            string s => s,
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => raw.ToString(),
        };
        switch (Type)
        {
            case SettingType.Bool:
                if (raw is bool b) { value = b; return true; }
                if (text == "true" || text == "false") { value = text == "true"; return true; }
                reason = "expected true or false";
                return false;
            case SettingType.Int:
                if (raw is bool || !long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
                {
                    reason = "expected an integer";
                    return false;
                }
                if (!InRange(l, out reason)) { return false; }
                value = l;
                return true;
            case SettingType.Float:
                if (raw is bool || !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ||
                    double.IsNaN(d) || double.IsInfinity(d))
                {
                    reason = "expected a number";
                    return false;
                }
                if (!InRange(d, out reason)) { return false; }
                value = d;
                return true;
            case SettingType.String:
                value = text ?? "";
                return true;
            case SettingType.Choice:
                if (text != null && Values.Contains(text)) { value = text; return true; }
                reason = $"expected one of: {string.Join(", ", Values)}";
                return false;
            case SettingType.Color:
                if (text != null && text.Length == 7 && text[0] == '#' && text.Skip(1).All(Uri.IsHexDigit))
                {
                    value = text.ToLowerInvariant();
                    return true;
                }
                reason = "expected a color as #rrggbb";
                return false;
            case SettingType.Key:
                if (text != null && KeyName.IsMatch(text)) { value = text; return true; }
                reason = "expected a key name such as V, F12 or PageUp";
                return false;
            case SettingType.Multi:
                return TryCoerceMulti(raw, out value, out reason);
            default:
                reason = "unknown type";
                return false;
        }
    }

    private bool TryCoerceMulti(object? raw, out object? value, out string reason)
    {
        value = null;
        reason = "";
        IEnumerable<string?> items;
        switch (raw)
        {
            case string line:
                items = line.Length == 0 ? Array.Empty<string>() : line.Split(',').Select(i => i.Trim());
                break;
            case System.Collections.IEnumerable list:
                var texts = new List<string?>();
                foreach (var item in list)
                {
                    if (item is not string t)
                    {
                        reason = $"expected a list of: {string.Join(", ", Values)}";
                        return false;
                    }
                    texts.Add(t);
                }
                items = texts;
                break;
            default:
                reason = $"expected a list of: {string.Join(", ", Values)}";
                return false;
        }
        var chosen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (item == null || !Values.Contains(item))
            {
                reason = $"expected only items of: {string.Join(", ", Values)}";
                return false;
            }
            chosen.Add(item);
        }
        value = Values.Where(chosen.Contains).ToList();
        return true;
    }

    private bool InRange(double v, out string reason)
    {
        reason = "";
        if (Min.HasValue && v < Min.Value) { reason = $"below min {Min.Value.ToString(CultureInfo.InvariantCulture)}"; return false; }
        if (Max.HasValue && v > Max.Value) { reason = $"above max {Max.Value.ToString(CultureInfo.InvariantCulture)}"; return false; }
        return true;
    }
}
