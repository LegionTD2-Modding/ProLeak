using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProLeak.Core.Manifest;

public enum SettingType { Int, Float, Bool, String, Choice, Color }

public sealed class SettingSpec
{
    public SettingSpec(string key, SettingType type, string label, object? @default,
        double? min = null, double? max = null, IReadOnlyList<string>? values = null, string hint = "")
    {
        Hint = hint;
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
    public string Hint { get; }

    /// <summary>
    /// True when <paramref name="other"/> declares the same setting: key, type, label, subtitle,
    /// help, range, choices and default.
    /// </summary>
    public bool SameAs(SettingSpec other) =>
        Key == other.Key && Type == other.Type && Label == other.Label && Hint == other.Hint && Min == other.Min && Max == other.Max
        && Values.SequenceEqual(other.Values) && Equals(Default?.ToString(), other.Default?.ToString());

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
            default:
                reason = "unknown type";
                return false;
        }
    }

    private bool InRange(double v, out string reason)
    {
        reason = "";
        if (Min.HasValue && v < Min.Value) { reason = $"below min {Min.Value.ToString(CultureInfo.InvariantCulture)}"; return false; }
        if (Max.HasValue && v > Max.Value) { reason = $"above max {Max.Value.ToString(CultureInfo.InvariantCulture)}"; return false; }
        return true;
    }
}
