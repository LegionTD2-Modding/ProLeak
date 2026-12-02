using System;
using System.IO;
using System.Threading.Tasks;

namespace ProLeak.Core.Distribution;

/// <summary>Reads a download body without trusting the peer to keep sending or to stop.</summary>
public static class Downloads
{
    /// <summary>
    /// Reads <paramref name="input"/> to the end. Throws <see cref="TimeoutException"/> when no
    /// data arrives for <paramref name="idle"/> (a slow peer that keeps sending is fine) and
    /// <see cref="InvalidDataException"/> past <paramref name="maxBytes"/>.
    /// </summary>
    public static Task<byte[]> ReadAllAsync(Stream input, long maxBytes, TimeSpan idle) =>
        ReadAllAsync(input, maxBytes, idle, wait => Task.Delay(wait));

    /// <summary>As above, with each read's idle timer made by <paramref name="delay"/>.</summary>
    internal static async Task<byte[]> ReadAllAsync(Stream input, long maxBytes, TimeSpan idle, Func<TimeSpan, Task> delay)
    {
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        while (true)
        {
            var read = input.ReadAsync(buffer, 0, buffer.Length);
            if (await Task.WhenAny(read, delay(idle)).ConfigureAwait(false) != read)
            {
                throw new TimeoutException($"no data for {idle.TotalSeconds} s");
            }
            var n = await read.ConfigureAwait(false);
            if (n == 0) { return output.ToArray(); }
            if (output.Length + n > maxBytes) { throw new InvalidDataException($"larger than {maxBytes} bytes"); }
            output.Write(buffer, 0, n);
        }
    }
}
