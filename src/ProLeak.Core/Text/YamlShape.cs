namespace ProLeak.Core.Text;

/// <summary>
/// Bounds YAML text before YamlDotNet sees it: its scanner recurses per flow level, so deep
/// <c>[[[...</c> nesting overflows the stack and ends the process. Counts flow brackets outside
/// quoted scalars and comments; a quote only opens a scalar where one may start.
/// </summary>
public static class YamlShape
{
    public const int MaxDepth = 64;

    /// <summary>Null when <paramref name="yaml"/> is within the limits, else the reason.</summary>
    public static string? Check(string yaml, int maxChars, int maxDepth = MaxDepth)
    {
        if (yaml.Length > maxChars) { return $"larger than {maxChars} characters"; }
        var depth = 0;
        var i = 0;
        while (i < yaml.Length)
        {
            var c = yaml[i];
            if (c == '#' && (i == 0 || char.IsWhiteSpace(yaml[i - 1])))
            {
                while (i < yaml.Length && yaml[i] != '\n') { i++; }
                continue;
            }
            if ((c == '\'' || c == '"') && StartsScalar(yaml, i))
            {
                i = SkipQuoted(yaml, i);
                continue;
            }
            if (c == '[' || c == '{')
            {
                depth++;
                if (depth > maxDepth) { return $"nested deeper than {maxDepth} levels"; }
            }
            else if ((c == ']' || c == '}') && depth > 0)
            {
                depth--;
            }
            i++;
        }
        return null;
    }

    // A scalar starts at the beginning of a line or after an indicator and spaces.
    private static bool StartsScalar(string s, int i)
    {
        var j = i - 1;
        while (j >= 0 && (s[j] == ' ' || s[j] == '\t')) { j--; }
        return j < 0 || s[j] == '\n' || s[j] == '\r' || ":-[{,?".IndexOf(s[j]) >= 0;
    }

    private static int SkipQuoted(string s, int i)
    {
        var quote = s[i];
        i++;
        while (i < s.Length)
        {
            if (quote == '"' && s[i] == '\\') { i += 2; continue; }
            if (s[i] == quote)
            {
                if (quote == '\'' && i + 1 < s.Length && s[i + 1] == '\'') { i += 2; continue; }
                return i + 1;
            }
            i++;
        }
        return i;
    }
}
