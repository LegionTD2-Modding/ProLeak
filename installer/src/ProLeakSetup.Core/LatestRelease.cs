using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace ProLeakSetup.Core;

/// <summary>
/// ProLeak's latest release on GitHub, as the installer reads it when it runs: its tag from the
/// <c>releases/latest</c> answer, and the sum of its zip from its <c>SHA256SUMS</c>.
/// </summary>
public static class LatestRelease
{
    public const string Repo = "LegionTD2-Modding/ProLeak";
    public const string Api = "https://api.github.com/repos/" + Repo + "/releases/latest";

    private static readonly Regex TagName = new("\"tag_name\"\\s*:\\s*\"(v[0-9]+\\.[0-9]+\\.[0-9]+)\"", RegexOptions.CultureInvariant);
    private static readonly Regex SumLine = new("^([0-9a-f]{64})  (.+)$", RegexOptions.CultureInvariant);

    /// <summary>Where a file of the release at <paramref name="tag"/> is downloaded from.</summary>
    public static string Download(string tag, string file) => $"https://github.com/{Repo}/releases/download/{tag}/{file}";

    /// <summary>The release's tag (vX.Y.Z), or null when the answer names none.</summary>
    public static string? Tag(string json) => TagName.Match(json) is { Success: true } m ? m.Groups[1].Value : null;

    /// <summary>The SHA-256 sum <paramref name="sums"/> gives <paramref name="file"/>, or null.</summary>
    public static string? Sum(string sums, string file) =>
        sums.Split('\n').Select(l => SumLine.Match(l.TrimEnd('\r'))).FirstOrDefault(m => m.Success && m.Groups[2].Value == file)?.Groups[1].Value;

    /// <summary>Whether <paramref name="latest"/> (X.Y.Z) is newer than <paramref name="carried"/>.</summary>
    public static bool Newer(string latest, string carried) =>
        Version.TryParse(latest, out var l) && Version.TryParse(carried, out var c) && l > c;
}
