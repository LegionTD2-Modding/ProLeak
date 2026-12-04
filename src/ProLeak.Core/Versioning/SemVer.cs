using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProLeak.Core.Versioning;

public readonly struct SemVer : IComparable<SemVer>, IEquatable<SemVer>
{
    public SemVer(int major, int minor, int patch, string prerelease = "")
    {
        Major = major;
        Minor = minor;
        Patch = patch;
        Prerelease = prerelease;
    }

    public int Major { get; }
    public int Minor { get; }
    public int Patch { get; }
    public string Prerelease { get; }
    /// <summary>The release this version is or leads to: itself without its pre-release tag.</summary>
    public SemVer Release => new(Major, Minor, Patch);

    public static SemVer Parse(string text) =>
        TryParse(text, out var v) ? v : throw new FormatException($"not a version: '{text}'");

    public static bool TryParse(string? text, out SemVer version)
    {
        version = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        var core = text!.Trim();
        var pre = "";
        var dash = core.IndexOf('-');
        if (dash >= 0)
        {
            pre = core.Substring(dash + 1);
            core = core.Substring(0, dash);
            if (pre.Length == 0 || pre.Any(c => !(char.IsLetterOrDigit(c) || c == '.')))
            {
                return false;
            }
        }
        var parts = core.Split('.');
        if (parts.Length < 1 || parts.Length > 3)
        {
            return false;
        }
        var nums = new int[3];
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length == 0 || !parts[i].All(char.IsDigit) ||
                !int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out nums[i]))
            {
                return false;
            }
        }
        version = new SemVer(nums[0], nums[1], nums[2], pre);
        return true;
    }

    public int CompareTo(SemVer other)
    {
        var c = Major.CompareTo(other.Major);
        if (c != 0) { return c; }
        c = Minor.CompareTo(other.Minor);
        if (c != 0) { return c; }
        c = Patch.CompareTo(other.Patch);
        if (c != 0) { return c; }
        if (Prerelease.Length == 0) { return other.Prerelease.Length == 0 ? 0 : 1; }
        if (other.Prerelease.Length == 0) { return -1; }
        return string.CompareOrdinal(Prerelease, other.Prerelease);
    }

    public bool Equals(SemVer other) => CompareTo(other) == 0;
    public override bool Equals(object? obj) => obj is SemVer v && Equals(v);
    public override int GetHashCode() => (Major, Minor, Patch, Prerelease).GetHashCode();
    public static bool operator <(SemVer a, SemVer b) => a.CompareTo(b) < 0;
    public static bool operator >(SemVer a, SemVer b) => a.CompareTo(b) > 0;
    public static bool operator <=(SemVer a, SemVer b) => a.CompareTo(b) <= 0;
    public static bool operator >=(SemVer a, SemVer b) => a.CompareTo(b) >= 0;

    public override string ToString() =>
        Prerelease.Length == 0 ? $"{Major}.{Minor}.{Patch}" : $"{Major}.{Minor}.{Patch}-{Prerelease}";
}

/// <summary>Comparators joined by commas or spaces, all of which must hold.</summary>
public sealed class SemVerRange
{
    private readonly IReadOnlyList<(string Op, SemVer Version)> _terms;
    private readonly string _text;

    private SemVerRange(string text, IReadOnlyList<(string, SemVer)> terms)
    {
        _text = text;
        _terms = terms;
    }

    public static bool TryParse(string? text, out SemVerRange range)
    {
        range = null!;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        var raw = text!.Trim();
        if (raw.Contains(",,") || raw.StartsWith(",") || raw.EndsWith(","))
        {
            return false;
        }
        var terms = new List<(string, SemVer)>();
        foreach (var token in raw.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var op = new[] { ">=", "<=", "==", ">", "<", "=" }.FirstOrDefault(token.StartsWith) ?? "==";
            var rest = token.StartsWith(op) ? token.Substring(op.Length) : token;
            if (!SemVer.TryParse(rest, out var v))
            {
                return false;
            }
            terms.Add((op == "=" ? "==" : op, v));
        }
        range = new SemVerRange(raw, terms);
        return terms.Count > 0;
    }

    public bool Includes(SemVer v) => _terms.All(t => t.Op switch
    {
        ">=" => v >= t.Version,
        "<=" => v <= t.Version,
        ">" => v > t.Version,
        "<" => v < t.Version,
        _ => v.Equals(t.Version),
    });

    public override string ToString() => _text;
}
