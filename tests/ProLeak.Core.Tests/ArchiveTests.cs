using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using ProLeak.Core.Distribution;
using Xunit;

namespace ProLeak.Core.Tests;

public class ArchiveTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-zip-" + Guid.NewGuid().ToString("N"));
    private string Dest => Path.Combine(_dir, "out");

    // 0xA1FF0000 as a signed int: a Unix symlink mode (0xA1FF) in the high 16 bits.
    private const int SymlinkAttributes = -1577123840;

    public ArchiveTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, true);

    private static MemoryStream Zip(params (string Name, string Text)[] entries) => Zip(null, entries);

    private static MemoryStream Zip(Action<ZipArchiveEntry>? tweak, params (string Name, string Text)[] entries)
    {
        var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            foreach (var (name, text) in entries)
            {
                var e = z.CreateEntry(name);
                tweak?.Invoke(e);
                using var w = new StreamWriter(e.Open(), new UTF8Encoding(false));
                w.Write(text);
            }
        }
        ms.Position = 0;
        return ms;
    }

    private ArchiveResult Extract(Stream zip, bool stripTop = true, int maxEntries = 2000, long maxBytes = 20_000_000) =>
        Archive.Extract(zip, Dest, stripTop, Archive.PluginFiles, maxEntries, maxBytes);

    [Fact]
    public void ExtractsAllowedFilesUnderTheTopFolder()
    {
        var r = Extract(Zip(("owner-repo-abc/plugin.yml", "id: a"), ("owner-repo-abc/main.py", "x = 1"),
            ("owner-repo-abc/ui/page.js", "1"), ("owner-repo-abc/assets/", ""), ("owner-repo-abc/assets/icon.PNG", "png"),
            ("owner-repo-abc/build.sh", "rm -rf /"), ("owner-repo-abc/lib/native.dll", "MZ")));
        Assert.True(r.Ok, r.Error);
        Assert.Equal("x = 1", File.ReadAllText(Path.Combine(Dest, "main.py")));
        Assert.True(File.Exists(Path.Combine(Dest, "plugin.yml")));
        Assert.True(File.Exists(Path.Combine(Dest, "ui", "page.js")));
        Assert.True(File.Exists(Path.Combine(Dest, "assets", "icon.PNG")));
        Assert.False(File.Exists(Path.Combine(Dest, "build.sh")));
        Assert.False(Directory.Exists(Path.Combine(Dest, "lib")));
        Assert.Equal(new[] { "build.sh", "lib/native.dll" }, r.Skipped);
    }

    [Fact]
    public void KeepsPathsWhenNotStripping()
    {
        var r = Archive.Extract(Zip(("BepInEx/plugins/ProLeak/ProLeak.Core.dll", "dll"), ("install.sh", "sh")), Dest, false, _ => true, 10, 1000);
        Assert.True(r.Ok, r.Error);
        Assert.Equal("dll", File.ReadAllText(Path.Combine(Dest, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll")));
        Assert.Empty(r.Skipped);
    }

    [Theory]
    [InlineData("top/../evil.py", "..")]
    [InlineData("top/a/../../evil.py", "..")]
    [InlineData("/etc/evil.py", "absolute")]
    [InlineData("top/C:/evil.py", "absolute")]
    [InlineData("top\\..\\evil.py", "..")]
    public void RefusesUnsafePathsAndWritesNothing(string name, string reason)
    {
        var r = Extract(Zip(("top/a.py", "1"), (name, "2")));
        Assert.False(r.Ok);
        Assert.Contains(reason, r.Error);
        Assert.False(Directory.Exists(Dest));
        Assert.False(File.Exists(Path.Combine(_dir, "evil.py")));
    }

    [Theory]
    [InlineData("top/a\0b.py")]
    [InlineData("top/a|b.py")]
    [InlineData("top/a\u0001b.py")]
    [InlineData("top/a<b.py")]
    public void RefusesNamesNoFileSystemTakesAndWritesNothing(string name)
    {
        var r = Extract(Zip(("top/a.py", "1"), (name, "2")));
        Assert.False(r.Ok);
        Assert.Contains("bad archive path", r.Error);
        Assert.False(Directory.Exists(Dest));
    }

    [Fact]
    public void RefusesTooManyEntries()
    {
        var r = Extract(Zip(("top/a.py", "1"), ("top/b.py", "2"), ("top/c.py", "3")), maxEntries: 2);
        Assert.False(r.Ok);
        Assert.Contains("entries", r.Error);
        Assert.False(Directory.Exists(Dest));
    }

    [Fact]
    public void RefusesTooManyBytes()
    {
        var r = Extract(Zip(("top/a.py", new string('x', 600)), ("top/b.py", new string('y', 600))), maxBytes: 1000);
        Assert.False(r.Ok);
        Assert.Contains("bytes", r.Error);
        Assert.False(Directory.Exists(Dest));
    }

    [Fact]
    public void RefusesMoreThanOneTopFolderWhenStripping()
    {
        var r = Extract(Zip(("one/a.py", "1"), ("two/b.py", "2")));
        Assert.False(r.Ok);
        Assert.Contains("top folder", r.Error);
    }

    [Fact]
    public void RefusesLinks()
    {
        var r = Extract(Zip(e => e.ExternalAttributes = SymlinkAttributes, ("top/link.py", "/etc/passwd")));
        Assert.False(r.Ok);
        Assert.Contains("link", r.Error);
        Assert.False(Directory.Exists(Dest));
    }

    [Fact]
    public void RefusesSomethingThatIsNotAZip()
    {
        var r = Extract(new MemoryStream(Encoding.UTF8.GetBytes("<html>rate limited</html>")));
        Assert.False(r.Ok);
        Assert.Contains("zip", r.Error);
    }

    [Theory]
    [InlineData("plugin.yml", true)]
    [InlineData("a/b.py", true)]
    [InlineData("sound.ogg", true)]
    [InlineData("ui/page.html", true)]
    [InlineData("art/icon.svg", true)]
    [InlineData("x.json", false)]
    [InlineData("notes.md", false)]
    [InlineData("data.yml", false)]
    [InlineData("plugin.bundle", false)]
    [InlineData("bundle/Lanes/water.png", false)]
    [InlineData("bundle/Lanes/Water.shader", false)]
    [InlineData("a.pyc", false)]
    [InlineData("a.dll", false)]
    [InlineData("Makefile", false)]
    [InlineData("a.py.exe", false)]
    public void PluginFileAllowlist(string path, bool kept) => Assert.Equal(kept, Archive.PluginFiles(path));

    [Fact]
    public void ABundleFolderIsKnownByWhatTheInstallLeftOut()
    {
        Assert.True(Archive.HasBundleSources(new[] { "build.sh", "bundle/Lanes/Water.shader" }));
        Assert.False(Archive.HasBundleSources(new[] { "build.sh", "art/bundle.txt" }));
    }
}
