using System;
using System.Collections;
using System.Reflection;
using ProLeak.Core.Drift;

namespace ProLeak.Game.Recording;

/// <summary>
/// Rewrites a recording's game server welcome for the player watching it: the local host's
/// address, and the watcher seated as a spectator, listed among the match's spectators so the
/// client's check that it belongs to the game passes. Game types are reached by reflection, as in
/// <see cref="WireBytes"/>.
/// </summary>
internal static class PlaybackWelcome
{
    private const string LocalHost = "127.0.0.1";

    /// <summary>
    /// <paramref name="port"/>: the local host's port. <paramref name="gameId"/>: the game's id for
    /// this watch (the client ignores a welcome for the game it joined last, and saves the server id
    /// as its game id, which must never name the recorded official game).
    /// </summary>
    public static void Apply(object welcome, string watcher, int? seat, ushort port, string gameId)
    {
        var type = welcome.GetType();
        Set(type, welcome, "playback.welcome.game-id", gameId);
        Set(type, welcome, "playback.welcome.server-id", gameId);
        Set(type, welcome, "playback.welcome.spectate", seat == null);
        Set(type, welcome, "playback.welcome.hostname", LocalHost);
        Set(type, welcome, "playback.welcome.tcp-port", Convert.ToUInt32(port));
        Set(type, welcome, "playback.welcome.udp-port", Convert.ToUInt32(port));
        var match = Field(type, "playback.welcome.match").GetValue(welcome) ?? throw new InvalidOperationException("the welcome has no match");
        if (Field(match.GetType(), "playback.match.spectators").GetValue(match) is IList spectators && !spectators.Contains(watcher)) { spectators.Add(watcher); }
        if (seat is not { } slot) { return; }
        if (Field(type, "playback.welcome.slot-ids").GetValue(welcome) is not string[] ids || slot < 0 || slot >= ids.Length)
        {
            throw new InvalidOperationException($"the welcome has no slot {seat}");
        }
        ids[slot] = watcher;
    }

    private static FieldInfo Field(Type type, string id) =>
        Surface.Field(type, id) ?? throw new InvalidOperationException($"{type.Name} has no {Surface.Entry(id).Member} on this game version");

    private static void Set(Type type, object target, string id, object value) => Field(type, id).SetValue(target, value);
}
