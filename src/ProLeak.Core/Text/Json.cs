using System;
using System.Collections;
using System.Globalization;
using System.Text;

namespace ProLeak.Core.Text;

/// <summary>Minimal JSON writer for plain values (no dependency on the game's Newtonsoft).</summary>
public static class Json
{
    public static string Write(object? value)
    {
        var sb = new StringBuilder();
        Append(sb, value);
        return sb.ToString();
    }

    private static void Append(StringBuilder sb, object? v)
    {
        switch (v)
        {
            case null:
                sb.Append("null");
                return;
            case bool b:
                sb.Append(b ? "true" : "false");
                return;
            case string s:
                AppendString(sb, s);
                return;
            case Enum e:
                AppendString(sb, e.ToString());
                return;
            case double d:
                AppendDouble(sb, d);
                return;
            case float f:
                AppendDouble(sb, f);
                return;
            case IFormattable n when v is sbyte || v is byte || v is short || v is ushort || v is int || v is uint || v is long || v is ulong || v is decimal:
                sb.Append(n.ToString(null, CultureInfo.InvariantCulture));
                return;
            case IDictionary dict:
                sb.Append('{');
                var first = true;
                foreach (DictionaryEntry kv in dict)
                {
                    if (!first) { sb.Append(','); }
                    first = false;
                    AppendString(sb, Convert.ToString(kv.Key, CultureInfo.InvariantCulture) ?? "");
                    sb.Append(':');
                    Append(sb, kv.Value);
                }
                sb.Append('}');
                return;
            case IEnumerable list:
                sb.Append('[');
                var firstItem = true;
                foreach (var item in list)
                {
                    if (!firstItem) { sb.Append(','); }
                    firstItem = false;
                    Append(sb, item);
                }
                sb.Append(']');
                return;
            default:
                AppendString(sb, v.ToString() ?? "");
                return;
        }
    }

    private static void AppendDouble(StringBuilder sb, double d)
    {
        if (double.IsNaN(d) || double.IsInfinity(d)) { sb.Append("null"); return; }
        sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Appends <paramref name="d"/> rounded to three decimals, trailing zeros dropped (null when
    /// not finite): a cheap form for many measures where a millimetre is precise enough.
    /// </summary>
    public static void AppendMillis(StringBuilder sb, double d)
    {
        if (double.IsNaN(d) || double.IsInfinity(d) || Math.Abs(d) >= 1e15) { AppendDouble(sb, d); return; }
        var n = Convert.ToInt64(Math.Round(d * 1000, MidpointRounding.AwayFromZero));
        if (n < 0) { sb.Append('-'); n = -n; }
        sb.Append(n / 1000);
        var fraction = n % 1000;
        if (fraction == 0) { return; }
        sb.Append('.');
        sb.Append(Convert.ToChar('0' + fraction / 100));
        fraction %= 100;
        if (fraction == 0) { return; }
        sb.Append(Convert.ToChar('0' + fraction / 10));
        fraction %= 10;
        if (fraction != 0) { sb.Append(Convert.ToChar('0' + fraction)); }
    }

    public static void AppendString(StringBuilder sb, string s)
    {
        sb.Append('"');
        foreach (var c in s)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20) { sb.Append("\\u").Append(Convert.ToInt32(c).ToString("x4", CultureInfo.InvariantCulture)); }
                    else { sb.Append(c); }
                    break;
            }
        }
        sb.Append('"');
    }
}
