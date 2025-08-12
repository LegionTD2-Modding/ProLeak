using System.Collections.Generic;
using System.Runtime.Serialization;
using ProLeak.Core.Net;
using aag.Natives.Lib.Networking.Common;

namespace ProLeak.Game;

internal static class RuntimeMessages
{
    /// <summary>Message classes of the running game with their tag and subject (constant getters).</summary>
    public static IReadOnlyList<MessageInfo> Build(System.Action<string> warn)
    {
        var list = new List<MessageInfo>();
        foreach (var t in typeof(GenericMessage).Assembly.GetTypes())
        {
            if (!MessageSchema.IsMessage(t)) { continue; }
            try
            {
                // SimpleNetworkMessage keeps tag and subject in fields set by its constructor,
                // so construct normally; fall back to an uninitialised object for the rest.
                var m = t.GetConstructor(System.Type.EmptyTypes) != null
                    ? (GenericMessage)System.Activator.CreateInstance(t)
                    : (GenericMessage)FormatterServices.GetUninitializedObject(t);
                list.Add(new MessageInfo(t, m.Tag, m.Subject));
            }
            catch (System.Exception e)
            {
                warn($"skipping message {t.Name}: {e.Message}");
            }
        }
        return list;
    }
}
