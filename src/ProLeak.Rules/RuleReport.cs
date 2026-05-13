using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ProLeak.Rules;

/// <summary>The patch report: what a game update changed in the rules, put against the ProLeak code that copies them.</summary>
public static class RuleReport
{
    public static string Write(RuleChanges changes, IReadOnlyList<(string Rule, string Member)> ports, IReadOnlyCollection<string> notPorted,
        string before, string after)
    {
        var sb = new StringBuilder();
        sb.Append("# Game rules: ").Append(before).Append(" to ").Append(after).Append("\n\n");
        if (changes.None)
        {
            sb.Append("No rule changed.\n");
            return sb.ToString();
        }
        IReadOnlyList<string> PortsOf(string rule) => ports.Where(p => PortLinks.Covers(p.Rule, rule)).Select(p => p.Member).Distinct().ToList();
        var ported = changes.Changed.Where(c => PortsOf(c.Rule).Count > 0).ToList();
        var unported = changes.Changed.Where(c => PortsOf(c.Rule).Count == 0 && !notPorted.Any(n => PortLinks.Covers(n, c.Rule))).ToList();
        if (ported.Count > 0)
        {
            sb.Append("## Changed rules ProLeak ports\n\n");
            foreach (var (rule, diff) in ported)
            {
                sb.Append("### ").Append(rule).Append("\n\nPorted by: ").Append(string.Join(", ", PortsOf(rule))).Append("\n\n");
                Diff(sb, diff);
            }
        }
        if (unported.Count > 0)
        {
            sb.Append("## Changed rules with no port\n\n");
            foreach (var (rule, diff) in unported)
            {
                sb.Append("### ").Append(rule).Append("\n\n");
                Diff(sb, diff);
            }
        }
        if (changes.Tuning.Count > 0)
        {
            sb.Append("## Tuning values\n\n| Field | Before | After | |\n|---|---|---|---|\n");
            foreach (var (field, was, now) in changes.Tuning)
            {
                var woke = DormantKnobs.Values.TryGetValue(field, out var dormant) && Equals(was, dormant) && !Equals(now, dormant);
                sb.Append("| ").Append(field).Append(" | ").Append(Text(was)).Append(" | ").Append(Text(now)).Append(" | ")
                    .Append(woke ? "dormant knob woke up" : "").Append(" |\n");
            }
            sb.Append('\n');
        }
        List("Host members now called", changes.HostAdded, sb);
        List("Host members no longer called", changes.HostRemoved, sb);
        List("Added rules", changes.Added, sb);
        List("Removed rules", changes.Removed, sb);
        return sb.ToString();
    }

    private static void Diff(StringBuilder sb, IReadOnlyList<string> diff)
    {
        sb.Append("```diff\n");
        foreach (var line in diff) { sb.Append(line).Append('\n'); }
        sb.Append("```\n\n");
    }

    private static void List(string title, IReadOnlyList<string> items, StringBuilder sb)
    {
        if (items.Count == 0) { return; }
        sb.Append("## ").Append(title).Append("\n\n");
        foreach (var item in items) { sb.Append("- ").Append(item).Append('\n'); }
        sb.Append('\n');
    }

    private static string Text(object? value) => value switch
    {
        null => "(none)",
        float f => f.ToString("R", CultureInfo.InvariantCulture),
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        IFormattable n => n.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };
}
