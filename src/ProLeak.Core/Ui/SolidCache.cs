using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace ProLeak.Core.Ui;

/// <summary>
/// The solid copies of the game's pictures (<see cref="SolidAlpha"/>), made once and kept in a
/// folder across starts: each beside the SHA-256 of the game's picture it was made from and the
/// way it was made (<c>name.png.source</c>), so a game update that changes the picture, or a
/// ProLeak that makes it otherwise, has it made again.
/// </summary>
public sealed class SolidCache
{
    private readonly string _folder;
    private readonly Func<byte[], byte[]?> _make;

    /// <summary>The cache in <paramref name="folder"/>, which makes a copy with <paramref name="make"/> (null: it cannot).</summary>
    public SolidCache(string folder, Func<byte[], byte[]?> make)
    {
        _folder = folder;
        _make = make;
    }

    /// <summary>
    /// The solid copy of <paramref name="picture"/> (a path under the game's picture folder, as
    /// <see cref="HudPictures"/> takes it) whose bytes are <paramref name="source"/>: the one kept
    /// when it was made from these bytes, else made now and kept. Null when it cannot be made, or
    /// for a path that leaves the picture folder.
    /// </summary>
    public byte[]? Of(string picture, byte[] source)
    {
        var name = HudPictures.Path(picture).Substring("hud/img/".Length);
        if (name.Length == 0 || name.Split('/', '\\').Any(part => part.Length == 0 || part == "." || part == "..")) { return null; }
        var file = Path.Combine(_folder, name);
        var stamp = file + ".source";
        var sum = $"{SolidAlpha.Format} {Sum(source)}";
        try
        {
            if (File.Exists(file) && File.Exists(stamp) && File.ReadAllText(stamp).Trim() == sum) { return File.ReadAllBytes(file); }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // Unreadable: made again.
        }
        var made = _make(source);
        if (made == null) { return null; }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, made);
            File.WriteAllText(stamp, sum);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // Kept for this start only.
        }
        return made;
    }

    private static string Sum(byte[] bytes)
    {
        using var sha = SHA256.Create();
        return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)));
    }
}
