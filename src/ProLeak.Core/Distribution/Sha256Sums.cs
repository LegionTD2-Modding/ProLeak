using System;
using System.Security.Cryptography;
using System.Text;

namespace ProLeak.Core.Distribution;

/// <summary>Checks a file against a <c>sha256sum</c> listing.</summary>
public static class Sha256Sums
{
    /// <summary>True when the listing has a line for <paramref name="fileName"/> whose hash is that of <paramref name="data"/>.</summary>
    public static bool Matches(string sums, string fileName, byte[] data)
    {
        var actual = Hex(data);
        foreach (var raw in sums.Split('\n'))
        {
            var line = raw.Trim();
            var space = line.IndexOf(' ');
            if (space <= 0) { continue; }
            var name = line.Substring(space).TrimStart(' ', '*');
            if (name == fileName) { return string.Equals(line.Substring(0, space), actual, StringComparison.OrdinalIgnoreCase); }
        }
        return false;
    }

    /// <summary>The SHA-256 of <paramref name="data"/> as 64 lowercase hex digits.</summary>
    public static string Hex(byte[] data)
    {
        using var sha = SHA256.Create();
        var sb = new StringBuilder();
        foreach (var b in sha.ComputeHash(data)) { sb.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)); }
        return sb.ToString();
    }
}
