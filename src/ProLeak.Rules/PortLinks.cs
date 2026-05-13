using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

namespace ProLeak.Rules;

/// <summary>
/// The links from ProLeak's local server to the game rules it copies: each <c>[Ports("...")]</c>
/// on its types and methods, read from the built DLL without loading it.
/// </summary>
public static class PortLinks
{
    private const string Attribute = "PortsAttribute";

    /// <summary>Each linked rule (a rule name, or a rule type for all its rules) with the ProLeak member that ports it.</summary>
    public static IReadOnlyList<(string Rule, string Member)> Of(string serverDll)
    {
        using var module = ModuleDefinition.ReadModule(serverDll, new ReaderParameters { ReadSymbols = false });
        var links = new List<(string, string)>();
        foreach (var type in module.GetTypes())
        {
            var name = RuleSet.TypeName(type);
            links.AddRange(Ports(type).Select(r => (r, name)));
            foreach (var m in type.Methods) { links.AddRange(Ports(m).Select(r => (r, name + "." + m.Name))); }
        }
        return links.Distinct().OrderBy(l => l.Item1, StringComparer.Ordinal).ThenBy(l => l.Item2, StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<string> Ports(ICustomAttributeProvider p) =>
        p.CustomAttributes.Where(a => a.AttributeType.Name == Attribute && a.ConstructorArguments.Count == 1)
            .Select(a => a.ConstructorArguments[0].Value as string).Where(v => v != null)!;

    /// <summary>Whether <paramref name="name"/> is a rule, or a rule type, of <paramref name="rules"/>.</summary>
    public static bool Names(string name, RuleSet rules) => rules.Rules.ContainsKey(name) || rules.TypeNames.Contains(name);

    /// <summary>Each name that is neither a rule nor a rule type, with the three closest names.</summary>
    public static IReadOnlyList<string> Unresolved(IEnumerable<string> names, RuleSet rules)
    {
        var all = rules.Rules.Keys.Concat(rules.TypeNames).Distinct().ToList();
        return names.Where(n => !Names(n, rules)).Distinct()
            .Select(n => n + " (closest: " + string.Join(", ", all.OrderBy(c => Distance(n, c)).ThenBy(c => c, StringComparer.Ordinal).Take(3)) + ")")
            .ToList();
    }

    /// <summary>Whether a rule falls under a link: the rule itself, or a type it belongs to.</summary>
    public static bool Covers(string link, string rule) =>
        rule == link || rule.StartsWith(link + ".", StringComparison.Ordinal) || rule.StartsWith(link + "+", StringComparison.Ordinal);

    /// <summary>The names of a not-ported list: one per line, <c>#</c> starting a comment.</summary>
    public static IReadOnlyList<string> NotPorted(string path) =>
        File.ReadAllLines(path).Select(l => (l.IndexOf('#') is var hash and >= 0 ? l.Substring(0, hash) : l).Trim()).Where(l => l.Length > 0).ToList();

    private static int Distance(string a, string b)
    {
        var d = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) { d[j] = j; }
        for (var i = 1; i <= a.Length; i++)
        {
            var diagonal = d[0];
            d[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var above = d[j];
                d[j] = Math.Min(Math.Min(d[j] + 1, d[j - 1] + 1), diagonal + (a[i - 1] == b[j - 1] ? 0 : 1));
                diagonal = above;
            }
        }
        return d[b.Length];
    }
}
