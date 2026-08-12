using System;
using System.IO;
using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public sealed class SolidCacheTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-solid-" + Guid.NewGuid().ToString("N"));
    private int _made;

    public void Dispose()
    {
        if (Directory.Exists(_dir)) { Directory.Delete(_dir, recursive: true); }
    }

    // Stands in for decoding, making solid and encoding: the source's bytes, each plus one.
    private byte[]? Make(byte[] source)
    {
        _made++;
        var copy = source.ToArray();
        for (var i = 0; i < copy.Length; i++) { copy[i]++; }
        return copy;
    }

    [Fact]
    public void ACopyIsMadeOnceAndReadFromTheCacheAtTheNextStart()
    {
        var source = new byte[] { 1, 2, 3 };
        Assert.Equal(new byte[] { 2, 3, 4 }, new SolidCache(_dir, Make).Of("hud/img/ui/attack_wht.png", source));
        Assert.Equal(new byte[] { 2, 3, 4 }, new SolidCache(_dir, Make).Of("hud/img/ui/attack_wht.png", source));
        Assert.Equal(1, _made);
        Assert.True(File.Exists(Path.Combine(_dir, "ui", "attack_wht.png")));
    }

    [Fact]
    public void ThePictureChangedByAGameUpdateIsMadeAgain()
    {
        new SolidCache(_dir, Make).Of("ui/defense_wht.png", new byte[] { 1 });
        Assert.Equal(new byte[] { 6 }, new SolidCache(_dir, Make).Of("ui/defense_wht.png", new byte[] { 5 }));
        Assert.Equal(2, _made);
    }

    // A copy kept by a ProLeak that made it otherwise (its source stamp alone, or another format)
    // is made again.
    [Fact]
    public void ACopyMadeTheOldWayIsMadeAgain()
    {
        var source = new byte[] { 1 };
        new SolidCache(_dir, Make).Of("ui/defense_wht.png", source);
        var stamp = Path.Combine(_dir, "ui", "defense_wht.png.source");
        File.WriteAllText(stamp, File.ReadAllText(stamp).Split(' ').Last());
        new SolidCache(_dir, Make).Of("ui/defense_wht.png", source);
        Assert.Equal(2, _made);
        Assert.StartsWith(SolidAlpha.Format + " ", File.ReadAllText(stamp));
    }

    [Fact]
    public void ACopyThatCannotBeMadeIsNotKept()
    {
        var cache = new SolidCache(_dir, _ => null);
        Assert.Null(cache.Of("ui/attack_wht.png", new byte[] { 1 }));
        Assert.False(File.Exists(Path.Combine(_dir, "ui", "attack_wht.png")));
        Assert.Equal(new byte[] { 2 }, new SolidCache(_dir, Make).Of("ui/attack_wht.png", new byte[] { 1 }));
    }

    [Fact]
    public void ACacheThatCannotBeWrittenStillGivesTheCopy()
    {
        File.WriteAllText(_dir, "a file where the folder goes");
        try
        {
            Assert.Equal(new byte[] { 2 }, new SolidCache(_dir, Make).Of("ui/attack_wht.png", new byte[] { 1 }));
        }
        finally
        {
            File.Delete(_dir);
        }
    }

    [Fact]
    public void APictureOutsideTheGamesPicturesIsRefused()
    {
        Assert.Null(new SolidCache(_dir, Make).Of("../../config/proleak.yml", new byte[] { 1 }));
        Assert.Equal(0, _made);
    }
}
