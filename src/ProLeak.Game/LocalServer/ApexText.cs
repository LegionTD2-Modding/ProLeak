using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Game.LocalServer;

/// <summary>Lines the client localizes, as a server sends them: the string's id and its arguments.</summary>
internal static class ApexText
{
    public static string Of(string apexId, IReadOnlyList<string> args) =>
        ProLeak.Core.Text.Json.Write(new Dictionary<string, object?> { ["apexId"] = apexId, ["customStringDynamicOverrides"] = args.ToList<object?>() });

    /// <summary>
    /// The line under the ready count: the players still building (<c>ready_button_status</c>), or
    /// none once everyone is ready, as the client's own first count has it.
    /// </summary>
    public static string Ready(IReadOnlyList<string> waiting) =>
        waiting.Count == 0 ? "" : Of("ready_button_status", new[] { string.Join(", ", waiting) });
}
