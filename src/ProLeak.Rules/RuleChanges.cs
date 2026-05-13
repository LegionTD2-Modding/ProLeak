using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Rules;

/// <summary>What changed in the game's rules between two builds.</summary>
public sealed class RuleChanges
{
    private const int Context = 3;
    // Past this many cells, a diff shows the whole changed middle instead of aligning it.
    private const long MostCells = 4_000_000;

    private RuleChanges() { }

    public IReadOnlyList<string> Added { get; private set; } = Array.Empty<string>();
    public IReadOnlyList<string> Removed { get; private set; } = Array.Empty<string>();
    /// <summary>Each changed rule with a line diff of its IL (<c>-</c>, <c>+</c> and context lines).</summary>
    public IReadOnlyList<(string Rule, IReadOnlyList<string> Diff)> Changed { get; private set; } = Array.Empty<(string, IReadOnlyList<string>)>();
    /// <summary>Each tuning value that changed, appeared or went (null on the side it is missing).</summary>
    public IReadOnlyList<(string Field, object? Before, object? After)> Tuning { get; private set; } = Array.Empty<(string, object?, object?)>();
    public IReadOnlyList<string> HostAdded { get; private set; } = Array.Empty<string>();
    public IReadOnlyList<string> HostRemoved { get; private set; } = Array.Empty<string>();

    public bool None => Added.Count == 0 && Removed.Count == 0 && Changed.Count == 0 && Tuning.Count == 0 && HostAdded.Count == 0 && HostRemoved.Count == 0;

    /// <param name="tuningTypes">The full names of the types whose start values are tuning (the game's Globals).</param>
    public static RuleChanges Compare(RuleSet before, RuleSet after, IReadOnlyCollection<string> tuningTypes)
    {
        var tuning = new List<(string, object?, object?)>();
        foreach (var type in tuningTypes)
        {
            var (a, b) = (before.Initials(type), after.Initials(type));
            foreach (var field in a.Keys.Union(b.Keys).OrderBy(f => f, StringComparer.Ordinal))
            {
                var (was, now) = (a.TryGetValue(field, out var x) ? x : null, b.TryGetValue(field, out var y) ? y : null);
                if (!Equals(was, now)) { tuning.Add((field, was, now)); }
            }
        }
        return new RuleChanges
        {
            Added = after.Rules.Keys.Except(before.Rules.Keys).OrderBy(n => n, StringComparer.Ordinal).ToList(),
            Removed = before.Rules.Keys.Except(after.Rules.Keys).OrderBy(n => n, StringComparer.Ordinal).ToList(),
            Changed = before.Rules.Where(r => after.Rules.TryGetValue(r.Key, out var now) && now.Hash != r.Value.Hash)
                .OrderBy(r => r.Key, StringComparer.Ordinal)
                .Select(r => (r.Key, Diff(r.Value.Il, after.Rules[r.Key].Il))).ToList(),
            Tuning = tuning,
            HostAdded = after.HostCalls.Except(before.HostCalls).OrderBy(n => n, StringComparer.Ordinal).ToList(),
            HostRemoved = before.HostCalls.Except(after.HostCalls).OrderBy(n => n, StringComparer.Ordinal).ToList(),
        };
    }

    /// <summary>A unified line diff of two line lists, with three lines of context around each change.</summary>
    public static IReadOnlyList<string> Diff(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        var start = 0;
        while (start < a.Count && start < b.Count && a[start] == b[start]) { start++; }
        var endA = a.Count;
        var endB = b.Count;
        while (endA > start && endB > start && a[endA - 1] == b[endB - 1]) { endA--; endB--; }
        var ops = new List<(char Op, string Line)>();
        for (var i = 0; i < start; i++) { ops.Add((' ', a[i])); }
        ops.AddRange(Middle(a, start, endA, b, start, endB));
        for (var i = endA; i < a.Count; i++) { ops.Add((' ', a[i])); }
        var keep = new bool[ops.Count];
        for (var i = 0; i < ops.Count; i++)
        {
            if (ops[i].Op == ' ') { continue; }
            for (var j = Math.Max(0, i - Context); j <= Math.Min(ops.Count - 1, i + Context); j++) { keep[j] = true; }
        }
        var lines = new List<string>();
        for (var i = 0; i < ops.Count; i++)
        {
            if (!keep[i]) { continue; }
            if (i > 0 && !keep[i - 1] && lines.Count > 0) { lines.Add("..."); }
            lines.Add(ops[i].Op + ops[i].Line);
        }
        return lines;
    }

    // The changed middle aligned by the longest common subsequence of its lines.
    private static IEnumerable<(char, string)> Middle(IReadOnlyList<string> a, int fromA, int toA, IReadOnlyList<string> b, int fromB, int toB)
    {
        int n = toA - fromA, m = toB - fromB;
        if (Convert.ToInt64(n) * m > MostCells)
        {
            for (var i = fromA; i < toA; i++) { yield return ('-', a[i]); }
            for (var j = fromB; j < toB; j++) { yield return ('+', b[j]); }
            yield break;
        }
        var lcs = new int[n + 1, m + 1];
        for (var i = n - 1; i >= 0; i--)
        {
            for (var j = m - 1; j >= 0; j--)
            {
                lcs[i, j] = a[fromA + i] == b[fromB + j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }
        int x = 0, y = 0;
        while (x < n || y < m)
        {
            if (x < n && y < m && a[fromA + x] == b[fromB + y])
            {
                yield return (' ', a[fromA + x]);
                x++;
                y++;
            }
            else if (y < m && (x == n || lcs[x, y + 1] >= lcs[x + 1, y]))
            {
                yield return ('+', b[fromB + y]);
                y++;
            }
            else
            {
                yield return ('-', a[fromA + x]);
                x++;
            }
        }
    }
}
