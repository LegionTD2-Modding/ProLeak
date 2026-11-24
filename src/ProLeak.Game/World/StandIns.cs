using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using ProLeak.Core.World;
using ProLeak.Game.Recording;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.World;

/// <summary>
/// The other team's placed fighters stood on this client during a build phase (<see cref="StandInBook{TSync}"/>).
/// Each is sent to the game as the server sends a placed fighter: a unit sync of the placed
/// fighter's id, made from its wave fighter's first sync of the fight, on the build spot. The
/// game then hovers, selects, shows and deselects it as any unit of the other team. A stand-in goes
/// as the next fight begins. Nothing about a stand-in reaches the server: the messages the client
/// would send naming one are held back (<see cref="Sends"/>). Main thread.
/// </summary>
internal static class StandIns
{
    private static readonly StandInBook<ForceSyncUnitMessage> Book = new();
    private static readonly System.Reflection.PropertyInfo? Multiplayer = GameSurface.Property("local-server.multiplayer.z");
    private static readonly System.Reflection.FieldInfo? Processors = GameSurface.Field("world.stand-ins.processors");
    private static bool _fighting;

    /// <summary>A message the server sent, as the game read it: the other team's wave fighters are kept.</summary>
    public static void Received(GenericMessage m)
    {
        if (m is not ForceSyncUnitBatchMessage batch || batch.keyframesList == null || ClientApi.IsSpectator()) { return; }
        var me = ClientApi.GetLocalPlayer();
        foreach (var kf in batch.keyframesList)
        {
            if (kf.isNewUnit && kf.towerUnit >= 0 && PlayerApi.IsPlayerEnemy(me, kf.owner)) { Book.Fought(kf.unit, kf.towerUnit, kf); }
        }
    }

    /// <summary>Each frame in a game: a fight that begins takes the stand-ins away.</summary>
    public static void Tick()
    {
        var fighting = VisibilityApi.CachedIsBattlePhase;
        if (fighting && !_fighting)
        {
            foreach (var placed in Book.FightBegins()) { Hide(placed); }
        }
        _fighting = fighting;
    }

    /// <summary>A new game, or none: the client's units went with the last one.</summary>
    public static void Reset()
    {
        Book.Reset();
        _fighting = false;
    }

    /// <summary>
    /// Stands the placed fighter <paramref name="fighter"/> fought for, for <paramref name="owner"/>:
    /// its id, or -1 when this fight's syncs hold no such fighter of the other team, the client
    /// holds the placed fighter itself, or a fight is on.
    /// </summary>
    public static short Stand(short fighter, string owner)
    {
        if (VisibilityApi.CachedIsBattlePhase || Book.Stand(fighter, owner, Held) is not { } stood) { return GameWorld.NoUnit; }
        if (stood.Sync is { } sync)
        {
            var tick = Snapshot.CurrentTime;
            Deliver(new ForceSyncUnitBatchMessage(), BoardFeed.TowerOf(sync, stood.Placed, tick, Array.Empty<ushort>(), Array.Empty<ushort>(), isNew: true));
        }
        return stood.Placed;
    }

    /// <summary><paramref name="owner"/> lets go of a stand-in; it goes once no owner keeps it.</summary>
    public static void Release(short placed, string owner)
    {
        if (Book.Release(placed, owner)) { Hide(placed); }
    }

    /// <summary>Whether the client may send <paramref name="m"/>: false when it names a stand-in, which the server must not learn of.</summary>
    public static bool Sends(GenericMessage m) => !Book.StandsAny(m switch
    {
        SelectMessage s => new[] { s.unit },
        AbilityCommandMessage a => new[] { a.target }.Concat(a.units ?? Array.Empty<short>()),
        RequestSyncUnitMessage r => new[] { r.unit },
        CancelTrainMessage c => new[] { c.unit },
        UpgradeBatchMessage u => u.units ?? Array.Empty<short>(),
        QueueActionMessage q => new[] { q.sourceUnit },
        _ => Array.Empty<short>(),
    });

    // A unit the client shows: the fog never shows the other team's placed fighters, and a
    // stand-in taken away stays on its slot, hidden.
    private static bool Held(short unit)
    {
        if (!GameWorld.UnitSlot(unit)) { return false; }
        var p = Snapshot.UnitProperties[unit];
        return (p.UnitType.Get() ?? "").Length > 0 && (p.Flags.Get() & TargetFilter.Dead) == 0 && Snapshot.CachedActive[unit];
    }

    private static void Hide(short placed) =>
        Deliver(new ForceHideUnitMessage(), WireBytes.Encode(new ForceHideUnitMessage { tick = Snapshot.CurrentTime, unit = placed }));

    // The game reads the payload as it reads one from the server, past the network and its taps,
    // so neither the recorder nor a plugin's net.in handlers see it.
    private static void Deliver(GenericMessage kind, byte[] payload)
    {
        var client = Multiplayer?.GetValue(null) ?? throw new InvalidOperationException("the game has no network client on this version");
        if (Processors?.GetValue(client) is not Array processors || kind.Subject >= processors.Length)
        {
            throw new InvalidOperationException("the game has no message handlers on this version");
        }
        var handler = processors.GetValue(kind.Subject) as Delegate ?? throw new InvalidOperationException($"the game has no handler for {kind.GetType().Name}");
        handler.DynamicInvoke(Convert.ToUInt16(0), WireBytes.Reader(typeof(GenericMessage).Assembly, payload));
    }
}
