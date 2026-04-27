namespace ProLeak.Core.Distribution;

/// <summary>Where ProLeak lives on the web: the pages the About tab opens, and nothing else.</summary>
public static class ProjectLinks
{
    public const string Repo = "LegionTD2-Modding/ProLeak";
    public const string Site = "https://proleak.kidev.org/";
    public const string Kofi = "https://ko-fi.com/I0H3297ZTK";

    /// <summary>The address of the link named <paramref name="name"/> (github, website, kofi), or null.</summary>
    public static string? Url(string? name) => name switch
    {
        "github" => "https://github.com/" + Repo,
        "website" => Site,
        "kofi" => Kofi,
        _ => null,
    };
}
