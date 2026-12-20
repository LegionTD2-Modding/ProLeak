using System;

namespace ProLeak.Core.Net;

/// <summary>What became of a message given to <see cref="IRelayTransport.Send"/>.</summary>
public enum RelaySend
{
    /// <summary>It is on its way, after every earlier one.</summary>
    Sent,

    /// <summary>Too much is on its way already: it was not taken, and can be sent again later.</summary>
    Full,

    /// <summary>There is no connection to the player any more.</summary>
    Broken,
}

/// <summary>
/// Reliable, ordered messages between players by Steam id, as a <see cref="LobbyRelay"/> uses
/// them. Main thread.
/// </summary>
public interface IRelayTransport : IDisposable
{
    /// <summary>Whether a player may open a session with this one.</summary>
    Func<ulong, bool> Accepts { get; set; }

    /// <summary>The session with a player failed (they vanished, or cannot be reached).</summary>
    event Action<ulong>? Failed;

    RelaySend Send(ulong peer, byte[] bytes);

    /// <summary>Ends the session with a player. What is still on its way to them may be lost.</summary>
    void Close(ulong peer);

    /// <summary>Hands over every message that came, in order: its sender, the bytes and how many count.</summary>
    void Receive(Action<ulong, byte[], int> each);
}
