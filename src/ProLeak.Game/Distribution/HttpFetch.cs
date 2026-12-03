using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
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
    private static readonly TimeSpan Idle = TimeSpan.FromSeconds(30);
    // How long a check waits when a held copy can stand in for the answer.
    private static readonly TimeSpan Quick = TimeSpan.FromSeconds(5);
    private readonly HttpClient _client;
    private readonly HttpClient _noRedirect;
    private readonly MainThreadQueue _main;

    public HttpFetch(MainThreadQueue main, string userAgent)
    {
        _main = main;
        _client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        _client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        _noRedirect = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = Quick };
        _noRedirect.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
    }

    public void Fetch(string url, long maxBytes, Action<byte[]?, string?> done) =>
        Run(async () => url.StartsWith("file://", StringComparison.Ordinal) ? ReadFile(url, maxBytes) : await Download(url, maxBytes),
            (data, error) => done(data, error));

    public void FetchIfChanged(string url, long maxBytes, string? etag, Action<Fetched> done) =>
        Run(() => Conditional(url, maxBytes, etag), (answer, error) => done(answer ?? new Fetched(null, null, false, error)));

    public void Locate(string url, Action<string?, string?> done) => Run(() => Redirect(url), (location, error) => done(location, error));

    // Runs a request on the thread pool; its result, or the message of what it threw, goes to the main thread.
    private void Run<T>(Func<Task<T>> work, Action<T?, string?> done) where T : class
    {
        Task.Run(async () =>
        {
            T? result = null;
            string? error = null;
            try
            {
                result = await work();
            }
            catch (Exception e)
            {
                error = Message(e);
            }
            _main.Enqueue(() => done(result, error));
        });
    }

    private static string Message(Exception e) => e switch
    {
        AggregateException a when a.InnerException != null => a.InnerException.Message,
        TaskCanceledException => "timed out",
        _ => e.Message,
    };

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
        Require(response);
        return await Body(response, maxBytes);
    }

    private async Task<Fetched> Conditional(string url, long maxBytes, string? etag)
    {
        if (url.StartsWith("file://", StringComparison.Ordinal)) { return new Fetched(ReadFile(url, maxBytes), null, false, null); }
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (etag != null) { request.Headers.TryAddWithoutValidation("If-None-Match", etag); }
        using var limit = new CancellationTokenSource();
        if (etag != null) { limit.CancelAfter(Quick); }
        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        if (response.StatusCode == HttpStatusCode.NotModified) { return new Fetched(null, null, true, null); }
        Require(response);
        return new Fetched(await Body(response, maxBytes), response.Headers.ETag?.ToString(), false, null);
    }

    private async Task<string> Redirect(string url)
    {
        using var request = new HttpRequestMessage(HttpMethod.Head, url);
        using var response = await _noRedirect.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        if (response.StatusCode is < HttpStatusCode.MultipleChoices or >= HttpStatusCode.BadRequest || response.Headers.Location is not { } location)
        {
            Require(response);
            throw new HttpRequestException($"HTTP {response.StatusCode.ToString("D")}: no redirect");
        }
        return (location.IsAbsoluteUri ? location : new Uri(new Uri(url), location)).AbsoluteUri;
    }

    private static void Require(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"HTTP {response.StatusCode.ToString("D")} {response.ReasonPhrase}");
        }
    }

    private static async Task<byte[]> Body(HttpResponseMessage response, long maxBytes)
    {
        if (response.Content.Headers.ContentLength > maxBytes) { throw new InvalidDataException($"larger than {maxBytes} bytes"); }
        using var input = await response.Content.ReadAsStreamAsync();
        return await Downloads.ReadAllAsync(input, maxBytes, Idle);
    }
}
