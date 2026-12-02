using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ProLeak.Core.Distribution;
using Xunit;

namespace ProLeak.Core.Tests;

public class DownloadsTests
{
    // Hands out `chunks` chunks of `size` bytes, each `gap` after it is asked for; then stalls forever
    // if `stall`. Time is simulated: it moves only when the reader arms its idle timer (through
    // Delay), and then runs to whichever comes first, the pending chunk or the reader's timer.
    private sealed class Trickle : Stream
    {
        private readonly int _size;
        private readonly long _gap;
        private readonly bool _stall;
        private readonly List<(long Due, TaskCompletionSource<bool> Timer)> _timers = new();
        private int _left;
        private long _now;
        private long _due;
        private TaskCompletionSource<int>? _read;

        public Trickle(int chunks, int size, TimeSpan gap, bool stall)
        {
            _left = chunks;
            _size = size;
            _gap = gap.Ticks;
            _stall = stall;
        }

        public Task Delay(TimeSpan wait)
        {
            var timer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _timers.Add((_now + wait.Ticks, timer));
            while (_read != null && !timer.Task.IsCompleted)
            {
                var next = _timers.Count == 0 ? long.MaxValue : _timers.Min(t => t.Due);
                if (_due <= next)
                {
                    _now = _due;
                    _left--;
                    var read = _read;
                    _read = null;
                    read.SetResult(_size);
                    break;
                }
                _now = next;
                foreach (var due in _timers.Where(t => t.Due <= _now).ToList())
                {
                    _timers.Remove(due);
                    due.Timer.SetResult(true);
                }
            }
            return timer.Task;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken token)
        {
            if (_left == 0 && !_stall) { return Task.FromResult(0); }
            _read = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            _due = _left == 0 ? long.MaxValue : _now + _gap;
            return _read.Task;
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    // Reads `stream` in simulated time, where the whole read is over by the time the call returns.
    private static Task<byte[]> ReadAll(Trickle stream, long maxBytes, TimeSpan idle)
    {
        var reading = Downloads.ReadAllAsync(stream, maxBytes, idle, stream.Delay);
        Assert.True(reading.IsCompleted, "the reader waits without an idle timer on its read");
        return reading;
    }

    [Fact]
    public async Task AStalledDownloadEnds()
    {
        var stream = new Trickle(2, 10, TimeSpan.Zero, stall: true);
        var e = await Assert.ThrowsAsync<TimeoutException>(() => ReadAll(stream, 1000, TimeSpan.FromMilliseconds(200)));
        Assert.Contains("no data", e.Message);
    }

    [Fact]
    public async Task ASlowButSteadyDownloadFinishes()
    {
        var stream = new Trickle(10, 10, TimeSpan.FromMilliseconds(50), stall: false);
        var data = await ReadAll(stream, 1000, TimeSpan.FromMilliseconds(300));
        Assert.Equal(100, data.Length);
    }

    [Fact]
    public async Task AnOversizedDownloadIsRefused()
    {
        var stream = new Trickle(10, 10, TimeSpan.Zero, stall: false);
        await Assert.ThrowsAsync<InvalidDataException>(() => ReadAll(stream, 50, TimeSpan.FromSeconds(5)));
    }
}
