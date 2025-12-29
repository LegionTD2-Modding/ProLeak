using System;
using Assets.Api;
using aag.Natives;
using ProLeak.Core.Gating;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;

namespace ProLeak.Game.Gating;

/// <summary>Feeds the game's connection signals into the state machine the gate reads.</summary>
internal sealed class ConnectionTracker
{
    private object? _attached;

    public ConnectionStateMachine Machine { get; } = new();

    /// <summary>The game connection ended.</summary>
    public event System.Action? Disconnected;

    /// <summary>
    /// Called with the game's Multiplayer instance from the receive hook. Taking it from the
    /// game's own call (rather than reading Multiplayer.Z) never runs game initialisers early.
    /// </summary>
    public void Attach(object multiplayer)
    {
        if (ReferenceEquals(multiplayer, _attached)) { return; }
        _attached = multiplayer;
        Subscribe(multiplayer, "core.multiplayer.disconnected", () =>
        {
            Machine.OnDisconnected();
            Disconnected?.Invoke();
        });
        Subscribe(multiplayer, "core.multiplayer.connected", Machine.OnConnectionEstablished);
    }

    private static void Subscribe(object target, string id, SimpleEvent handler) =>
        (ProLeak.Core.Drift.Surface.Event(target.GetType(), id)
            ?? throw new InvalidOperationException($"the game's connection has no {ProLeak.Core.Drift.Surface.Entry(id).Member}"))
        .AddEventHandler(target, handler);

    public void OnMessage(GenericMessage m)
    {
        switch (m)
        {
            case GameServerReadyMessage:
                Machine.OnGameServerReady();
                break;
            case GameServerWelcomeMessage w:
                Machine.OnWelcome(w.matchInfo?.QueueType.ToString() ?? "None",
                    ConfigApi.EnableDirectConnection || LocalServer.LocalHost.ServesTheClient(), w.buildId);
                break;
        }
    }
}
