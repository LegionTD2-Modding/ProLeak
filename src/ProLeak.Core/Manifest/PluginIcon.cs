using System;
using System.IO;
using System.Linq;

namespace ProLeak.Core.Manifest;

/// <summary>A plugin's icon (<c>icon</c> in plugin.yml), checked before the menus show it.</summary>
public static class PluginIcon
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF };

    /// <summary>Whether <paramref name="bytes"/> are a picture an icon may be: a PNG or a JPEG, at most <see cref="PluginManifest.MostIconBytes"/>.</summary>
    public static bool IsPicture(byte[] bytes) =>
        bytes.Length <= PluginManifest.MostIconBytes && (Starts(bytes, Png) || Starts(bytes, Jpeg));

    /// <summary>The icon's file in <paramref name="folder"/>, or null when it is outside the folder, missing, too large or no picture.</summary>
    public static string? File(string folder, string? icon)
    {
        if (icon == null || !PluginManifest.PicturePattern.IsMatch(icon)) { return null; }
        var root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(root, icon));
        if (!path.StartsWith(root, StringComparison.Ordinal) || !System.IO.File.Exists(path)) { return null; }
        if (new FileInfo(path).Length > PluginManifest.MostIconBytes) { return null; }
        var head = new byte[Png.Length];
        using (var s = System.IO.File.OpenRead(path)) { _ = s.Read(head, 0, head.Length); }
        return Starts(head, Png) || Starts(head, Jpeg) ? path : null;
    }

    private static bool Starts(byte[] bytes, byte[] magic) => bytes.Length >= magic.Length && magic.SequenceEqual(bytes.Take(magic.Length));
}
