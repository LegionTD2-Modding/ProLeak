using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ProLeak.Core.Curated;

/// <summary>
/// A signal to teammates: the team chat line the game sends when a player right-clicks (or
/// Alt-clicks) a HUD element. Its text is {"apexId": key, "customStringDynamicOverrides": [...]}.
/// </summary>
public sealed class Signal
{
    private Signal(string key, IReadOnlyList<string> args)
    {
        Key = key;
        Args = args;
    }

    /// <summary>The localization key, for example wants_to_hire or ping_player_gold.</summary>
    public string Key { get; }

    public IReadOnlyList<string> Args { get; }

    /// <summary>A signal, or null for ordinary chat text.</summary>
    public static Signal? Parse(object? text)
    {
        if (text is not string s || s.Length < 2 || s[0] != '{' || s.IndexOf("\"apexId\"", StringComparison.Ordinal) < 0)
        {
            return null;
        }
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(s));
            if (stream.Documents.FirstOrDefault()?.RootNode is not YamlMappingNode m) { return null; }
            string? key = null;
            var args = new List<string>();
            foreach (var kv in m.Children)
            {
                var name = (kv.Key as YamlScalarNode)?.Value;
                if (name == "apexId" && kv.Value is YamlScalarNode k) { key = k.Value; }
                else if (name == "customStringDynamicOverrides" && kv.Value is YamlSequenceNode seq)
                {
                    args.AddRange(seq.Children.Select(c => (c as YamlScalarNode)?.Value ?? ""));
                }
            }
            return string.IsNullOrEmpty(key) ? null : new Signal(key!, args);
        }
        catch (YamlException)
        {
            return null;
        }
    }

    public static bool IsSignal(object? text) => Parse(text) != null;

    /// <summary>The signal's chat text, serialized the way the game serializes it (compact JSON).</summary>
    public static string Render(string key, IReadOnlyList<string> args)
    {
        var sb = new StringBuilder("{\"apexId\":");
        Quote(sb, key);
        sb.Append(",\"customStringDynamicOverrides\":[");
        for (var i = 0; i < args.Count; i++)
        {
            if (i > 0) { sb.Append(','); }
            Quote(sb, args[i]);
        }
        return sb.Append("]}").ToString();
    }

    // The game's JSON writer's default escaping: quotes, backslashes, control characters and the
    // three line separators it treats as unsafe.
    private static void Quote(StringBuilder sb, string text)
    {
        sb.Append('"');
        foreach (var c in text)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                default:
                    if (c < ' ' || c == '\u0085' || c == '\u2028' || c == '\u2029')
                    {
                        sb.Append("\\u").Append(Convert.ToInt32(c).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else { sb.Append(c); }
                    break;
            }
        }
        sb.Append('"');
    }

    // A "wants to" signal carries [icon, "|proper(<description key>)", needed amount or ""].
    private string Description =>
        Args.Count > 1 && Args[1].StartsWith("|proper(", StringComparison.Ordinal) && Args[1].EndsWith(")", StringComparison.Ordinal)
            ? Args[1].Substring(8, Args[1].Length - 9) : "";

    /// <summary>True for a "wants to" signal about an item: [icon, "|proper(description)", amount].</summary>
    public bool NamesItem => Key.StartsWith("wants_to_", StringComparison.Ordinal) && Args.Count > 2;

    /// <summary>The unit type the signal is about, or "".</summary>
    public string UnitType => Subject("units");

    /// <summary>The research the signal is about, or "".</summary>
    public string Research => Subject("researches");

    private string Subject(string module) =>
        Description.Length > 0 && GameLookups.ByDescription(Description) is { } hit && hit.Module == module ? hit.Id : "";

    /// <summary>The gold or mythium still missing in a "wants to ..., need" signal, else 0.</summary>
    public int Amount => Key.StartsWith("wants_to_", StringComparison.Ordinal) && Args.Count > 2 && int.TryParse(Args[2], out var n) ? n : 0;
}
