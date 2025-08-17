using Assets.Api;
using HarmonyLib;
using aag.Natives;
using ProLeak.Core.Gating;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;

namespace ProLeak.Game.Gating;

/// <summary>Feeds the game's connection signals into the state machine the gate reads.</summary>
internal sealed class ConnectionTracker
{
    // Multiplayer is internal to the game assembly; the game's Mono enforces that, so reach it by reflection.
    private static readonly System.Type? MultiplayerType = AccessTools.TypeByName("Assets.Services.Multiplayer");
    private static readonly System.Reflection.PropertyInfo? Instance =
        MultiplayerType == null ? null : AccessTools.Property(MultiplayerType, "Z");

    private object? _attached;

    public ConnectionStateMachine Machine { get; } = new();

    /// <summary>Main thread, each frame: attach to a new Multiplayer instance once.</summary>
    public void Poll()
    {
        var mp = Instance?.GetValue(null);
        if (mp == null || ReferenceEquals(mp, _attached)) { return; }
        _attached = mp;
        Subscribe(mp, "OnDisconnectedFromServer", Machine.OnDisconnected);
        Subscribe(mp, "OnConnectionEstablished", Machine.OnConnectionEstablished);
    }

    private static void Subscribe(object target, string eventName, SimpleEvent handler) =>
        AccessTools.TypeByName("Assets.Services.Multiplayer")!.GetEvent(eventName)!.AddEventHandler(target, handler);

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
