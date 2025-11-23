using System;
using System.IO;
using ProLeak.Core.Text;
using Xunit;

namespace ProLeak.Core.Tests;

public class FileCacheTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-filecache-" + Guid.NewGuid().ToString("N"));
    private int _loads;

    public FileCacheTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        if (Directory.Exists(_dir)) { Directory.Delete(_dir, true); }
    }

    private FileCache<string> Cache() => new(path =>
    {
        _loads++;
        return Directory.Exists(path) ? string.Join("|", Directory.GetFiles(path)) : File.ReadAllText(path);
    });

    private string Write(string name, string text)
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllText(path, text);
        return path;
    }

    [Fact]
    public void AFileIsReadOnceWhileItIsUnchanged()
    {
        var cache = Cache();
        var path = Write("a.json", "{}");
        var first = cache.Get(path);
        Assert.Same(first, cache.Get(path));
        Assert.Same(first, cache.Get(Path.Combine(_dir, ".", "a.json")));   // the same file by another spelling
        Assert.Equal(1, _loads);
    }

    [Fact]
    public void EachPathIsReadOnce()
    {
        var cache = Cache();
        var folder = Path.Combine(_dir, "map");
        Directory.CreateDirectory(folder);
        var a = Write("a.json", "{}");
        cache.Get(folder);
        cache.Get(a);
        cache.Get(folder);
        cache.Get(a);
        Assert.Equal(2, _loads);
    }

    [Fact]
    public void AFailedReadIsNotKept()
    {
        var calls = 0;
        var cache = new FileCache<string>(path =>
        {
            calls++;
            if (calls == 1) { throw new InvalidDataException("broken"); }
            return "ok";
        });
        var path = Write("a.xml", "<a/>");
        Assert.Throws<InvalidDataException>(() => cache.Get(path));
        Assert.Equal("ok", cache.Get(path));
    }
}
