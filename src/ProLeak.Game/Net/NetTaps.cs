using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Api;
using Assets.Services;
using HarmonyLib;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.Hooks;
using ProLeak.Core.Net;
using ProLeak.Game.Gating;
using ProLeak.Python;
using aag.Natives.Lib.Networking.Common;

namespace ProLeak.Game.Net;

internal sealed class NetInCancelled : Exception
{
    public static readonly NetInCancelled Instance = new();
}

internal static class NetTaps
{
    private static ProLeakRuntime _rt = null!;
    private static EventBus _bus = null!;
    private static ConnectionTracker _tracker = null!;
    private static readonly Dictionary<Type, EventSpec> InSpecs = new();
    private static readonly Dictionary<Type, EventSpec> OutSpecs = new();
    private static readonly Dictionary<(byte, ushort), HashSet<Type>> Expected = new();
    private static readonly Dictionary<Type, List<CuratedMapping>> CuratedIn = new();
    private static readonly Dictionary<Type, List<CuratedMapping>> CuratedOut = new();

    private sealed class Receive
    {
        public bool Active;
        public HashSet<Type>? Expected;
        public bool Dispatched;
        public bool Cancelled;
        public ObjectPayload? Payload;
        public readonly List<(string Event, IEventPayload Payload)> Posts = new();
        public long NetTicks;

        public void Reset(HashSet<Type>? expected)
        {
            Active = true;
            Expected = expected;
            Dispatched = false;
            Cancelled = false;
            Payload = null;
            Posts.Clear();
            NetTicks = 0;
        }
    }

    private sealed class SendState
    {
        public SendState(List<(string, IEventPayload)> posts, long netTicks)
        {
            Posts = posts;
            NetTicks = netTicks;
        }

        public List<(string Event, IEventPayload Payload)> Posts { get; }
        public long NetTicks { get; }
    }

    [ThreadStatic] private static Receive? _current;

    public static void Install(Harmony harmony, ProLeakRuntime rt, IReadOnlyList<MessageInfo> messages,
        ConnectionTracker tracker, IReadOnlyCollection<HookTarget> unresolved)
    {
        _rt = rt;
        _bus = rt.Bus;
        _tracker = tracker;
        var byName = messages.ToDictionary(m => m.Name);
        foreach (var m in messages)
        {
            if (rt.Registry.TryGet(MessageSchema.InName(m.Type), out var inSpec))
            {
                InSpecs[m.Type] = inSpec;
                if (!Expected.TryGetValue((m.Tag, m.Subject), out var set)) { Expected[(m.Tag, m.Subject)] = set = new HashSet<Type>(); }
                set.Add(m.Type);
            }
            if (rt.Registry.TryGet(MessageSchema.OutName(m.Type), out var outSpec)) { OutSpecs[m.Type] = outSpec; }
        }
        foreach (var map in ChatSpecs.Mappings)
        {
            if (!byName.TryGetValue(map.MessageName, out var m)) { continue; }
            var target = map.Event == "chat.received" ? CuratedIn : CuratedOut;
            if (!target.TryGetValue(m.Type, out var list)) { target[m.Type] = list = new List<CuratedMapping>(); }
            list.Add(map);
        }

        if (unresolved.All(h => h.Id != "net.receive"))
        {
            harmony.Patch(AccessTools.Method(typeof(Multiplayer), "ReceiveData"),
                prefix: Hm(nameof(ReceivePrefix)), finalizer: Hm(nameof(ReceiveFinalizer)));
            foreach (var m in messages)
            {
                var deserialize = m.Type.GetMethod("DeserializePayload", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (deserialize != null) { harmony.Patch(deserialize, postfix: Hm(nameof(DeserializePostfix))); }
            }
            var sig = new[] { typeof(ushort), typeof(INetworkReader) };
            foreach (var t in typeof(Multiplayer).Assembly.GetTypes())
            {
                foreach (var method in t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (method.ReturnType != typeof(void) || method.IsAbstract || method.ContainsGenericParameters) { continue; }
                    if (!method.GetParameters().Select(p => p.ParameterType).SequenceEqual(sig)) { continue; }
                    harmony.Patch(method, finalizer: Hm(nameof(HandlerFinalizer)));
                }
            }
        }
        if (unresolved.All(h => h.Id != "net.send"))
        {
            harmony.Patch(AccessTools.Method(typeof(NetworkApi), "SendMessage"),
                prefix: Hm(nameof(SendPrefix)), postfix: Hm(nameof(SendPostfix)));
        }
    }

    private static HarmonyMethod Hm(string name) => new(typeof(NetTaps).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));

    private static long NetTicks()
    {
        try { return NetworkTimeApi.Now.Ticks; }
        catch (Exception) { return 0; }
    }

    private static bool CuratedActive(List<CuratedMapping>? maps) =>
        maps != null && maps.Any(m => _bus.HasHandlers(m.Event, Phase.Pre) || _bus.HasHandlers(m.Event, Phase.Post));

    // ---- incoming --------------------------------------------------------

    private static void ReceivePrefix(byte tag, ushort subject)
    {
        if (tag != MessageSchema.ServerToClientTag && tag != MessageSchema.HandshakeTag)
        {
            if (_current != null) { _current.Active = false; }
            return;
        }
        _current ??= new Receive();
        _current.Reset(Expected.TryGetValue((tag, subject), out var set) ? set : null);
    }

    private static void DeserializePostfix(GenericMessage __instance)
    {
        var r = _current;
        if (r == null || !r.Active || r.Expected == null) { return; }
        var type = __instance.GetType();
        if (!r.Expected.Contains(type)) { return; }   // a nested message inside the one being received
        if (r.Dispatched)
        {
            if (r.Cancelled) { throw NetInCancelled.Instance; }
            r.Payload?.ApplyEditsTo(__instance);
            return;
        }
        r.Dispatched = true;
        _tracker.OnMessage(__instance);
        CuratedIn.TryGetValue(type, out var maps);
        if (!_bus.PrefixActive("net.in.") && !CuratedActive(maps)) { return; }
        if (!InSpecs.TryGetValue(type, out var spec)) { return; }
        var frame = _rt.Frame;
        r.NetTicks = NetTicks();
        r.Payload = new ObjectPayload(__instance, spec);
        var name = MessageSchema.InName(type);
        r.Posts.Add((name, r.Payload));
        if (maps != null)
        {
            foreach (var map in maps)
            {
                var mapped = new MappedPayload(r.Payload, map.Map, map.Constants);
                if (_bus.Pre(map.Event, mapped, frame, r.NetTicks)?.Cancelled == true)
                {
                    r.Cancelled = true;
                    throw NetInCancelled.Instance;
                }
                r.Posts.Add((map.Event, mapped));
            }
        }
        if (_bus.Pre(name, r.Payload, frame, r.NetTicks)?.Cancelled == true)
        {
            r.Cancelled = true;
            throw NetInCancelled.Instance;
        }
    }

    private static Exception? HandlerFinalizer(Exception? __exception) =>
        __exception is NetInCancelled ? null : __exception;

    private static Exception? ReceiveFinalizer(Exception? __exception)
    {
        var r = _current;
        if (r != null && r.Active)
        {
            r.Active = false;
            if (r.Dispatched && !r.Cancelled)
            {
                foreach (var (ev, payload) in r.Posts) { _bus.Post(ev, payload, _rt.Frame, null, r.NetTicks); }
            }
            r.Posts.Clear();
        }
        return __exception is NetInCancelled ? null : __exception;
    }

    // ---- outgoing --------------------------------------------------------

    private static bool SendPrefix(GenericMessage m, out SendState? __state)
    {
        __state = null;
        var type = m.GetType();
        CuratedOut.TryGetValue(type, out var maps);
        if (!_bus.PrefixActive("net.out.") && !CuratedActive(maps)) { return true; }
        if (!OutSpecs.TryGetValue(type, out var spec)) { return true; }
        var frame = _rt.Frame;
        var net = NetTicks();
        var payload = new ObjectPayload(m, spec);
        var name = MessageSchema.OutName(type);
        var posts = new List<(string, IEventPayload)> { (name, payload) };
        if (maps != null)
        {
            foreach (var map in maps)
            {
                var mapped = new MappedPayload(payload, map.Map, map.Constants);
                if (_bus.Pre(map.Event, mapped, frame, net)?.Cancelled == true) { return false; }
                posts.Add((map.Event, mapped));
            }
        }
        if (_bus.Pre(name, payload, frame, net)?.Cancelled == true) { return false; }
        __state = new SendState(posts, net);
        return true;
    }

    private static void SendPostfix(SendState? __state)
    {
        if (__state == null) { return; }
        foreach (var (ev, payload) in __state.Posts) { _bus.Post(ev, payload, _rt.Frame, null, __state.NetTicks); }
    }
}
