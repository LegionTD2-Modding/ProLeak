using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Recording;

namespace ProLeak.Core.Drift;

public enum ReplayKind { Same, Translated, Refused }

/// <summary>Whether a recording plays on the running game, what to tell the player, and the messages to convert.</summary>
public sealed class ReplayVerdict
{
    public ReplayVerdict(ReplayKind kind, IReadOnlyList<string> lines,
        IReadOnlyDictionary<(byte Tag, ushort Subject), (MessageFormat Old, MessageFormat Live)> translate)
    {
        Kind = kind;
        Lines = lines;
        Translate = translate;
    }

    public ReplayKind Kind { get; }
    /// <summary>What the player reads before watching; none when the game is the recording's own.</summary>
    public IReadOnlyList<string> Lines { get; }
    /// <summary>By the recorded tag and subject: the recorded format and the running game's.</summary>
    public IReadOnlyDictionary<(byte Tag, ushort Subject), (MessageFormat Old, MessageFormat Live)> Translate { get; }
}

/// <summary>
/// Decides whether a recording plays on the running game. The recording's own game plays as
/// recorded. On another game each server message type the recording uses is sent as recorded
/// (same format), converted (its fields read the same way, some removed, added or moved), or
/// stops the recording with the reason. A type the game read short while recording stops it on
/// any game.
/// </summary>
public static class ReplayCheck
{
    private const string PrimitiveReader = "aag.Natives.Lib.Networking.Common.INetworkReader::Read";
    private const string Ok = "This recording can be replayed, but it cannot be assumed to be 100% matching the original game it recorded.";

    /// <param name="used">The tag and subject of every server record in the recording.</param>
    /// <param name="history">A game version's recorded formats, for recordings whose footer has none.</param>
    /// <param name="live">The running game's format of a message type, by full name; null when it has none.</param>
    /// <param name="liveReaderPrint">The running game's print of a reader method a step names; null when it has none.</param>
    public static ReplayVerdict Check(DemoHeader header, DemoFooter? footer, IReadOnlyCollection<(byte Tag, ushort Subject)> used,
        Func<string, SurfaceFile?> history, string running, IReadOnlyDictionary<string, string> runningFiles,
        Func<string, MessageFormat?> live, Func<ReadStep, string?> liveReaderPrint)
    {
        var empty = new Dictionary<(byte, ushort), (MessageFormat, MessageFormat)>();
        var sameVersion = header.GameVersion == running;
        var sameFiles = header.GameFiles.Count == 0 || header.GameFiles.All(kv => !runningFiles.TryGetValue(kv.Key, out var h) || h == kv.Value);
        var first = sameVersion ? "The game files differ from the ones this was played on."
            : $"The game version ({header.GameVersion}) this was played on is not the version running ({running}).";
        var formats = footer?.Messages.Count > 0 ? footer.Messages : history(header.GameVersion)?.Messages;
        var byWire = (formats ?? new Dictionary<string, MessageFormat>()).GroupBy(kv => (kv.Value.Tag, kv.Value.Subject))
            .ToDictionary(g => g.Key, g => g.First());
        var servers = used.Where(u => u.Tag != 1).Distinct().ToList();
        var broken = servers.Select(u => byWire.TryGetValue(u, out var f) ? f.Value.Name : null)
            .FirstOrDefault(n => n != null && footer?.Broken.Contains(n) == true);
        if (sameVersion && sameFiles)
        {
            return broken == null ? new ReplayVerdict(ReplayKind.Same, Array.Empty<string>(), empty)
                : Refused(Array.Empty<string>(), $"`{broken}` did not read back when it was recorded");
        }
        if (formats == null || formats.Count == 0) { return Refused(new[] { first }, $"there is no record of the message formats of game {header.GameVersion}"); }
        if (broken != null) { return Refused(new[] { first }, $"`{broken}` did not read back when it was recorded"); }
        var translate = new Dictionary<(byte, ushort), (MessageFormat, MessageFormat)>();
        foreach (var u in servers)
        {
            if (!byWire.TryGetValue(u, out var kv)) { return Refused(new[] { first }, $"a message ({u.Tag}, {u.Subject}) has no recorded format"); }
            var old = kv.Value;
            var now = live(kv.Key);
            if (now == null) { return Refused(new[] { first }, $"`{old.Name}` no longer exists in this game"); }
            if (now.Print == old.Print) { continue; }
            var why = Unconvertible(old, now, liveReaderPrint);
            if (why != null) { return Refused(new[] { first }, $"`{old.Name}` changed in a way ProLeak cannot convert ({why})"); }
            translate[u] = (old, now);
        }
        var lines = new List<string> { first, Ok };
        if (translate.Count > 0) { lines.Add("Converted: " + string.Join(", ", translate.Values.Select(t => $"`{t.Item1.Name}`").Distinct()) + "."); }
        return new ReplayVerdict(ReplayKind.Translated, lines, translate);
    }

    /// <summary>
    /// The same check against a game version's recorded formats instead of a running game, for
    /// tools: a reader method counts as present when that version's formats use it.
    /// </summary>
    public static ReplayVerdict Against(DemoHeader header, DemoFooter? footer, IReadOnlyCollection<(byte Tag, ushort Subject)> used, SurfaceFile against)
    {
        var readers = against.Messages.Values.SelectMany(m => m.Read ?? Array.Empty<ReadStep>())
            .GroupBy(s => s.Reader, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().ReaderPrint, StringComparer.Ordinal);
        return Check(header, footer, used, v => SurfaceFile.Embedded($"history.{v}.json"), against.Game, against.Assemblies,
            name => against.Messages.TryGetValue(name, out var f) ? f : null, step => readers.TryGetValue(step.Reader, out var p) ? p : null);
    }

    // Why a recorded format cannot become the running one; null when it can.
    private static string? Unconvertible(MessageFormat old, MessageFormat now, Func<ReadStep, string?> liveReaderPrint)
    {
        if (old.Read == null || now.Read == null) { return "its format has branches or loops"; }
        var newSteps = now.Read.ToDictionary(s => s.Field, StringComparer.Ordinal);
        foreach (var o in old.Read.Where(s => !s.Constant))
        {
            if (newSteps.TryGetValue(o.Field, out var n))
            {
                if (n.FieldType != o.FieldType) { return $"`{o.Field}` is now {n.FieldType}"; }
                if (n.Reader != o.Reader || n.ReaderPrint != o.ReaderPrint || !n.Args.SequenceEqual(o.Args) || !n.Then.SequenceEqual(o.Then))
                {
                    return $"`{o.Field}` is read differently";
                }
            }
            else if (liveReaderPrint(o) != o.ReaderPrint)
            {
                return $"`{o.Field}` was removed and cannot be skipped";
            }
        }
        var oldFields = new HashSet<string>(old.Read.Select(s => s.Field), StringComparer.Ordinal);
        foreach (var n in now.Read.Where(s => !s.Constant && !oldFields.Contains(s.Field)))
        {
            if (!Defaultable(n)) { return $"`{n.Field}` is new and has no default"; }
        }
        return null;
    }

    /// <summary>A new field ProLeak can write a default for: a plain read of the network reader.</summary>
    public static bool Defaultable(ReadStep step) =>
        step.Reader.StartsWith(PrimitiveReader, StringComparison.Ordinal) && step.Args.Count == 0 && step.Then.Count == 0;

    private static ReplayVerdict Refused(IReadOnlyList<string> before, string reason) =>
        new(ReplayKind.Refused, before.Concat(new[] { $"This recording cannot be replayed because {reason}." }).ToList(),
            new Dictionary<(byte, ushort), (MessageFormat, MessageFormat)>());
}
