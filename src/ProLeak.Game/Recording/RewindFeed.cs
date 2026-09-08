using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Net;
using ProLeak.Core.Recording;
using aag.Natives;
using UnitEvent = ProLeak.Core.Recording.UnitEvent;
using aag.Natives.Lib.Networking.Common;
using aag.Natives.Lib.Networking.Messages;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Recording;

/// <summary>One message of what playback sends: a recorded server record (by its index) or one playback adds.</summary>
internal sealed class FeedItem
{
    public FeedItem(int record, BoardMessage? board, string name)
    {
        Record = record;
        Board = board;
        Name = name;
    }

    /// <summary>The record's index, or -1 for a message playback adds.</summary>
    public int Record { get; }
    public BoardMessage? Board { get; }
    public string Name { get; }
}

/// <summary>
/// A recording read once for going back in it (<see cref="PlaybackRewind"/>): every message
/// playback sends, the recorded and the added ones in the order they go out; what each says of a
/// unit (made, synced, hidden); the latest tick each record holds; and which set state.
/// </summary>
internal sealed class RewindFeed
{
    private readonly IReadOnlyList<DemoRecord> _records;

    private RewindFeed(IReadOnlyList<DemoRecord> records, IReadOnlyList<FeedItem> items, long[] recordTicks, long[] messageTicks,
        IReadOnlyList<UnitEvent> units, IReadOnlyList<(int, string, long)> state, IReadOnlyList<(int, float)> rates, int endScreen)
    {
        _records = records;
        Items = items;
        RecordTicks = recordTicks;
        MessageTicks = messageTicks;
        Units = units;
        State = state;
        Rates = rates;
        EndScreen = endScreen;
    }

    public IReadOnlyList<FeedItem> Items { get; }
    public long[] RecordTicks { get; }
    public long[] MessageTicks { get; }
    public IReadOnlyList<UnitEvent> Units { get; }
    public IReadOnlyList<(int Message, string Key, long Tick)> State { get; }
    /// <summary>Each recorded rate of the game (RefreshPlaybackRateMessage): its record and the rate, in order.</summary>
    public IReadOnlyList<(int Record, float Rate)> Rates { get; }
    /// <summary>The record of the end screen (the game is over from there), or int.MaxValue.</summary>
    public int EndScreen { get; }

    /// <summary>What a keyframe jump to <paramref name="target"/> sends, cut back to <paramref name="first"/> (KeyframeJump).</summary>
    public JumpPlan Jump(long first, long target) =>
        KeyframeJump.Plan(Units, State, RecordTicks, MessageTicks, m => Items[m].Board?.Tick, m => Items[m].Record, first, target);

    /// <summary>
    /// Reads <paramref name="records"/> and the messages playback adds (<paramref name="added"/>,
    /// in tick order). <paramref name="sent"/>: whether a record is sent (a spectator is not sent
    /// what only its player was).
    /// </summary>
    public static RewindFeed Build(IReadOnlyList<DemoRecord> records, IReadOnlyList<BoardMessage> added, Func<DemoRecord, string> name,
        Func<byte, ushort, string> addedName, Func<int, string, bool> sent)
    {
        var types = RuntimeMessages.Build(_ => { }).ToDictionary(m => m.Name, m => m.Type, StringComparer.Ordinal);
        var items = new List<FeedItem>();
        var recordTicks = new long[records.Count];
        var messageTicks = new long[records.Count];
        var units = new List<UnitEvent>();
        var state = new List<(int, string, long)>();
        var rates = new List<(int, float)>();
        var endScreen = int.MaxValue;
        var next = 0;
        void Read(FeedItem item, byte[] payload, int record)
        {
            var at = items.Count;
            items.Add(item);
            var latest = long.MinValue;
            switch (item.Name)
            {
                case nameof(ForceSyncUnitBatchMessage):
                    var syncs = Decode<ForceSyncUnitBatchMessage>(payload);
                    latest = syncs.currentTick;
                    var list = syncs.keyframesList ?? new List<ForceSyncUnitMessage>();
                    for (var k = 0; k < list.Count; k++)
                    {
                        latest = Math.Max(latest, list[k].tick);
                        units.Add(new UnitEvent(at, k, list[k].unit, list[k].isNewUnit ? UnitEventKind.Created : UnitEventKind.Synced));
                    }
                    break;
                case nameof(RefreshPlaybackRateMessage):
                    if (record >= 0) { rates.Add((record, Decode<RefreshPlaybackRateMessage>(payload).playbackRate)); }
                    break;
                case nameof(ForceHideUnitMessage):
                    var hide = Decode<ForceHideUnitMessage>(payload);
                    latest = hide.tick;
                    units.Add(new UnitEvent(at, 0, hide.unit, UnitEventKind.Hidden));
                    break;
                case nameof(UnitKeyframesBatchMessage):
                    var keys = Decode<UnitKeyframesBatchMessage>(payload).keyframesList ?? new List<UnitKeyframeMessage>();
                    for (var k = 0; k < keys.Count; k++)
                    {
                        latest = Math.Max(latest, keys[k].tick);
                        // Each buff's stacks are a keyframe of their own: kept apart by the buff.
                        var of = keys[k].keyframeType == UnitEvent.BuffStacksKeyframe && keys[k].value is ushort[] { Length: > 0 } stacked ? stacked[0] : 0;
                        units.Add(new UnitEvent(at, k, keys[k].unit, UnitEventKind.Keyframe, keys[k].keyframeType, of));
                    }
                    break;
                default:
                    var isState = PlaybackRewind.IsState(item.Name);
                    if (!types.TryGetValue(item.Name, out var type) || (!isState && PublicFields.Of(type, "tick")?.FieldType != typeof(long))) { break; }
                    var message = WireBytes.Decode(type, payload);
                    var tick = PublicFields.Value(message, "tick") is long t ? t : long.MinValue;
                    // A state message is sent again on its own: its tick does not hold the window back.
                    if (PlaybackRewind.StateKey(item.Name, f => PublicFields.Value(message, f)) is { } key) { state.Add((at, key, tick)); }
                    else { latest = tick; }
                    break;
            }
            if (record >= 0) { messageTicks[record] = latest; }
        }
        for (var i = 0; i < records.Count; i++)
        {
            var r = records[i];
            recordTicks[i] = r.Tick;
            messageTicks[i] = long.MinValue;
            if (r.Kind != DemoKind.Server || r.Payload == null) { continue; }
            var n = name(r);
            if (n == nameof(PostGameStatsMessage)) { endScreen = Math.Min(endScreen, i); }
            if (!sent(i, n)) { continue; }
            // What playback adds before this record goes out first, as it does in playback.
            while (next < added.Count && added[next].Tick < r.Tick)
            {
                Read(new FeedItem(-1, added[next], addedName(added[next].Tag, added[next].Subject)), added[next].Payload, -1);
                next++;
            }
            Read(new FeedItem(i, null, n), r.Payload, i);
        }
        for (; next < added.Count; next++) { Read(new FeedItem(-1, added[next], addedName(added[next].Tag, added[next].Subject)), added[next].Payload, -1); }
        return new RewindFeed(records, items, recordTicks, messageTicks, units, state, rates, endScreen);
    }

    /// <summary>A message's bytes as recorded or added.</summary>
    public byte[] Payload(FeedItem item) => item.Board?.Payload ?? _records[item.Record].Payload ?? Array.Empty<byte>();

    public (byte Tag, ushort Subject) Address(FeedItem item) =>
        item.Board is { } b ? (b.Tag, b.Subject) : (_records[item.Record].Tag, _records[item.Record].Subject);

    /// <summary>A unit's sync sent again: new (its creation, so the client makes its model again) or a sync of a unit it has.</summary>
    public byte[] Resync(UnitEvent e)
    {
        var kf = (Decode<ForceSyncUnitBatchMessage>(Payload(Items[e.Message])).keyframesList ?? new List<ForceSyncUnitMessage>())[e.Index];
        return BoardFeed.Batch(kf.tick, w => BoardFeed.WriteUnit(w, kf, BoardFeed.UnitWrite.Of(kf, e.Kind == UnitEventKind.Created)));
    }

    /// <summary>Keyframes sent again, in batches as the game's server sends them (their count, each keyframe, the batch number).</summary>
    public IEnumerable<byte[]> Keyframes(IEnumerable<UnitEvent> keyframes)
    {
        var decoded = new Dictionary<int, IList<UnitKeyframeMessage>>();
        var chosen = new List<UnitKeyframeMessage>();
        foreach (var e in keyframes)
        {
            if (!decoded.TryGetValue(e.Message, out var list))
            {
                decoded[e.Message] = list = Decode<UnitKeyframesBatchMessage>(Payload(Items[e.Message])).keyframesList ?? new List<UnitKeyframeMessage>();
            }
            chosen.Add(list[e.Index]);
        }
        for (var start = 0; start < chosen.Count; start += KeyframesPerBatch)
        {
            var batch = chosen.Skip(start).Take(KeyframesPerBatch).ToList();
            yield return WireBytes.Write(typeof(UnitKeyframesBatchMessage).Assembly, o =>
            {
                var w = o as INetworkWriter ?? throw new InvalidOperationException("the game's writer is no network writer");
                w.Write(batch.Count);
                foreach (var kf in batch) { w.Write(kf); }
                w.Write(0);                                   // batch number: the client reads none
            });
        }
    }

    private const int KeyframesPerBatch = 200;

    private static T Decode<T>(byte[] payload) where T : class =>
        WireBytes.Decode(typeof(T), payload) as T ?? throw new InvalidOperationException($"{typeof(T).Name} could not be read");
}
