using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProLeak.Core.Recording;

/// <summary>A recording described without reading its records: its header, its footer, its size.</summary>
public sealed class RecordingSummary
{
    public RecordingSummary(string path, DemoHeader header, DemoFooter? footer, long size)
    {
        Path = path;
        Header = header;
        Footer = footer;
        Size = size;
    }

    public string Path { get; }
    public DemoHeader Header { get; }
    /// <summary>Null when the file has no valid end (cut).</summary>
    public DemoFooter? Footer { get; }
    public bool Cut => Footer == null;
    public long Size { get; }
}

/// <summary>The recordings in a folder, newest first, read from their head and end only.</summary>
public static class RecordingList
{
    public const string Extension = ".ltd2demo";
    private const int TrailerBytes = 8 + 4 + 8;

    /// <summary>How many recordings <paramref name="folder"/> holds (read or not).</summary>
    public static int Count(string folder) => Directory.Exists(folder) ? Directory.GetFiles(folder, "*" + Extension).Length : 0;

    /// <summary>
    /// The newest recordings' summaries, newest first: at most <paramref name="most"/>, past the
    /// <paramref name="skip"/> newest files (a page of the list). A file this version cannot read
    /// is left out.
    /// </summary>
    public static IReadOnlyList<RecordingSummary> Of(string folder, int most, int skip = 0)
    {
        if (!Directory.Exists(folder)) { return Array.Empty<RecordingSummary>(); }
        var list = new List<RecordingSummary>();
        foreach (var path in Directory.GetFiles(folder, "*" + Extension).OrderByDescending(p => System.IO.Path.GetFileName(p), StringComparer.Ordinal)
                     .Skip(Math.Max(0, skip)))
        {
            if (list.Count >= most) { break; }
            try { list.Add(Summarise(path)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is DemoFormatException)
            {
                // A file this version cannot read as a recording, now or at all: left out of the list.
            }
        }
        return list;
    }

    // Summaries read so far, by path, with the size and write time they were read at.
    private static readonly ConcurrentDictionary<string, (long Length, DateTime Written, RecordingSummary Summary)> Read = new(StringComparer.Ordinal);

    /// <summary>
    /// The header from the file's start; the footer's summary (no message formats) through the
    /// trailer at its end. A file unchanged since it was last read is not read again.
    /// </summary>
    public static RecordingSummary Summarise(string path)
    {
        var info = new FileInfo(path);
        if (Read.TryGetValue(path, out var known) && known.Length == info.Length && known.Written == info.LastWriteTimeUtc) { return known.Summary; }
        using var stream = File.OpenRead(path);
        var header = DemoReader.Open(stream).Header;
        var summary = new RecordingSummary(path, header, Footer(stream), stream.Length);
        Read[path] = (info.Length, info.LastWriteTimeUtc, summary);
        return summary;
    }

    /// <summary>
    /// Reads the <paramref name="most"/> newest recordings' summaries past the <paramref name="skip"/>
    /// newest on a worker thread, so a listing of them finds them read.
    /// </summary>
    public static Task ReadAhead(string folder, int most, Action<string> warn, int skip = 0) => Task.Run(() =>
    {
        try { Of(folder, most, skip); }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            warn("recordings could not be read ahead: " + e.Message);
        }
    });

    /// <summary>Whether the summary of <paramref name="path"/> is read and the file unchanged since.</summary>
    public static bool IsRead(string path)
    {
        var info = new FileInfo(path);
        return Read.TryGetValue(path, out var known) && known.Length == info.Length && known.Written == info.LastWriteTimeUtc;
    }

    // The index and footer the trailer points at, or null when the end is missing or damaged.
    private static DemoFooter? Footer(Stream s)
    {
        if (s.Length < TrailerBytes) { return null; }
        s.Position = s.Length - TrailerBytes;
        var trailer = new byte[TrailerBytes];
        if (s.Read(trailer, 0, TrailerBytes) != TrailerBytes || !trailer.Skip(12).SequenceEqual(DemoFormat.EndMagic)) { return null; }
        var indexAt = BitConverter.ToInt64(trailer, 0);
        if (indexAt <= 0 || indexAt >= s.Length - TrailerBytes) { return null; }
        try
        {
            s.Position = indexAt;
            if (s.ReadByte() != DemoFormat.IndexMark) { return null; }
            var count = Varint.Read(s);
            for (ulong i = 0; i < count; i++)
            {
                s.Position += 16;
                Varint.Read(s);
            }
            if (s.ReadByte() != DemoFormat.FooterMark) { return null; }
            var length = new byte[4];
            if (s.Read(length, 0, 4) != 4) { return null; }
            var n = BitConverter.ToInt32(length, 0);
            if (n < 0 || n > DemoReader.MostBytes) { return null; }
            var json = new byte[n];
            if (s.Read(json, 0, n) != n) { return null; }
            return DemoFormat.ParseFooterSummary(Encoding.UTF8.GetString(json));
        }
        catch (Exception e) when (e is EndOfStreamException || e is InvalidDataException || e is DemoFormatException)
        {
            return null;
        }
    }
}
