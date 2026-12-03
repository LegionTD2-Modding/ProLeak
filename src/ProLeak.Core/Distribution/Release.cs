using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Text;
using ProLeak.Core.Versioning;

namespace ProLeak.Core.Distribution;

/// <summary>A GitHub release, read from the <c>releases/latest</c> API answer.</summary>
public sealed class Release
{
    private readonly IReadOnlyDictionary<string, string> _assets;

    public Release(string tag, SemVer version, string zipballUrl, string htmlUrl, string body,
        IReadOnlyDictionary<string, string> assets)
    {
        Tag = tag;
        Version = version;
        ZipballUrl = zipballUrl;
        HtmlUrl = htmlUrl;
        Body = body;
        _assets = assets;
    }

    public string Tag { get; }
    public SemVer Version { get; }
    public string ZipballUrl { get; }
    public string HtmlUrl { get; }
    public string Body { get; }

    /// <summary>The download URL of the asset named <paramref name="name"/>, or null.</summary>
    public string? Asset(string name) => _assets.TryGetValue(name, out var url) ? url : null;

    /// <summary>The <c>tag_name</c> of a <c>releases/latest</c> answer, or null when it has none.</summary>
    public static string? TagOf(string json)
    {
        try
        {
            return JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> obj ? JsonTree.Str(obj, "tag_name") : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// The release, or the reason it is refused: a tag other than <c>v</c> and a version, or a
    /// download URL that is not https (<c>file://</c> is accepted when <paramref name="allowFile"/>).
    /// </summary>
    public static (Release? Release, string? Error) Parse(string json, bool allowFile)
    {
        object? root;
        try
        {
            root = JsonTree.Parse(json);
        }
        catch (ArgumentException e)
        {
            return (null, "release: " + e.Message);
        }
        if (root is not IReadOnlyDictionary<string, object?> obj) { return (null, "release: expected a JSON object"); }
        var tag = JsonTree.Str(obj, "tag_name") ?? "";
        if (!tag.StartsWith("v", StringComparison.Ordinal) || !SemVer.TryParse(tag.Substring(1), out var version))
        {
            return (null, $"release tag '{tag}' is not v<version>");
        }
        var zip = JsonTree.Str(obj, "zipball_url") ?? "";
        var assets = new Dictionary<string, string>(StringComparer.Ordinal);
        if (obj.TryGetValue("assets", out var raw) && raw is IReadOnlyList<object?> list)
        {
            foreach (var a in list.OfType<IReadOnlyDictionary<string, object?>>())
            {
                var name = JsonTree.Str(a, "name");
                var url = JsonTree.Str(a, "browser_download_url");
                if (name == null || url == null) { continue; }
                if (!Formats.AllowedUrl(url, allowFile)) { return (null, $"release {tag}: asset {name} is not an https download"); }
                assets[name] = url;
            }
        }
        if (!Formats.AllowedUrl(zip, allowFile)) { return (null, $"release {tag}: source archive is not an https download"); }
        return (new Release(tag, version, zip, JsonTree.Str(obj, "html_url") ?? "", JsonTree.Str(obj, "body") ?? "", assets), null);
    }
}
