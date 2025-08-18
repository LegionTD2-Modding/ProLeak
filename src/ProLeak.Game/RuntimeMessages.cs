using System.Collections.Generic;
using ProLeak.Core.Net;
using aag.Natives.Lib.Networking.Common;

namespace ProLeak.Game;

internal static class RuntimeMessages
{
    /// <summary>
    /// Message classes of the running game with their tag and subject, from the table built
    /// with refs/. Runs no game code: message constructors read game state not ready at startup.
    /// </summary>
    public static IReadOnlyList<MessageInfo> Build(System.Action<string> warn)
    {
        var table = MessageTable.Embedded();
        var list = new List<MessageInfo>();
        var missing = 0;
        foreach (var t in typeof(GenericMessage).Assembly.GetTypes())
        {
            if (!MessageSchema.IsMessage(t)) { continue; }
            if (table.TryGetValue(t.FullName!, out var row)) { list.Add(new MessageInfo(t, row.Tag, row.Subject)); }
            else { missing++; }
        }
        if (missing > 0) { warn($"{missing} message class(es) are not in this build's message table and have no events"); }
        return list;
    }
}
