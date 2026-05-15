using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using ProLeak.Rules;
using ProLeak.Server;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// The local server's tuning, read from the rules DLL of the installed map (its Globals) so a game
/// update that retunes them plays at once. A value that cannot be read keeps the one ProLeak was
/// built with; a value that wakes code the local server does not play is named.
/// </summary>
public static class ShippedTuning
{
    // Each read field and where it goes, with the value ProLeak was built with.
    private static readonly (string Field, Func<MatchOptions, object> Get, Action<MatchOptions, object> Set)[] Fields =
    {
        ("HourglassMultiplierToAttacker2v2", o => o.Hourglass2v2.Attacker, (o, v) => o.Hourglass2v2 = (Convert.ToSingle(v), o.Hourglass2v2.Other)),
        ("HourglassMultiplierToNonAttacker2v2", o => o.Hourglass2v2.Other, (o, v) => o.Hourglass2v2 = (o.Hourglass2v2.Attacker, Convert.ToSingle(v))),
        ("HourglassMultiplierToAttacker3v3", o => o.Hourglass3v3.Attacker, (o, v) => o.Hourglass3v3 = (Convert.ToSingle(v), o.Hourglass3v3.Other)),
        ("HourglassMultiplierToNonAttacker3v3", o => o.Hourglass3v3.Other, (o, v) => o.Hourglass3v3 = (o.Hourglass3v3.Attacker, Convert.ToSingle(v))),
        ("HourglassMultiplierToAttacker4v4", o => o.Hourglass4v4.Attacker, (o, v) => o.Hourglass4v4 = (Convert.ToSingle(v), o.Hourglass4v4.Other)),
        ("HourglassMultiplierToNonAttacker4v4", o => o.Hourglass4v4.Other, (o, v) => o.Hourglass4v4 = (o.Hourglass4v4.Attacker, Convert.ToSingle(v))),
        ("LeakBountyScaling4v4", o => o.LeakBountyScaling4v4, (o, v) => o.LeakBountyScaling4v4 = Convert.ToSingle(v)),
        ("SandboxSupplyCap", o => o.SandboxSupplyCap, (o, v) => o.SandboxSupplyCap = Convert.ToInt32(v)),
        ("NoDoubleWorkers", o => o.NoDoubleWorkers, (o, v) => o.NoDoubleWorkers = Convert.ToBoolean(v)),
    };

    private const string Prefix = "LOCAL rules: ";

    /// <summary>Sets the options from <paramref name="rules"/>, returning a line for each thing to know; none when all reads match the build.</summary>
    /// <param name="missing">Why there are no rules, when <paramref name="rules"/> is null.</param>
    public static IReadOnlyList<string> Apply(MatchOptions o, RuleSet? rules, string? missing = null)
    {
        var lines = new List<string>();
        if (rules == null)
        {
            lines.Add(Prefix + "no rules to read (" + (missing ?? "none") + "); using the values ProLeak was built with");
            return lines;
        }
        var values = rules.Initials(DormantKnobs.Type);
        var unreadable = rules.Unreadable(DormantKnobs.Type);
        foreach (var (field, get, set) in Fields)
        {
            var built = get(o);
            if (!values.TryGetValue(field, out var value))
            {
                var why = unreadable.TryGetValue(field, out var reason) ? reason : "not in the rules";
                lines.Add(Prefix + field + " unreadable (" + why + "); using " + Text(built));
                continue;
            }
            if (Equals(value, built)) { continue; }
            set(o, value);
            lines.Add(Prefix + field + " is " + Text(value) + " (ProLeak was built with " + Text(built) + ")");
        }
        foreach (var knob in DormantKnobs.Values)
        {
            if (values.TryGetValue(knob.Key, out var value) && !Equals(value, knob.Value))
            {
                lines.Add(Prefix + knob.Key + " is " + Text(value) + " upstream; ProLeak does not play it");
            }
        }
        return lines;
    }

    /// <summary>The rules DLL inside a map zip, read once per file; null, with why, when it has none or it cannot be read.</summary>
    public static RuleSet? FromMap(string mapZip, out string? problem)
    {
        lock (Cache)
        {
            if (!Cache.TryGetValue(mapZip, out var cached))
            {
                cached = Read(mapZip);
                Cache[mapZip] = cached;
            }
            problem = cached.Problem;
            return cached.Rules;
        }
    }

    private static readonly Dictionary<string, (RuleSet? Rules, string? Problem)> Cache = new(StringComparer.Ordinal);

    private static (RuleSet?, string?) Read(string mapZip)
    {
        try
        {
            using var zip = ZipFile.OpenRead(mapZip);
            var entry = zip.GetEntry("server_triggers.dll");
            if (entry == null) { return (null, Path.GetFileName(mapZip) + " has no server_triggers.dll"); }
            using var dll = entry.Open();
            return (RuleSet.Read(dll), null);
        }
        catch (Exception e)
        {
            return (null, e.GetType().Name + ": " + e.Message);
        }
    }

    private static string Text(object value) => value switch
    {
        float f => f.ToString("R", CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        IFormattable n => n.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };
}
