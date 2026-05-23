using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ProLeak.Core.Recording;

/// <summary>A recording described in plain lines: what game, how it ended, and where its bytes go.</summary>
public static class DemoSummary
{
    private const int TopMessages = 20;

    /// <summary>
    /// Reads every record of <paramref name="r"/>. <paramref name="names"/> names messages by tag
    /// and subject; <paramref name="fileBytes"/> is the file's size.
    /// </summary>
    public static string Of(DemoReader r, IReadOnlyDictionary<(int Tag, int Subject), string> names, long fileBytes)
    {
        var kinds = new Dictionary<DemoKind, long>();
        var byMessage = new Dictionary<string, (long Records, long Bytes)>(StringComparer.Ordinal);
        long? first = null;
        long last = 0;
        var chained = new List<DemoRecord>();
        foreach (var rec in r.Records())
        {
            kinds[rec.Kind] = kinds.TryGetValue(rec.Kind, out var k) ? k + 1 : 1;
            first ??= rec.Tick;
            last = Math.Max(last, rec.Tick);
            if (rec.Kind is DemoKind.Client or DemoKind.WaveState) { chained.Add(rec); }
            if (rec.Kind is DemoKind.Dev or DemoKind.WaveState) { continue; }
            var name = names.TryGetValue((rec.Tag, rec.Subject), out var n) ? n : $"tag {rec.Tag} subject {rec.Subject}";
            var seen = byMessage.TryGetValue(name, out var s) ? s : (0, 0);
            byMessage[name] = (seen.Records + 1, seen.Bytes + (rec.Payload?.Length ?? 0));
        }
        var h = r.Header;
        var sb = new StringBuilder();
        Line(sb, $"format {h.Format}, game {h.GameVersion}, ProLeak {h.ProLeakVersion}, map {h.Map}, queue {h.Queue}, "
            + $"local {Yes(h.Local)}, dev {Yes(h.Dev)}" + (h.Seed is { } seed ? $", seed {seed}" : ""));
        if (r.Footer is { } f)
        {
            Line(sb, $"result {f.Result}, waves {f.Waves}, records {f.Records}, dropped {f.Dropped}");
            Line(sb, r.ChecksumOk ? "checksum ok" : "checksum failed: the file was changed or damaged");
            Line(sb, GameChain.Check(f.ChainSalt, f.ChainLinks, chained).ToString());
        }
        else
        {
            Line(sb, $"cut: {r.Problem ?? "the file has no end"}; its whole chunks are read");
        }
        Line(sb, $"chunks {r.Index.Count}, records: server {Count(kinds, DemoKind.Server)}, client {Count(kinds, DemoKind.Client)}, dev {Count(kinds, DemoKind.Dev)}, wave states {Count(kinds, DemoKind.WaveState)}");
        var minutes = first is { } start ? (last - start) / 60000.0 : 0;
        var perMinute = minutes > 0 ? (fileBytes / minutes).ToString("0", CultureInfo.InvariantCulture) : "-";
        Line(sb, $"{(minutes * 60).ToString("0.0", CultureInfo.InvariantCulture)} s of game, {fileBytes} bytes, {perMinute} bytes per minute");
        Line(sb, "messages by payload bytes:");
        foreach (var kv in byMessage.OrderByDescending(kv => kv.Value.Bytes).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(TopMessages))
        {
            Line(sb, $"  {kv.Key} {kv.Value.Records} records, {kv.Value.Bytes} bytes");
        }
        return sb.ToString();
    }

    private static long Count(Dictionary<DemoKind, long> kinds, DemoKind kind) => kinds.TryGetValue(kind, out var n) ? n : 0;

    private static string Yes(bool b) => b ? "yes" : "no";

    private static void Line(StringBuilder sb, string text) => sb.Append(text).Append('\n');
}
