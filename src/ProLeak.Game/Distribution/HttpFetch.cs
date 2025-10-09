using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using ProLeak.Core.Distribution;
using ProLeak.Core.Runtime;

namespace ProLeak.Game.Distribution;

/// <summary>
/// Downloads on the thread pool and hands each result to the main thread queue, so the game never
/// waits on the network. Reads <c>file://</c> URLs from disk (the dev override).
/// </summary>
internal sealed class HttpFetch : IFetch
{
    private readonly HttpClient _client;
    private readonly MainThreadQueue _main;

    public HttpFetch(MainThreadQueue main, string userAgent)
    {
        _main = main;
        _client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        _client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
    }

    public void Fetch(string url, long maxBytes, Action<byte[]?, string?> done)
    {
        Task.Run(async () =>
        {
            byte[]? data = null;
            string? error = null;
            try
            {
                data = url.StartsWith("file://", StringComparison.Ordinal) ? ReadFile(url, maxBytes) : await Download(url, maxBytes);
            }
            catch (Exception e)
            {
                error = e is AggregateException a && a.InnerException != null ? a.InnerException.Message : e.Message;
            }
            _main.Enqueue(() => done(data, error));
        });
    }

    private static byte[] ReadFile(string url, long maxBytes)
    {
        var info = new FileInfo(new Uri(url).LocalPath);
        if (!info.Exists) { throw new FileNotFoundException("not found: " + info.FullName); }
        if (info.Length > maxBytes) { throw new InvalidDataException($"larger than {maxBytes} bytes"); }
        return File.ReadAllBytes(info.FullName);
    }

    private async Task<byte[]> Download(string url, long maxBytes)
    {
        using var response = await _client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"HTTP {response.StatusCode.ToString("D")} {response.ReasonPhrase}");
        }
        if (response.Content.Headers.ContentLength > maxBytes) { throw new InvalidDataException($"larger than {maxBytes} bytes"); }
        using var input = await response.Content.ReadAsStreamAsync();
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int n;
        while ((n = await input.ReadAsync(buffer, 0, buffer.Length)) > 0)
        {
            if (output.Length + n > maxBytes) { throw new InvalidDataException($"larger than {maxBytes} bytes"); }
            output.Write(buffer, 0, n);
        }
        return output.ToArray();
    }
}
