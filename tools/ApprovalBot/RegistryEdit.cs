using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Distribution;

namespace ProLeak.ApprovalBot;

/// <summary>The registry file once a checked request is added to it.</summary>
internal static class RegistryEdit
{
    /// <summary>
    /// <paramref name="registryJson"/> with <paramref name="c"/> added: a new entry, or the request's
    /// description and (unless only the description changes) one more version on the listed one,
    /// which the request's issue then owns.
    /// </summary>
    public static string Apply(string registryJson, Checked c, Request r, int issue)
    {
        var (entries, error) = Registry.Parse(registryJson);
        if (error != null) { throw new InvalidOperationException("the registry on main is invalid: " + error); }
        var version = new RegistryVersion(r.Version, r.Commit, c.Notes);
        var list = entries.ToList();
        var at = list.FindIndex(e => e.Id == c.Id);
        if (at < 0)
        {
            list.Add(new RegistryEntry(c.Id, c.Repo, r.Description, issue, new[] { version }));
        }
        else
        {
            var e = list[at];
            IReadOnlyList<RegistryVersion> versions = c.Kind == Change.Description ? e.Versions : e.Versions.Concat(new[] { version }).ToList();
            list[at] = new RegistryEntry(e.Id, c.Repo, r.Description, issue, versions);
        }
        return Registry.Write(list);
    }
}
