using System.Collections.Generic;
using ProLeak.Core.Logging;

namespace ProLeak.Core.Ui;

/// <summary>
/// The message that swaps Ctrl's part in the HUD's tooltips: they show their extended text, and
/// their short text while Ctrl is held (ui/tooltips.js).
/// </summary>
public static class DetailedTooltips
{
    public const string Op = "tooltip.detailed";

    public static string Message(bool on) => ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
    {
        ["op"] = Op, ["id"] = LogHub.CoreSource + "/tooltip", ["on"] = on,
    });
}
