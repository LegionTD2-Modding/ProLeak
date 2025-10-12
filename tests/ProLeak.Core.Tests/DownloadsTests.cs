using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ProLeak.Core.Distribution;
using Xunit;

namespace ProLeak.Core.Tests;

public class DownloadsTests
{
    // Hands out `chunks` chunks of `size` bytes, each after `delay`; then stalls forever if `stall`.
    private sealed class Trickle : Stream
    {
        private readonly int _size;
        private readonly TimeSpan _delay;
        private readonly bool _stall;
        private int _left;

        public Trickle(int chunks, int size, TimeSpan delay, bool stall)
        {
            _left = chunks;
            _size = size;
            _delay = delay;
            _stall = stall;
        }

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken token)
        {
            if (_left == 0)
            {
                if (_stall) { await new TaskCompletionSource<int>().Task; }
                return 0;
            }
            await Task.Delay(_delay, token);
            _left--;
            return Math.Min(count, _size);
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

    [Fact]
    public async Task AStalledDownloadEnds()
    {
        var stream = new Trickle(2, 10, TimeSpan.Zero, stall: true);
        var e = await Assert.ThrowsAsync<TimeoutException>(() => Downloads.ReadAllAsync(stream, 1000, TimeSpan.FromMilliseconds(200)));
        Assert.Contains("no data", e.Message);
    }

    [Fact]
    public async Task ASlowButSteadyDownloadFinishes()
    {
        var stream = new Trickle(10, 10, TimeSpan.FromMilliseconds(50), stall: false);
        var data = await Downloads.ReadAllAsync(stream, 1000, TimeSpan.FromMilliseconds(300));
        Assert.Equal(100, data.Length);
    }

    [Fact]
    public async Task AnOversizedDownloadIsRefused()
    {
        var stream = new Trickle(10, 10, TimeSpan.Zero, stall: false);
        await Assert.ThrowsAsync<InvalidDataException>(() => Downloads.ReadAllAsync(stream, 50, TimeSpan.FromSeconds(5)));
    }
}
