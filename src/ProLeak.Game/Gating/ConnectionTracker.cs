using Assets.Api;
using Assets.Services;
using ProLeak.Core.Gating;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;

namespace ProLeak.Game.Gating;

/// <summary>Feeds the game's connection signals into the state machine the gate reads.</summary>
internal sealed class ConnectionTracker
{
    private Multiplayer? _attached;

    public ConnectionStateMachine Machine { get; } = new();

    /// <summary>Main thread, each frame: attach to a new Multiplayer instance once.</summary>
    public void Poll()
    {
        var mp = Multiplayer.Z;
        if (mp == null || ReferenceEquals(mp, _attached)) { return; }
        _attached = mp;
        mp.OnDisconnectedFromServer += Machine.OnDisconnected;
        mp.OnConnectionEstablished += Machine.OnConnectionEstablished;
    }

    public void OnMessage(GenericMessage m)
    {
        switch (m)
        {
            case GameServerReadyMessage:
                Machine.OnGameServerReady();
                break;
            case GameServerWelcomeMessage w:
                Machine.OnWelcome(w.matchInfo?.QueueType.ToString() ?? "None", ConfigApi.EnableDirectConnection, w.buildId);
                break;
        }
    }
}
