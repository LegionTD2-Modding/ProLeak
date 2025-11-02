using System.Globalization;
using System.IO;
using YamlDotNet.RepresentationModel;

namespace ProLeak.Core.Config;

/// <summary>Writes the YAML files people also edit by hand.</summary>
internal static class YamlText
{
    /// <summary>
    /// The document without YAML's end marker (<c>...</c>): a key someone appends after the marker
    /// would land in a second document, which is never read.
    /// </summary>
    public static string Write(YamlMappingNode root)
    {
        using var w = new StringWriter(CultureInfo.InvariantCulture);
        new YamlStream(new YamlDocument(root)).Save(w, assignAnchors: false);
        var text = w.ToString().Replace("\r\n", "\n");
        if (text.EndsWith("...\n", System.StringComparison.Ordinal)) { text = text.Substring(0, text.Length - 4); }
        return text;
    }
}
