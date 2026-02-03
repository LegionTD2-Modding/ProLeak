using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace ProLeak.Core.Drift;

/// <summary>
/// Every recorded member and message as this runtime fingerprints it, with the lines behind each
/// hash taken on the way. The game writes one in dev mode (<c>drift_dump:</c>).
/// </summary>
public static class DriftDump
{
    /// <summary>The dump of <paramref name="recorded"/> against the assemblies <paramref name="loaded"/> gives.</summary>
    /// <param name="onlyDiffering">Leave out the entries whose live print is the recorded one.</param>
    public static string Write(SurfaceFile recorded, Func<string, Assembly?> loaded, bool onlyDiffering)
    {
        var sb = new StringBuilder();
        var differing = 0;
        // A null recorded print: written always, never counted.
        void Entry(string key, string? recordedPrint, Func<string?> live)
        {
            var (print, hashes) = Fingerprint.Capture(() =>
            {
                try { return live(); }
                catch (Exception e) { return "! " + e.GetBaseException().Message; }
            });
            if (recordedPrint != null && print == recordedPrint && onlyDiffering) { return; }
            if (recordedPrint != null && print != recordedPrint) { differing++; }
            sb.Append("== ").Append(key).Append('\n');
            sb.Append("recorded ").Append(recordedPrint ?? "none").Append('\n');
            sb.Append("live ").Append(print ?? "missing").Append('\n');
            foreach (var kv in hashes) { sb.Append("# ").Append(kv.Key).Append('\n').Append(kv.Value).Append('\n'); }
        }
        foreach (var m in recorded.Members.Values.OrderBy(m => m.Key, StringComparer.Ordinal))
        {
            Entry(m.Key, m.Print, () => loaded(m.Assembly) is { } a && SurfaceScan.Find(a, m) is { } member
                ? SurfaceScan.Describe(member, Array.Empty<string>()).Print : null);
        }
        var natives = loaded("Natives");
        var wire = natives == null ? "" : MessageFormat.Wire(natives);
        // The wire print folds into every message's: its lines once, unrecorded.
        Entry("wire", null, () => natives == null ? null : MessageFormat.Wire(natives));
        foreach (var kv in recorded.Messages.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            Entry(kv.Key, kv.Value.Print, () =>
            {
                var type = natives?.GetType(kv.Key, throwOnError: false);
                if (type == null) { return null; }
                var (tag, subject) = MessageConstants.Read(type);
                return tag == null || subject == null ? "?" : MessageFormat.Of(type, Convert.ToByte(tag.Value), Convert.ToUInt16(subject.Value), wire).Print;
            });
        }
        return $"game {recorded.Game}, {recorded.Members.Count} members, {recorded.Messages.Count} messages, {differing} differing\n" + sb;
    }
}
