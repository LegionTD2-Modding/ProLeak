using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;

namespace ProLeak.Core.Recording;

/// <summary>
/// Writes one recording. <see cref="Add"/> takes records from any thread; with <c>background</c>
/// a thread opens the file, encodes, compresses and writes everything, including the end that
/// <see cref="Close"/> asks for, so no caller waits on the disk; without it everything is written
/// at <see cref="Close"/>. At most <c>capacity</c> records wait; more are dropped and counted. A
/// write failure sets <see cref="Error"/> (reported once through <c>onError</c>), leaves the file
/// as written (cut) and drops the rest; it is never thrown.
/// </summary>
public sealed class DemoWriter : IDisposable
{
    private readonly BlockingCollection<DemoRecord> _queue;
    private readonly Thread? _thread;
    private readonly Crc32 _crc = new();
    private readonly MemoryStream _raw = new();
    private readonly List<(long FirstTick, long Offset, long Records)> _index = new();
    private FileStream? _file;
    private long _position;
    private long _chunkFirst;
    private long _previous;
    private long _chunkRecords;
    private long _written;
    private long _dropped;
    private int _closed;

    public DemoWriter(string path, DemoHeader header, int capacity = 100_000, bool background = true)
    {
        FilePath = path;
        _queue = new BlockingCollection<DemoRecord>(capacity);
        try
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(folder)) { Directory.CreateDirectory(folder); }
            _file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
            Put(DemoFormat.Magic);
            Put(BitConverter.GetBytes(DemoFormat.Version));
            var json = Encoding.UTF8.GetBytes(DemoFormat.HeaderJson(header));
            Put(BitConverter.GetBytes(json.Length));
            Put(json);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Fail(e);
        }
        if (background)
        {
            _thread = new Thread(Drain) { IsBackground = true, Name = "proleak-record" };
            _thread.Start();
        }
    }

    public string FilePath { get; }

    /// <summary>Why the file stopped being written, or null.</summary>
    public string? Error { get; private set; }

    public long Dropped => Interlocked.Read(ref _dropped);

    /// <summary>Any thread. Dropped and counted once closed or when the queue is full.</summary>
    public void Add(DemoRecord record)
    {
        if (Volatile.Read(ref _closed) != 0 || !_queue.TryAdd(record)) { Interlocked.Increment(ref _dropped); }
    }

    /// <summary>
    /// Asks for what waits, the last chunk, the index, <paramref name="footer"/> (its record and
    /// dropped counts filled in) and the trailer, and the file's close. With a background thread
    /// it returns at once; <see cref="Wait"/> waits for the end.
    /// </summary>
    public void Close(DemoFooter footer)
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) { return; }
        _queue.CompleteAdding();
        if (_thread != null) { _thread.Join(); } else { Drain(); }
        if (_file == null) { return; }
        try
        {
            Flush();
            var indexAt = _position;
            var index = new MemoryStream();
            index.WriteByte(DemoFormat.IndexMark);
            Varint.Write(index, Convert.ToUInt64(_index.Count));
            foreach (var (first, offset, records) in _index)
            {
                index.Write(BitConverter.GetBytes(first), 0, 8);
                index.Write(BitConverter.GetBytes(offset), 0, 8);
                Varint.Write(index, Convert.ToUInt64(records));
            }
            Put(index.ToArray());
            footer.Records = _written;
            footer.Dropped = Dropped;
            var json = Encoding.UTF8.GetBytes(DemoFormat.FooterJson(footer));
            Put(new[] { DemoFormat.FooterMark });
            Put(BitConverter.GetBytes(json.Length));
            Put(json);
            var crc = _crc.Value;
            Put(BitConverter.GetBytes(indexAt));
            Put(BitConverter.GetBytes(crc));
            Put(DemoFormat.EndMagic);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Fail(e);
        }
        finally
        {
            _file?.Dispose();
            _file = null;
        }
    }

    public void Dispose() => Close(new DemoFooter());

    private void Drain()
    {
        foreach (var record in _queue.GetConsumingEnumerable())
        {
            if (_file == null)
            {
                Interlocked.Increment(ref _dropped);
                continue;
            }
            try { Append(record); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Fail(e);
                Interlocked.Increment(ref _dropped);
            }
        }
    }

    private void Append(DemoRecord r)
    {
        if (_chunkRecords > 0 && (r.Tick >= _chunkFirst + DemoFormat.ChunkMillis || _raw.Length >= DemoFormat.ChunkBytes)) { Flush(); }
        if (_chunkRecords == 0)
        {
            _chunkFirst = r.Tick;
            _previous = r.Tick;
        }
        var kind = Convert.ToInt32(r.Kind);
        Varint.Write(_raw, Convert.ToUInt64(kind));
        Varint.WriteSigned(_raw, r.Tick - _previous);
        switch (r.Kind)
        {
            case DemoKind.Server:
            case DemoKind.Client:
                _raw.WriteByte(r.Tag);
                Varint.Write(_raw, r.Subject);
                Bytes(r.Payload ?? Array.Empty<byte>());
                break;
            case DemoKind.Dev:
                Bytes(Encoding.UTF8.GetBytes(r.Dev ?? ""));
                break;
            default:
                Bytes(r.Payload ?? Array.Empty<byte>());
                break;
        }
        _previous = r.Tick;
        _chunkRecords++;
        _written++;
    }

    private void Bytes(byte[] b)
    {
        Varint.Write(_raw, Convert.ToUInt64(b.Length));
        _raw.Write(b, 0, b.Length);
    }

    private void Flush()
    {
        if (_chunkRecords == 0) { return; }
        var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, CompressionLevel.Optimal, leaveOpen: true))
        {
            _raw.Position = 0;
            _raw.CopyTo(deflate);
        }
        var offset = _position;
        Put(new[] { DemoFormat.ChunkMark });
        Put(BitConverter.GetBytes(Convert.ToUInt32(packed.Length)));
        Put(BitConverter.GetBytes(Convert.ToUInt32(_raw.Length)));
        Put(BitConverter.GetBytes(_chunkFirst));
        Put(packed.ToArray());
        _index.Add((_chunkFirst, offset, _chunkRecords));
        _raw.SetLength(0);
        _chunkRecords = 0;
    }

    private void Put(byte[] bytes)
    {
        _file!.Write(bytes, 0, bytes.Length);
        _crc.Update(bytes, 0, bytes.Length);
        _position += bytes.Length;
    }

    private void Fail(Exception e)
    {
        Error ??= e.Message;
        try { _file?.Dispose(); }
        catch (IOException) { }
        _file = null;
    }
}
