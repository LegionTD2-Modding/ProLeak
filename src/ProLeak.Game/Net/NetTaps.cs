using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Api;
using HarmonyLib;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.Hooks;
using ProLeak.Core.Logging;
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

    /// <summary>
    /// Set while a capture runs: sees every message the server sends, as decoded, and every message
    /// the client sends once the pre handlers let it go.
    /// </summary>
    public static Action<GenericMessage, CaptureSide>? Capture { get; set; }

    /// <summary>
    /// Set while ProLeak runs: the recorder's view of the same messages as <see cref="Capture"/>,
    /// with a server message's payload as received (null when it could not be read).
    /// </summary>
    public static Action<GenericMessage, CaptureSide, byte[]?>? Record { get; set; }
    private static EventBus _bus = null!;
    private static ConnectionTracker _tracker = null!;
    private static readonly Dictionary<Type, EventSpec> InSpecs = new();
    private static readonly Dictionary<Type, EventSpec> OutSpecs = new();
    private static readonly Dictionary<(byte, ushort), HashSet<Type>> Expected = new();

    /// <summary>What the server sent that this ProLeak was not built for.</summary>
    public static readonly ProLeak.Core.Drift.UnknownMessages Unknown = new();

    /// <summary>How many messages the game has read from a server, of every kind (main thread).</summary>
    public static long Received => System.Threading.Interlocked.Read(ref _received);
    private static long _received;

    /// <summary>Set while a recording plays: the game failed to read a message it was sent.</summary>
    public static Action<Exception>? ReceiveFailed { get; set; }

    // The tags and subjects of the game ProLeak was built for.
    private static readonly HashSet<(byte, ushort)> Built = new(MessageTable.Embedded().Values);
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
        public byte[]? Raw;

        public void Reset(HashSet<Type>? expected)
        {
            Active = true;
            Raw = null;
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

    // Internal game types: the game's Mono refuses direct access, so these are reached by reflection.
    private static readonly Type MultiplayerType = GameSurface.Type("core.multiplayer")!;
    private static readonly PropertyInfo? NetworkNow =
        GameSurface.Property("core.network-time.now");

    public static void Install(Harmony harmony, ProLeakRuntime rt, IReadOnlyList<MessageInfo> messages,
        ConnectionTracker tracker, IReadOnlyCollection<HookTarget> unresolved)
    {
        _rt = rt;
        _bus = rt.Bus;
        _tracker = tracker;
        // Called again when a changed hook is run anyway: the tables are built afresh, and only the
        // hooks not in unresolved are patched.
        InSpecs.Clear();
        OutSpecs.Clear();
        Expected.Clear();
        CuratedIn.Clear();
        CuratedOut.Clear();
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
        foreach (var map in CuratedEvents.Mappings)
        {
            if (!byName.TryGetValue(map.MessageName, out var m)) { continue; }
            var target = m.Tag == MessageSchema.ServerToClientTag ? CuratedIn
                : m.Tag == MessageSchema.ClientToServerTag ? CuratedOut : null;
            if (target == null) { continue; }
            if (!target.TryGetValue(m.Type, out var list)) { target[m.Type] = list = new List<CuratedMapping>(); }
            list.Add(map);
        }

        if (unresolved.All(h => h.Id != "net.receive"))
        {
            if (TryPatch(harmony, GameSurface.Hook(HookTable.All.First(h => h.Id == "net.receive"))!, Receiving,
                    prefix: Hm(nameof(ReceivePrefix)), finalizer: Hm(nameof(ReceiveFinalizer))))
            {
                foreach (var m in messages)
                {
                    var deserialize = ProLeak.Core.Drift.Surface.Method(m.Type, "message.deserialize");
                    if (deserialize != null && deserialize.DeclaringType == m.Type && !TryPatch(harmony, deserialize, Receiving, postfix: Hm(nameof(DeserializePostfix))))
                    {
                        rt.Registry.MarkUnavailable(MessageSchema.InName(m.Type), "could not patch its DeserializePayload");
                    }
                }
                // A handler left unpatched still has ReceiveData's finalizer behind it.
                var sig = new[] { typeof(ushort), typeof(INetworkReader) };
                foreach (var t in MultiplayerType.Assembly.GetTypes())
                {
                    foreach (var method in t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (method.ReturnType != typeof(void) || method.IsAbstract || method.ContainsGenericParameters) { continue; }
                        if (!method.GetParameters().Select(p => p.ParameterType).SequenceEqual(sig)) { continue; }
                        TryPatch(harmony, method, Receiving, finalizer: Hm(nameof(HandlerFinalizer)));
                    }
                }
            }
            else
            {
                HookTable.MarkUnavailable(rt.Registry, HookTable.All.First(h => h.Id == "net.receive"), "patching ReceiveData failed");
            }
        }
        if (unresolved.All(h => h.Id != "net.send")
            && !TryPatch(harmony, GameSurface.Hook(HookTable.All.First(h => h.Id == "net.send"))!, "hook.net.send",
                prefix: Hm(nameof(SendPrefix)), postfix: Hm(nameof(SendPostfix))))
        {
            HookTable.MarkUnavailable(rt.Registry, HookTable.All.First(h => h.Id == "net.send"), "patching SendMessage failed");
        }
    }

    private const string Receiving = "hook.net.receive";

    private static bool TryPatch(Harmony harmony, MethodBase original, string feature, HarmonyMethod? prefix = null,
        HarmonyMethod? postfix = null, HarmonyMethod? finalizer = null)
    {
        try
        {
            Patches.Install(harmony, original, feature, prefix: prefix, postfix: postfix, finalizer: finalizer);
            return true;
        }
        catch (Exception e)
        {
            Fail($"patching {original.DeclaringType?.Name}.{original.Name}", e);
            return false;
        }
    }

    private static void Fail(string where, Exception e) =>
        _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, $"{where}: {e}");

    private static HarmonyMethod Hm(string name) => new(typeof(NetTaps).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));

    private static long NetTicks()
    {
        try { return NetworkNow?.GetValue(null) is DateTime now ? now.Ticks : 0; }
        catch (Exception) { return 0; }
    }

    private static bool CuratedActive(List<CuratedMapping>? maps) =>
        maps != null && maps.Any(m => _bus.HasHandlers(m.Event, Phase.Pre) || _bus.HasHandlers(m.Event, Phase.Post));

    // incoming

    [PatchBody]
    private static void ReceivePrefix(object __instance, byte tag, ushort subject, INetworkReader reader, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        System.Threading.Interlocked.Increment(ref _received);
        try { _tracker.Attach(__instance); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        if (tag != MessageSchema.ServerToClientTag && tag != MessageSchema.HandshakeTag)
        {
            if (_current != null) { _current.Active = false; }
            return;
        }
        _current ??= new Receive();
        _current.Reset(Expected.TryGetValue((tag, subject), out var set) ? set : null);
        try
        {
            if (!Built.Contains((tag, subject)) && Unknown.Seen(NameOf(tag, subject), tag, subject, DateTime.UtcNow))
            {
                _rt.Log.Log(LogHub.CoreSource, LogLevel.Warning, $"the server sent {NameOf(tag, subject)} ({tag}, {subject}), which ProLeak does not know");
            }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        if (Record == null) { return; }
        try { _current.Raw = Recording.ReceivedBytes.Copy(reader); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    // Patch bodies never throw into game code except the deliberate cancel signal.
    [PatchBody]
    private static void DeserializePostfix(GenericMessage __instance, ref INetworkReader reader, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            ReadBack(__instance, reader);
            DeserializeCore(__instance);
        }
        catch (NetInCancelled) { throw; }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    // The game's reader must end where the server's payload ends: bytes left mean the server
    // writes more than this game reads, so the message's format changed.
    private static void ReadBack(GenericMessage message, INetworkReader reader)
    {
        var r = _current;
        if (r == null || !r.Active || r.Expected == null || !r.Expected.Contains(message.GetType())) { return; }
        if (Recording.ReceivedBytes.Left(reader) is not { } left || left <= 0) { return; }
        var name = message.GetType().Name;
        if (Unknown.ReadShort(name, left))
        {
            _rt.Log.Log(LogHub.CoreSource, LogLevel.Warning, $"the game left {left} bytes of {name} unread: its format changed");
        }
    }

    private static string NameOf(byte tag, ushort subject)
    {
        var names = tag == MessageSchema.ServerToClientTag ? aag.Natives.Constants.ServerToClientMessages_Names : null;
        return names != null && subject < names.Length ? names[subject] : "";
    }

    private static void DeserializeCore(GenericMessage __instance)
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
        World.StandIns.Received(__instance);
        LocalServer.BuildGrids.Received(__instance);
        Requests.ClientRequestFacts.Received(__instance);
        Capture?.Invoke(__instance, CaptureSide.Server);
        // The answer to a command ProLeak sent by itself: neither the chat nor the recording shows it.
        if (Ui.SandboxRefunds.Takes(__instance))
        {
            r.Cancelled = true;
            throw NetInCancelled.Instance;
        }
        Record?.Invoke(__instance, CaptureSide.Server, r.Raw);
        // The save ProLeak asked for: the game would copy it over the player's clipboard.
        if (Ui.BarPicker.Takes(__instance))
        {
            r.Cancelled = true;
            throw NetInCancelled.Instance;
        }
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
                if (!map.Applies(r.Payload)) { continue; }
                var mapped = map.Wrap(r.Payload);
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

    [PatchBody(Total = true)]
    private static Exception? HandlerFinalizer(Exception? __exception) =>
        __exception is NetInCancelled ? null : __exception;

    // The game's own exception goes on unchanged; only the cancel signal stops here.
    [PatchBody]
    private static Exception? ReceiveFinalizer(Exception? __exception, MethodBase __originalMethod)
    {
        if (PatchGuard.Active(__originalMethod))
        {
            try
            {
                ReceivePosts();
                if (__exception != null && __exception is not NetInCancelled) { ReceiveFailed?.Invoke(__exception); }
            }
            catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        }
        return __exception is NetInCancelled ? null : __exception;
    }

    private static void ReceivePosts()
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
    }

    // outgoing

    [PatchBody]
    private static bool SendPrefix(GenericMessage m, out SendState? __state, MethodBase __originalMethod)
    {
        __state = null;
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            ServerViewTap.Rewrite(m);
            Ui.SandboxRefunds.Sending(m);
            if (!World.StandIns.Sends(m)) { return false; }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        bool send;
        try { send = SendCore(m, out __state); }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            __state = null;
            send = true;
        }
        if (send)
        {
            Capture?.Invoke(m, CaptureSide.Client);
            Record?.Invoke(m, CaptureSide.Client, null);
            try { Ui.SandboxRefunds.Sent(m); }
            catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        }
        return send;
    }

    private static bool SendCore(GenericMessage m, out SendState? __state)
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
                if (!map.Applies(payload)) { continue; }
                var mapped = map.Wrap(payload);
                if (_bus.Pre(map.Event, mapped, frame, net)?.Cancelled == true) { return false; }
                posts.Add((map.Event, mapped));
            }
        }
        if (_bus.Pre(name, payload, frame, net)?.Cancelled == true) { return false; }
        __state = new SendState(posts, net);
        return true;
    }

    [PatchBody]
    private static void SendPostfix(SendState? __state, MethodBase __originalMethod)
    {
        if (__state == null || !PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            foreach (var (ev, payload) in __state.Posts) { _bus.Post(ev, payload, _rt.Frame, null, __state.NetTicks); }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
