using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace ProLeak.Core.Recording;

/// <summary>
/// Reads a recording as a stream. The header is read on open; <see cref="Records"/> yields the
/// records of each whole chunk and, once enumerated, sets <see cref="Index"/>, <see cref="Footer"/>
/// and <see cref="ChecksumOk"/>. A file without a valid end (the game crashed, or bytes are
/// missing, or its end does not match what it holds) is <see cref="Cut"/>, with the reason in
/// <see cref="Problem"/>: its whole chunks still come back, its footer is null.
/// </summary>
public sealed class DemoReader : IDisposable
{
    // Larger than any header, footer or chunk ProLeak writes; a bigger length is damage.
    internal const int MostBytes = 64 * 1024 * 1024;

    private readonly Stream _stream;
    private readonly Crc32 _crc = new();
    private readonly List<(long FirstTick, long Offset, long Records)> _index = new();
    private long _position;

    private DemoReader(Stream stream) => _stream = stream;

    public DemoHeader Header { get; private set; } = new();
    public DemoFooter? Footer { get; private set; }
    public bool Cut { get; private set; } = true;
    /// <summary>Why the file is cut, once <see cref="Records"/> is enumerated; null for a whole file.</summary>
    public string? Problem { get; private set; }
    public bool ChecksumOk { get; private set; }
    public IReadOnlyList<(long FirstTick, long Offset, long Records)> Index => _index;

    public static DemoReader Open(Stream stream)
    {
        var r = new DemoReader(stream);
        var magic = r.Take(DemoFormat.Magic.Length);
        if (magic == null || !magic.SequenceEqual(DemoFormat.Magic)) { throw new DemoFormatException("not a ProLeak recording"); }
        var version = r.Take(2) is { } v ? BitConverter.ToUInt16(v, 0) : throw new DemoFormatException("the recording ends in its header");
        if (version > DemoFormat.Version)
        {
            throw new DemoFormatException($"the recording is format {version}; this ProLeak reads format {DemoFormat.Version}");
        }
        if (version == 0) { throw new DemoFormatException("not a ProLeak recording"); }
        var json = r.Sized() ?? throw new DemoFormatException("the recording ends in its header");
        r.Header = DemoFormat.ParseHeader(Encoding.UTF8.GetString(json));
        return r;
    }

    public IEnumerable<DemoRecord> Records()
    {
        while (true)
        {
            var at = _position;
            var mark = Take(1);
            if (mark == null)
            {
                Problem = "the file ends before its index: the game or ProLeak stopped while it was written";
                yield break;
            }
            if (mark[0] == DemoFormat.IndexMark)
            {
                End(at);
                yield break;
            }
            if (mark[0] != DemoFormat.ChunkMark)
            {
                Problem = $"unexpected data at byte {at}";
                yield break;
            }
            var chunk = Chunk();
            if (chunk == null)
            {
                Problem = $"the chunk at byte {at} is damaged, or the file ends inside it";
                yield break;
            }
            _index.Add((chunk.Value.First, at, chunk.Value.Records.Count));
            foreach (var record in chunk.Value.Records) { yield return record; }
        }
    }

    public void Dispose() => _stream.Dispose();

    private (long First, List<DemoRecord> Records)? Chunk()
    {
        var sizes = Take(16);
        if (sizes == null) { return null; }
        var packedLength = BitConverter.ToUInt32(sizes, 0);
        var rawLength = BitConverter.ToUInt32(sizes, 4);
        var first = BitConverter.ToInt64(sizes, 8);
        if (packedLength > MostBytes || rawLength > MostBytes) { return null; }
        var packed = Take(Convert.ToInt32(packedLength));
        if (packed == null) { return null; }
        try
        {
            var raw = Inflate(packed, Convert.ToInt32(rawLength));
            if (raw == null) { return null; }
            var records = new List<DemoRecord>();
            var previous = first;
            while (raw.Position < raw.Length)
            {
                var kind = Varint.Read(raw);
                var tick = previous + Varint.ReadSigned(raw);
                previous = tick;
                if (kind > DemoFormat.LastKind) { return null; }
                var record = new DemoRecord { Tick = tick };
                if (kind == 0 || kind == 1)
                {
                    record.Kind = kind == 0 ? DemoKind.Server : DemoKind.Client;
                    var tag = raw.ReadByte();
                    if (tag < 0) { return null; }
                    record.Tag = Convert.ToByte(tag);
                    record.Subject = Convert.ToUInt16(Varint.Read(raw));
                    record.Payload = Bytes(raw);
                }
                else if (kind == 2)
                {
                    record.Kind = DemoKind.Dev;
                    record.Dev = Encoding.UTF8.GetString(Bytes(raw));
                }
                else if (kind == 3)
                {
                    record.Kind = DemoKind.WaveState;
                    record.Payload = Bytes(raw);
                }
                else
                {
                    Bytes(raw);
                    continue;
                }
                records.Add(record);
            }
            return (first, records);
        }
        catch (Exception e) when (e is InvalidDataException || e is EndOfStreamException || e is OverflowException)
        {
            return null;
        }
    }

    // The chunk's records, which must inflate to exactly the length it claims: reading stops one
    // byte past it, so a chunk can never make the reader hold more than it said.
    private static MemoryStream? Inflate(byte[] packed, int length)
    {
        var buffer = new byte[length + 1];
        var got = 0;
        using (var deflate = new DeflateStream(new MemoryStream(packed), CompressionMode.Decompress))
        {
            int read;
            while (got < buffer.Length && (read = deflate.Read(buffer, got, buffer.Length - got)) > 0) { got += read; }
        }
        return got == length ? new MemoryStream(buffer, 0, length, writable: false) : null;
    }

    private static byte[] Bytes(MemoryStream raw)
    {
        var length = Varint.Read(raw);
        if (length > Convert.ToUInt64(raw.Length - raw.Position)) { throw new EndOfStreamException("a record runs past its chunk"); }
        var b = new byte[length];
        if (raw.Read(b, 0, b.Length) != b.Length) { throw new EndOfStreamException("a record runs past its chunk"); }
        return b;
    }

    // The index, the footer and the trailer, which must match the chunks read and close the file;
    // anything missing or wrong leaves the file cut, with the reason.
    private void End(long indexAt)
    {
        try
        {
            var count = ReadVarint();
            var entries = new List<(long FirstTick, long Offset, long Records)>();
            for (ulong i = 0; i < count; i++)
            {
                var entry = Take(16);
                if (entry == null) { break; }
                entries.Add((BitConverter.ToInt64(entry, 0), BitConverter.ToInt64(entry, 8), Convert.ToInt64(ReadVarint())));
            }
            var mark = Take(1);
            var json = mark != null && mark[0] == DemoFormat.FooterMark ? Sized() : null;
            var crc = _crc.Value;
            var trailer = json == null ? null : Take(8 + 4 + DemoFormat.EndMagic.Length);
            if (trailer == null || !trailer.Skip(12).SequenceEqual(DemoFormat.EndMagic))
            {
                Problem = "the file ends inside its index or footer";
                return;
            }
            if (BitConverter.ToInt64(trailer, 0) != indexAt || !entries.SequenceEqual(_index))
            {
                Problem = "the index does not match the chunks";
                return;
            }
            if (Take(1) != null)
            {
                Problem = "the file holds data after its end";
                return;
            }
            Footer = DemoFormat.ParseFooter(Encoding.UTF8.GetString(json!));
            ChecksumOk = BitConverter.ToUInt32(trailer, 8) == crc;
            Cut = false;
        }
        catch (Exception e) when (e is InvalidDataException || e is EndOfStreamException || e is DemoFormatException || e is OverflowException)
        {
            Problem = "the index or footer is damaged";
            Footer = null;
        }
    }

    private ulong ReadVarint()
    {
        var bytes = new List<byte>();
        while (true)
        {
            var b = Take(1) ?? throw new EndOfStreamException("the file ends inside a number");
            bytes.Add(b[0]);
            if ((b[0] & 0x80) == 0) { break; }
            if (bytes.Count >= 10) { throw new InvalidDataException("a number runs past ten bytes"); }
        }
        return Varint.Read(new MemoryStream(bytes.ToArray()));
    }

    // A u32 length and that many bytes, or null when the file ends first.
    private byte[]? Sized()
    {
        var length = Take(4);
        if (length == null) { return null; }
        var n = BitConverter.ToUInt32(length, 0);
        return n > MostBytes ? null : Take(Convert.ToInt32(n));
    }

    // Exactly n bytes, counted into the checksum, or null when the file ends first.
    private byte[]? Take(int n)
    {
        var b = new byte[n];
        var got = 0;
        while (got < n)
        {
            var read = _stream.Read(b, got, n - got);
            if (read <= 0) { return null; }
            got += read;
        }
        _crc.Update(b, 0, n);
        _position += n;
        return b;
    }
}
