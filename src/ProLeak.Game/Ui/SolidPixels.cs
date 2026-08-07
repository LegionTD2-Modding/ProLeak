using ProLeak.Core.Ui;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>The game's pictures made solid (<see cref="SolidAlpha"/>) for the ground and ProLeak's UI, once (<see cref="Cache"/>).</summary>
internal static class SolidPixels
{
    // Stretches the opacity of the texture (readable) as SolidAlpha does.
    public static void Apply(Texture2D texture, bool mipmaps)
    {
        var pixels = texture.GetPixels32();
        var rgba = new byte[pixels.Length * 4];
        for (var i = 0; i < pixels.Length; i++) { rgba[i * 4 + 3] = pixels[i].a; }
        SolidAlpha.Apply(rgba);
        for (var i = 0; i < pixels.Length; i++) { pixels[i].a = rgba[i * 4 + 3]; }
        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: mipmaps);
    }

    /// <summary>A PNG picture's solid copy, as a PNG; null when it cannot be read.</summary>
    public static byte[]? Png(byte[] png)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
        try
        {
            if (!texture.LoadImage(png)) { return null; }
            Apply(texture, mipmaps: false);
            return texture.EncodeToPNG();
        }
        finally
        {
            Object.Destroy(texture);
        }
    }
}
