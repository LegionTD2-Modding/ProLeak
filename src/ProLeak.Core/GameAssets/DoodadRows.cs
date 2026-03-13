using System.Globalization;
using System.Text;
using ProLeak.Core.Text;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// A doodad's row as <c>assets.doodads()</c> reads it, written straight into the list: a map holds
/// some 2500 doodads, and listing them all has to fit a handler's time budget. Places, turns and
/// sizes are kept to three decimals.
/// </summary>
public static class DoodadRows
{
    public static void Append(StringBuilder sb, string path, double x, double y, double z, double turn, double scale, bool visible,
        string effect, int children, string? like)
    {
        sb.Append("{\"path\":");
        Json.AppendString(sb, path);
        sb.Append(",\"x\":");
        Json.AppendMillis(sb, x);
        sb.Append(",\"y\":");
        Json.AppendMillis(sb, y);
        sb.Append(",\"z\":");
        Json.AppendMillis(sb, z);
        sb.Append(",\"turn\":");
        Json.AppendMillis(sb, turn);
        sb.Append(",\"scale\":");
        Json.AppendMillis(sb, scale);
        sb.Append(",\"visible\":").Append(visible ? "true" : "false");
        sb.Append(",\"effect\":");
        Json.AppendString(sb, effect);
        sb.Append(",\"children\":").Append(children.ToString(CultureInfo.InvariantCulture));
        if (like != null)
        {
            sb.Append(",\"like\":");
            Json.AppendString(sb, like);
        }
        sb.Append('}');
    }
}
