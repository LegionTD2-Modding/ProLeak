using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Versioning;

namespace ProLeak.Core.Manifest;

public enum RefusalKind { CoreVersion, MissingDependency, DependencyVersion, Cycle, DependencyRefused, UnknownRequirement, GameChanged }

public sealed class Refusal
{
    public Refusal(RefusalKind kind, string reason)
    {
        Kind = kind;
        Reason = reason;
    }

    public RefusalKind Kind { get; }
    public string Reason { get; }
    public override string ToString() => Reason;
}

public sealed class Resolution
{
    public Resolution(IReadOnlyList<PluginManifest> order, IReadOnlyDictionary<string, Refusal> refused)
    {
        Order = order;
        Refused = refused;
    }

    public IReadOnlyList<PluginManifest> Order { get; }
    public IReadOnlyDictionary<string, Refusal> Refused { get; }
}

public static class DependencyResolver
{
    public static Resolution Resolve(IEnumerable<PluginManifest> manifests, SemVer coreVersion)
    {
        var byId = manifests.ToDictionary(m => m.Id, StringComparer.Ordinal);
        var refused = new Dictionary<string, Refusal>(StringComparer.Ordinal);

        foreach (var m in byId.Values)
        {
            if (!m.CoreRange.Includes(coreVersion))
            {
                refused[m.Id] = new Refusal(RefusalKind.CoreVersion,
                    $"needs ProLeak {m.CoreRange}, this is {coreVersion}");
                continue;
            }
            foreach (var d in m.Depends)
            {
                if (!byId.TryGetValue(d.Id, out var dep))
                {
                    refused[m.Id] = new Refusal(RefusalKind.MissingDependency, $"needs {d.Id}, which is not installed");
                    break;
                }
                if (!d.Range.Includes(dep.Version))
                {
                    refused[m.Id] = new Refusal(RefusalKind.DependencyVersion,
                        $"needs {d.Id} {d.Range}, installed is {dep.Version}");
                    break;
                }
            }
        }

        foreach (var cycle in FindCycles(byId))
        {
            foreach (var id in cycle)
            {
                refused[id] = new Refusal(RefusalKind.Cycle, $"dependency cycle: {string.Join(" -> ", cycle)}");
            }
        }

        // Propagate refusals to dependents until nothing changes.
        bool changed;
        do
        {
            changed = false;
            foreach (var m in byId.Values.Where(m => !refused.ContainsKey(m.Id)))
            {
                var bad = m.Depends.FirstOrDefault(d => refused.ContainsKey(d.Id));
                if (bad != null)
                {
                    refused[m.Id] = new Refusal(RefusalKind.DependencyRefused, $"depends on {bad.Id}, which was refused");
                    changed = true;
                }
            }
        } while (changed);

        var order = new List<PluginManifest>();
        var placed = new HashSet<string>(StringComparer.Ordinal);
        var pending = byId.Values.Where(m => !refused.ContainsKey(m.Id)).OrderBy(m => m.Id, StringComparer.Ordinal).ToList();
        while (pending.Count > 0)
        {
            var next = pending.First(m => m.Depends.All(d => placed.Contains(d.Id)));
            order.Add(next);
            placed.Add(next.Id);
            pending.Remove(next);
        }
        return new Resolution(order, refused);
    }

    public static IReadOnlyList<string> DependentsOf(string id, IEnumerable<PluginManifest> manifests)
    {
        var all = manifests.ToList();
        var result = new List<string>();
        void Visit(string target)
        {
            foreach (var m in all.Where(m => m.Depends.Any(d => d.Id == target)).OrderBy(m => m.Id, StringComparer.Ordinal))
            {
                if (result.Contains(m.Id)) { continue; }
                Visit(m.Id);
                result.Add(m.Id);
            }
        }
        Visit(id);
        return result;
    }

    private static IEnumerable<List<string>> FindCycles(Dictionary<string, PluginManifest> byId)
    {
        var state = new Dictionary<string, int>(StringComparer.Ordinal);   // 1 visiting, 2 done
        var stack = new List<string>();
        var cycles = new List<List<string>>();
        void Visit(string id)
        {
            state[id] = 1;
            stack.Add(id);
            foreach (var d in byId[id].Depends.Where(d => byId.ContainsKey(d.Id)))
            {
                state.TryGetValue(d.Id, out var s);
                if (s == 1)
                {
                    cycles.Add(stack.Skip(stack.IndexOf(d.Id)).Concat(new[] { d.Id }).ToList());
                }
                else if (s == 0)
                {
                    Visit(d.Id);
                }
            }
            stack.RemoveAt(stack.Count - 1);
            state[id] = 2;
        }
        foreach (var id in byId.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            if (!state.ContainsKey(id)) { Visit(id); }
        }
        return cycles.Select(c => c.Distinct().ToList());
    }
}
