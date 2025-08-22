using System;

namespace ProLeak.Core.Ui;

public static class GatewayInjector
{
    /// <summary>Inserts the tag before the last &lt;/body&gt;; null when the page has none.</summary>
    public static string? Inject(string html, string scriptTag)
    {
        var at = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        return at < 0 ? null : html.Insert(at, scriptTag + "\n");
    }
}
