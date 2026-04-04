using System;
using System.IO;
using ProLeak.Core.Manifest;
using Xunit;

namespace ProLeak.Core.Tests;

public class PluginIconTests : IDisposable
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0 };
    private readonly string _root = Path.Combine(Path.GetTempPath(), "proleak-icon-" + Guid.NewGuid().ToString("N"));
    private readonly string _plugin;

    public PluginIconTests()
    {
        _plugin = Path.Combine(_root, "a.b");
        Directory.CreateDirectory(Path.Combine(_plugin, "art"));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void APictureInsideTheFolderIsShown()
    {
        File.WriteAllBytes(Path.Combine(_plugin, "art", "icon.png"), Png);
        Assert.Equal(Path.Combine(_plugin, "art", "icon.png"), PluginIcon.File(_plugin, "art/icon.png"));
    }

    [Fact]
    public void AMissingFileAFileThatIsNoPictureOrATooLargeOneIsNot()
    {
        Assert.Null(PluginIcon.File(_plugin, "icon.png"));
        File.WriteAllText(Path.Combine(_plugin, "fake.png"), "<svg/>");
        Assert.Null(PluginIcon.File(_plugin, "fake.png"));
        var big = new byte[PluginManifest.MostIconBytes + 1];
        Png.CopyTo(big, 0);
        File.WriteAllBytes(Path.Combine(_plugin, "big.png"), big);
        Assert.Null(PluginIcon.File(_plugin, "big.png"));
    }

    [Fact]
    public void AFileOutsideTheFolderIsNot()
    {
        File.WriteAllBytes(Path.Combine(_root, "other.png"), Png);
        Assert.Null(PluginIcon.File(_plugin, "../other.png"));
        Assert.Null(PluginIcon.File(_plugin, null));
    }

    [Fact]
    public void DownloadedBytesArePicturesOnlyAsPngOrJpeg()
    {
        Assert.True(PluginIcon.IsPicture(Png));
        Assert.True(PluginIcon.IsPicture(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }));
        Assert.False(PluginIcon.IsPicture(System.Text.Encoding.ASCII.GetBytes("<html>")));
    }
}
