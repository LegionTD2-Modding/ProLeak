using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ProLeak.Core.Drift;

public enum ItemStatus { Unchanged, Changed, Missing }

/// <summary>One recorded game member or message, as the running game has it, and the ProLeak features that depend on it.</summary>
public sealed class DriftItem
{
    public DriftItem(string name, string kind, ItemStatus status, string detail, IReadOnlyList<string> features)
    {
        Name = name;
        Kind = kind;
        Status = status;
        Detail = detail;
        Features = features;
    }

    public string Name { get; }
    /// <summary>A member's kind (<c>method</c>...), or <c>message</c>.</summary>
    public string Kind { get; }
    public ItemStatus Status { get; }
    public string Detail { get; }
    public IReadOnlyList<string> Features { get; }
}

/// <summary>
/// The running game against the one ProLeak was built for. Equal assembly files mean nothing
/// changed and nothing else is read; otherwise every recorded member and message of a differing
/// assembly is fingerprinted again, and an assembly that cannot be read counts as changed.
/// </summary>
public sealed class DriftReport
{
    private const string NativesFile = "Natives.dll";

    public DriftReport(string built, string running, bool filesDiffer, IReadOnlyList<DriftItem> items)
    {
        Built = built;
        Running = running;
        FilesDiffer = filesDiffer;
        Items = items;
    }

    public string Built { get; }
    public string Running { get; }
    /// <summary>A game assembly's file differs from (or could not be compared with) the one ProLeak was built against.</summary>
    public bool FilesDiffer { get; }
    /// <summary>The members and messages that changed or are missing; none when the files are the same.</summary>
    public IReadOnlyList<DriftItem> Items { get; }

    public bool Same => !FilesDiffer;

    /// <summary>What changed among the items <paramref name="feature"/> depends on.</summary>
    public IReadOnlyList<DriftItem> For(string feature) => Items.Where(i => i.Features.Contains(feature)).ToList();

    /// <summary>
    /// The comparison itself failed: ProLeak cannot tell what changed, so everything counts as
    /// changed (each part can still be run anyway), with the reason.
    /// </summary>
    public static DriftReport Failed(string built, string running, string reason) =>
        new(built, running, true, new[] { new DriftItem("the game could not be compared with the build", "check", ItemStatus.Changed, reason, new[] { FeatureMap.Core }) });

    public static DriftReport Compare(SurfaceFile built, Func<SurfaceFile> surface, string running, IReadOnlyDictionary<string, string?> runningHashes,
        Func<SurfaceMember, string?> memberPrint, Func<string, MessageFormat, string?> messagePrint)
    {
        var differing = built.Assemblies
            .Where(kv => !runningHashes.TryGetValue(kv.Key, out var h) || h == null || !string.Equals(h, kv.Value, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(kv => kv.Key, kv => runningHashes.TryGetValue(kv.Key, out var h) ? h : null, StringComparer.Ordinal);
        if (differing.Count == 0) { return new DriftReport(built.Game, running, false, Array.Empty<DriftItem>()); }
        var recorded = surface();
        var items = new List<DriftItem>();
        foreach (var m in recorded.Members.Values.OrderBy(m => m.Key, StringComparer.Ordinal))
        {
            var file = m.Assembly + ".dll";
            if (!differing.TryGetValue(file, out var hash)) { continue; }
            var status = hash == null ? ItemStatus.Changed : Status(m.Print, Safe(() => memberPrint(m)));
            if (status == ItemStatus.Unchanged) { continue; }
            var detail = hash == null ? file + " could not be read" : status == ItemStatus.Missing ? "no longer exists" : "its code or signature changed";
            items.Add(new DriftItem(m.Canonical, m.Kind, status, detail, m.Features));
        }
        if (differing.TryGetValue(NativesFile, out var natives))
        {
            foreach (var kv in recorded.Messages.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                var status = natives == null ? ItemStatus.Changed : Status(kv.Value.Print, Safe(() => messagePrint(kv.Key, kv.Value)));
                if (status == ItemStatus.Unchanged) { continue; }
                var detail = natives == null ? NativesFile + " could not be read" : status == ItemStatus.Missing ? "no longer exists" : "its format changed";
                var ev = (kv.Value.Tag == 1 ? "net.out." : "net.in.") + kv.Value.Name;
                items.Add(new DriftItem(kv.Key, "message", status, detail, new[] { ev }));
            }
        }
        return new DriftReport(built.Game, running, true, items);
    }

    private static ItemStatus Status(string recorded, string? live) =>
        live == null ? ItemStatus.Missing : live == recorded ? ItemStatus.Unchanged : ItemStatus.Changed;

    // A fingerprint that throws counts as a change, never as the same.
    private static string? Safe(Func<string?> print)
    {
        try { return print(); }
        catch (Exception) { return "?"; }
    }

    /// <summary>The SHA-256 of a file, lowercase hex; null when it cannot be read.</summary>
    public static string? HashFile(string path)
    {
        try
        {
            using var sha = SHA256.Create();
            using var s = File.OpenRead(path);
            var bytes = sha.ComputeHash(s);
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes) { sb.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)); }
            return sb.ToString();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
    }

    public IReadOnlyList<string> LogLines()
    {
        var changed = Items.Count(i => i.Status == ItemStatus.Changed);
        var missing = Items.Count(i => i.Status == ItemStatus.Missing);
        string head;
        if (Same)
        {
            head = Built == Running ? $"running game {Running}, as built for" : $"built for game {Built}, running {Running}; the game files are the same";
        }
        else
        {
            var versions = Built == Running ? $"built for game {Built}, running {Running}, but the game files differ" : $"built for game {Built}, running {Running}";
            head = $"{versions}; {changed} changed, {missing} missing";
        }
        var lines = new List<string> { head };
        lines.AddRange(Items.Select(i => $"{(i.Status == ItemStatus.Missing ? "missing" : "changed")}: {i.Kind} {i.Name} ({string.Join(", ", i.Features)}): {i.Detail}"));
        return lines;
    }
}
