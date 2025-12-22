using System;
using System.Collections;
using System.Reflection;

namespace ProLeak.Game.Recording;

/// <summary>
/// Rewrites a recording's game server welcome for the player watching it: the local host's
/// address, and the watcher seated as a spectator, listed among the match's spectators so the
/// client's check that it belongs to the game passes. Game types are reached by reflection, as in
/// <see cref="WireBytes"/>.
/// </summary>
internal static class PlaybackWelcome
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public;
    private const string LocalHost = "127.0.0.1";

    /// <summary>
    /// <paramref name="port"/>: the local host's port. <paramref name="gameId"/>: the game's id for
    /// this watch (the client ignores a welcome for the game it joined last, and saves the server id
    /// as its game id, which must never name the recorded official game).
    /// </summary>
    public static void Apply(object welcome, string watcher, int? seat, ushort port)
    {
        var type = welcome.GetType();
        Set(type, welcome, "isSpectate", seat == null);
        Set(type, welcome, "hostname", LocalHost);
        Set(type, welcome, "tcpPort", Convert.ToUInt32(port));
        Set(type, welcome, "udpPort", Convert.ToUInt32(port));
        var match = Field(type, "matchInfo").GetValue(welcome) ?? throw new InvalidOperationException("the welcome has no match");
        if (Field(match.GetType(), "Spectators").GetValue(match) is IList spectators && !spectators.Contains(watcher)) { spectators.Add(watcher); }
        if (seat is not { } slot) { return; }
        if (Field(type, "slotIds").GetValue(welcome) is not string[] ids || slot < 0 || slot >= ids.Length)
        {
            throw new InvalidOperationException($"the welcome has no slot {seat}");
        }
        ids[slot] = watcher;
    }

    private static FieldInfo Field(Type type, string name) =>
        type.GetField(name, Fields) ?? throw new InvalidOperationException($"{type.Name} has no {name} on this game version");

    private static void Set(Type type, object target, string name, object value) => Field(type, name).SetValue(target, value);
}
