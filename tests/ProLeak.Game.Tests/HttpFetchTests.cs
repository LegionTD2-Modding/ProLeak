using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using ProLeak.Core.Distribution;
using ProLeak.Core.Runtime;
using ProLeak.Game.Distribution;
using Xunit;

namespace ProLeak.Game.Tests;

// The game's downloader against a local HTTP server: each answer reaches the main thread queue,
// and the caller never waits on the network.
public sealed class HttpFetchTests : IDisposable
{
    private const string Body = "{\"tag_name\": \"v0.4.0\"}";
    private const string Tag = "\"abc\"";
    private readonly HttpListener _server = new();
    private readonly string _root;
    private readonly MainThreadQueue _main = new();
    private readonly HttpFetch _fetch;
    private readonly ManualResetEventSlim _release = new();

    public HttpFetchTests()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = probe.LocalEndpoint is IPEndPoint end ? end.Port : throw new InvalidOperationException("no local port");
        probe.Stop();
        _root = $"http://127.0.0.1:{port}/";
        _server.Prefixes.Add(_root);
        _server.Start();
        new Thread(Serve) { IsBackground = true }.Start();
        _fetch = new HttpFetch(_main, "ProLeak/test");
    }

    public void Dispose()
    {
        _release.Set();
        _server.Close();
    }

    private void Serve()
    {
        while (_server.IsListening)
        {
            HttpListenerContext context;
            try { context = _server.GetContext(); }
            catch (Exception e) when (e is HttpListenerException || e is ObjectDisposedException || e is InvalidOperationException) { return; }
            ThreadPool.QueueUserWorkItem(_ => Answer(context));
        }
    }

    private void Answer(HttpListenerContext context)
    {
        var response = context.Response;
        try
        {
            switch (context.Request.Url!.AbsolutePath)
            {
                case "/release":
                    if (context.Request.Headers["If-None-Match"] == Tag)
                    {
                        response.StatusCode = 304;
                        break;
                    }
                    response.Headers["ETag"] = Tag;
                    var bytes = Encoding.UTF8.GetBytes(Body);
                    response.OutputStream.Write(bytes, 0, bytes.Length);
                    break;
                case "/latest":
                    response.StatusCode = 302;
                    response.RedirectLocation = "/releases/tag/v0.4.0";
                    break;
                case "/hangs":
                    _release.Wait(TimeSpan.FromSeconds(30));
                    break;
                default:
                    response.StatusCode = context.Request.Url.AbsolutePath == "/plain" ? 200 : 404;
                    break;
            }
        }
        finally
        {
            try { response.Close(); }
            catch (Exception e) when (e is HttpListenerException || e is ObjectDisposedException) { }
        }
    }

    // Drains the main thread queue until done has run, or the limit passes.
    private void Pump(Func<bool> done, TimeSpan limit)
    {
        var clock = Stopwatch.StartNew();
        while (!done() && clock.Elapsed < limit)
        {
            _main.Drain(e => throw e);
            Thread.Sleep(10);
        }
    }

    [Fact]
    public void AnAnswerWithoutAnETagBringsTheBodyAndItsETag()
    {
        Fetched? answer = null;
        _fetch.FetchIfChanged(_root + "release", 1024, null, a => answer = a);
        Pump(() => answer != null, TimeSpan.FromSeconds(10));
        Assert.Equal(Body, Encoding.UTF8.GetString(answer!.Data!));
        Assert.Equal(Tag, answer.ETag);
        Assert.False(answer.Unchanged);
        Assert.Null(answer.Error);
    }

    [Fact]
    public void TheCurrentETagIsAnsweredUnchanged()
    {
        Fetched? answer = null;
        _fetch.FetchIfChanged(_root + "release", 1024, Tag, a => answer = a);
        Pump(() => answer != null, TimeSpan.FromSeconds(10));
        Assert.True(answer!.Unchanged);
        Assert.Null(answer.Data);
        Assert.Null(answer.Error);
    }

    [Fact]
    public void AnOldETagBringsTheNewBody()
    {
        Fetched? answer = null;
        _fetch.FetchIfChanged(_root + "release", 1024, "\"old\"", a => answer = a);
        Pump(() => answer != null, TimeSpan.FromSeconds(10));
        Assert.False(answer!.Unchanged);
        Assert.Equal(Body, Encoding.UTF8.GetString(answer.Data!));
    }

    [Fact]
    public void AnErrorStatusIsAnError()
    {
        Fetched? answer = null;
        _fetch.FetchIfChanged(_root + "missing", 1024, Tag, a => answer = a);
        Pump(() => answer != null, TimeSpan.FromSeconds(10));
        Assert.False(answer!.Unchanged);
        Assert.Contains("404", answer.Error);
    }

    [Fact]
    public void LocateGivesTheAbsoluteRedirect()
    {
        string? location = null, error = null;
        var answered = false;
        _fetch.Locate(_root + "latest", (l, e) => (location, error, answered) = (l, e, true));
        Pump(() => answered, TimeSpan.FromSeconds(10));
        Assert.Null(error);
        Assert.Equal(_root + "releases/tag/v0.4.0", location);
    }

    [Fact]
    public void LocateRefusesAnAnswerThatDoesNotRedirect()
    {
        foreach (var path in new[] { "plain", "missing" })
        {
            string? location = null, error = null;
            var answered = false;
            _fetch.Locate(_root + path, (l, e) => (location, error, answered) = (l, e, true));
            Pump(() => answered, TimeSpan.FromSeconds(10));
            Assert.Null(location);
            Assert.NotNull(error);
        }
    }

    // A server that never answers, as GitHub during an outage: the call returns at once, and a
    // check that holds a copy gives up after a few seconds.
    [Fact]
    public void AServerThatHangsNeitherBlocksTheCallerNorHoldsACheckForLong()
    {
        Fetched? answer = null;
        string? locateError = null;
        var clock = Stopwatch.StartNew();
        _fetch.FetchIfChanged(_root + "hangs", 1024, Tag, a => answer = a);
        _fetch.Locate(_root + "hangs", (_, e) => locateError = e);
        Assert.True(clock.ElapsedMilliseconds < 500, $"the calls took {clock.ElapsedMilliseconds} ms");
        Pump(() => answer != null && locateError != null, TimeSpan.FromSeconds(15));
        Assert.NotNull(answer);
        Assert.Equal("timed out", answer!.Error);
        Assert.NotNull(locateError);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10), $"gave up after {clock.Elapsed.TotalSeconds:0.0} s");
    }
}
