using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Streaming;

/// <summary>
/// What one stream client wants: event name patterns and the log channel. A pattern is an event
/// name in which a whole part may be <c>*</c>, standing for one or more parts. Raw network events
/// (<c>net.*</c>) are never streamed.
/// </summary>
public sealed class Subscription
{
    public static readonly Subscription None = new(Array.Empty<string[]>(), false);

    /// <summary>The most distinct patterns one subscription may hold.</summary>
    public const int MaxPatterns = 64;

    private readonly IReadOnlyList<string[]> _patterns;

    private Subscription(IReadOnlyList<string[]> patterns, bool log)
    {
        _patterns = patterns;
        Log = log;
    }

    public bool Log { get; }

    /// <summary>True when the client asked for nothing: no pattern and no log.</summary>
    public bool IsEmpty => _patterns.Count == 0 && !Log;

    public static bool IsNetwork(string name) => name.StartsWith("net.", StringComparison.Ordinal);

    public bool Matches(string name)
    {
        if (IsNetwork(name)) { return false; }
        var parts = name.Split('.');
        return _patterns.Any(p => Match(p, 0, parts, 0));
    }

    private static bool Match(string[] pattern, int pi, string[] parts, int ni)
    {
        if (pi == pattern.Length) { return ni == parts.Length; }
        if (pattern[pi] == "*")
        {
            for (var end = ni + 1; end <= parts.Length; end++)
            {
                if (Match(pattern, pi + 1, parts, end)) { return true; }
            }
            return false;
        }
        return ni < parts.Length && pattern[pi] == parts[ni] && Match(pattern, pi + 1, parts, ni + 1);
    }

    /// <summary>
    /// A <c>{"type": "subscribe", "events": [...], "log": bool}</c> message, checked against the
    /// events that exist; or the reason it is refused.
    /// </summary>
    public static (Subscription? Subscription, string? Error) Parse(string json, IEnumerable<string> known)
    {
        object? root;
        try
        {
            root = JsonTree.Parse(json);
        }
        catch (ArgumentException e)
        {
            return (null, e.Message);
        }
        if (root is not IReadOnlyDictionary<string, object?> obj) { return (null, "expected a JSON object"); }
        if (JsonTree.Str(obj, "type") != "subscribe") { return (null, "expected type subscribe"); }
        if (!obj.TryGetValue("events", out var raw) || raw is not IReadOnlyList<object?> list) { return (null, "events must be a list of patterns"); }
        var log = false;
        if (obj.TryGetValue("log", out var rawLog))
        {
            if (rawLog is not string l || (l != "true" && l != "false")) { return (null, "log must be true or false"); }
            log = l == "true";
        }
        var names = known.Where(n => !IsNetwork(n)).ToList();
        var patterns = new List<string[]>();
        if (list.Any(i => i is not string)) { return (null, "events must be a list of patterns"); }
        var texts = list.OfType<string>().Distinct(StringComparer.Ordinal).ToList();
        if (texts.Count > MaxPatterns) { return (null, $"at most {MaxPatterns} patterns"); }
        foreach (var text in texts)
        {
            var pattern = text.Split('.');
            if (pattern.Any(p => p.Length == 0 || (p.Contains("*") && p != "*"))) { return (null, $"{text}: * stands for whole name parts only"); }
            if (IsNetwork(text) || pattern[0] == "net") { return (null, $"{text}: network events are not streamed"); }
            var parsed = new Subscription(new[] { pattern }, false);
            if (!names.Any(parsed.Matches)) { return (null, $"{text}: matches no event"); }
            patterns.Add(pattern);
        }
        return (new Subscription(patterns, log), null);
    }
}
