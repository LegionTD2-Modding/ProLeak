using System;
using ProLeak.Core.Drift;

namespace ProLeak.Game.Recording;

/// <summary>
/// The recorded messages that assign the client its player (<c>MapMessage</c>,
/// <c>ForceSetPlayerIdMessage</c>) name the recorded player; played back they name the spectator
/// player instead, so the client shows the spectator's view.
/// </summary>
internal static class PlaybackSeat
{
    /// <summary>The player the game seats a spectator as (its loading screen assumes slot 13).</summary>
    public const ushort Spectator = 13;

    private static readonly (string Type, string Id)[] Assigning =
    {
        ("aag.Natives.Lib.Networking.Messages.MapMessage", "playback.map.player"),
        ("aag.Natives.Lib.Networking.Messages.ForceSetPlayerIdMessage", "playback.force-player.player"),
    };

    /// <summary><paramref name="payload"/> of a <paramref name="messageType"/> that assigns the player, with the spectator as the player.</summary>
    public static byte[] Apply(Type messageType, byte[] payload, int? seat)
    {
        var id = Array.Find(Assigning, a => a.Type == messageType.FullName).Id
            ?? throw new ArgumentException($"{messageType.Name} does not assign a player", nameof(messageType));
        var message = WireBytes.Decode(messageType, payload);
        var field = Surface.Field(messageType, id) ?? throw new InvalidOperationException($"{messageType.Name} has no player on this game version");
        field.SetValue(message, seat is { } s ? Convert.ToUInt16(s) : Spectator);
        return WireBytes.Encode(message);
    }
}
