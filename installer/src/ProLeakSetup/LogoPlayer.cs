using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using SkiaSharp;

namespace ProLeakSetup;

/// <summary>
/// ProLeak's animated logo in an <see cref="Image"/>: it plays while the installer works and rests
/// on its last frame (the whole logo) otherwise. The frames are decoded from the GIF once, away from
/// the window.
/// </summary>
internal sealed class LogoPlayer
{
    private readonly Image _image;
    private readonly DispatcherTimer _timer;
    private List<Bitmap> _frames = new();
    private int _at;
    private bool _playing;

    public LogoPlayer(Image image)
    {
        _image = image;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
        _timer.Tick += (_, _) => Next();
    }

    /// <summary>Decodes the frames, then shows the logo at rest.</summary>
    public async Task Load(Stream gif)
    {
        var bytes = new MemoryStream();
        await gif.CopyToAsync(bytes);
        _frames = await Task.Run(() => Decode(bytes.ToArray()));
        if (_frames.Count > 0 && !_playing) { _image.Source = _frames[^1]; }
        if (_playing) { _timer.Start(); }
    }

    public void Play()
    {
        _playing = true;
        _at = 0;
        if (_frames.Count > 0) { _timer.Start(); }
    }

    public void Stop()
    {
        _playing = false;
        _timer.Stop();
        if (_frames.Count > 0) { _image.Source = _frames[^1]; }
    }

    private void Next()
    {
        if (_frames.Count == 0) { return; }
        _image.Source = _frames[_at];
        _at = (_at + 1) % _frames.Count;
    }

    // Each frame drawn over the one it builds on, as a GIF's frames are.
    private static List<Bitmap> Decode(byte[] gif)
    {
        var frames = new List<Bitmap>();
        using var codec = SKCodec.Create(new MemoryStream(gif, false));
        if (codec == null) { return frames; }
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        var drawn = new SKBitmap[codec.FrameCount];
        for (var i = 0; i < codec.FrameCount; i++)
        {
            var required = codec.FrameInfo[i].RequiredFrame;
            var bitmap = required >= 0 ? drawn[required].Copy() : new SKBitmap(info);
            codec.GetPixels(info, bitmap.GetPixels(), new SKCodecOptions(i, required));
            drawn[i] = bitmap;
            using var image = SKImage.FromBitmap(bitmap);
            using var png = image.Encode(SKEncodedImageFormat.Png, 100);
            frames.Add(new Bitmap(png.AsStream()));
        }
        foreach (var bitmap in drawn) { bitmap?.Dispose(); }
        return frames;
    }
}
