using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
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
    private readonly Func<Stream> _open;
    private readonly DemoHeader _header;
    private readonly Action<string>? _onError;
    private readonly Action<DemoWriter>? _onClosed;
    private readonly Thread? _thread;
    private readonly ManualResetEventSlim _done = new(false);
    private readonly object _lock = new();
    private readonly Crc32 _crc = new();
    private readonly MemoryStream _raw = new();
    private readonly List<(long FirstTick, long Offset, long Records)> _index = new();
    private Stream? _file;
    private DemoFooter _footer = new();
    private readonly GameChain? _chain;
    private readonly Action<DemoHeader>? _prepare;
    private string? _error;
    private long _position;
    private long _chunkFirst;
    private long _previous;
    private long _chunkRecords;
    private long _written;
    private long _dropped;
    private int _closed;

    public DemoWriter(string path, DemoHeader header, int capacity = 100_000, bool background = true, Action<string>? onError = null,
        Action<DemoWriter>? onClosed = null, GameChain? chain = null, Action<DemoHeader>? prepare = null)
        : this(() => OpenFile(path), path, header, capacity, background, onError, onClosed, chain, prepare)
    {
    }

    /// <summary>
    /// A writer to the stream <paramref name="open"/> gives, called on the writing thread. With a
    /// <paramref name="chain"/>, the records it writes extend it and the footer holds it, unless a
    /// record was left out (the chain would no longer match the file). <paramref name="prepare"/>
    /// completes the header on the writing thread, before it is written; it must not throw.
    /// </summary>
    public DemoWriter(Func<Stream> open, string path, DemoHeader header, int capacity = 100_000, bool background = true,
        Action<string>? onError = null, Action<DemoWriter>? onClosed = null, GameChain? chain = null, Action<DemoHeader>? prepare = null)
    {
        _chain = chain;
        _prepare = prepare;
        _onClosed = onClosed;
        _open = open;
        FilePath = path;
        _header = header;
        _onError = onError;
        _queue = new BlockingCollection<DemoRecord>(capacity);
        if (background)
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "proleak-record" };
            _thread.Start();
        }
    }

    public string FilePath { get; }

    /// <summary>Why the file stopped being written, or null.</summary>
    public string? Error
    {
        get { lock (_lock) { return _error; } }
    }

    public long Dropped => Interlocked.Read(ref _dropped);

    /// <summary>The footer the file ends with, its counts filled in once it is closed.</summary>
    public DemoFooter Footer => _footer;

    /// <summary>Any thread. Dropped and counted once closed or when the queue is full.</summary>
    public void Add(DemoRecord record)
    {
        if (Volatile.Read(ref _closed) != 0 || !_queue.TryAdd(record)) { Interlocked.Increment(ref _dropped); }
    }

    /// <summary>
    /// With a background thread: waits while the queue is full, so nothing is dropped. Without one
    /// it is <see cref="Add"/>.
    /// </summary>
    public void AddWaiting(DemoRecord record)
    {
        if (_thread == null || Volatile.Read(ref _closed) != 0)
        {
            Add(record);
            return;
        }
        try { _queue.Add(record); }
        catch (InvalidOperationException) { Interlocked.Increment(ref _dropped); }
    }

    /// <summary>Counts <paramref name="count"/> messages left out of the file (they could not be recorded).</summary>
    public void Drop(long count = 1) => Interlocked.Add(ref _dropped, count);

    /// <summary>
    /// Asks for what waits, the last chunk, the index, <paramref name="footer"/> (its record and
    /// dropped counts filled in) and the trailer, and the file's close. With a background thread
    /// it returns at once; <see cref="Wait"/> waits for the end.
    /// </summary>
    public void Close(DemoFooter footer)
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) { return; }
        _footer = footer;
        _queue.CompleteAdding();
        if (_thread == null) { Run(); }
    }

    /// <summary>True once the file is closed, within <paramref name="timeout"/>.</summary>
    public bool Wait(TimeSpan timeout) => _done.Wait(timeout);

    public void Dispose() => Close(new DemoFooter());

    private static Stream OpenFile(string path)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(folder)) { Directory.CreateDirectory(folder); }
        return new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
    }

    private void Run()
    {
        try
        {
            _file = _open();
            _prepare?.Invoke(_header);
            Put(DemoFormat.Magic);
            Put(BitConverter.GetBytes(DemoFormat.Version));
            var json = Encoding.UTF8.GetBytes(DemoFormat.HeaderJson(_header));
            Put(BitConverter.GetBytes(json.Length));
            Put(json);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Fail(e);
        }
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
        Finish();
        // Heard before anyone waiting on the file is let go.
        _onClosed?.Invoke(this);
        _done.Set();
    }

    private void Finish()
    {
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
            _footer.Records = _written;
            _footer.Dropped = Dropped;
            if (_chain != null && Dropped == 0)
            {
                _footer.ChainSalt = _chain.Salt;
                _footer.ChainLinks = _chain.Links.ToList();
            }
            var json = Encoding.UTF8.GetBytes(DemoFormat.FooterJson(_footer));
            Put(new[] { DemoFormat.FooterMark });
            Put(BitConverter.GetBytes(json.Length));
            Put(json);
            var crc = _crc.Value;
            Put(BitConverter.GetBytes(indexAt));
            Put(BitConverter.GetBytes(crc));
            Put(DemoFormat.EndMagic);
            _file?.Flush();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Fail(e);
        }
        finally
        {
            Release();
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
        if (r.Kind == DemoKind.Client) { _chain?.Client(r); }
        else if (r.Kind == DemoKind.WaveState) { _chain?.State(r.Payload ?? Array.Empty<byte>()); }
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
        bool first;
        lock (_lock)
        {
            first = _error == null;
            _error ??= e.Message;
        }
        if (first) { _onError?.Invoke(e.Message); }
        Release();
    }

    // Closes the file; a failure to write what it still buffers is a failure like any other.
    private void Release()
    {
        var file = _file;
        _file = null;
        if (file == null) { return; }
        try { file.Dispose(); }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Fail(e); }
    }
}
