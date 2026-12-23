using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using ProLeak.Core.Events;
using ProLeak.Core.Logging;
using ProLeak.Core.Gating;
using ProLeak.Core.Net;
using ProLeak.Core.Ownership;
using ProLeak.Python;
using Python.Runtime;

namespace ProLeak.Game.Advanced;

internal sealed class AdvancedApi
{
    public const string HarmonyId = "ltd2.proleak.advanced";
    private static AdvancedApi? _instance;

    private readonly ProLeakRuntime _rt;
    private readonly Harmony _harmony = new(HarmonyId);
    private readonly object _write = new();
    // Copy-on-write: patched methods may run on any thread, so readers never see a table being changed.
    private Dictionary<MethodBase, Registration[]> _byMethod = new();

    private sealed class Registration
    {
        public Registration(string owner, string target, PyObject? pre, PyObject? post)
        {
            Owner = owner;
            Target = target;
            Pre = pre;
            Post = post;
        }

        public string Owner { get; }
        public string Target { get; }
        public PyObject? Pre { get; }
        public PyObject? Post { get; }
    }

    public AdvancedApi(ProLeakRuntime rt)
    {
        _rt = rt;
        _instance = this;
    }

    // Every game type's fingerprint as built, read the first time a changed game needs it.
    private static readonly Lazy<IReadOnlyDictionary<string, string>> BuiltTypes =
        new(() => ProLeak.Core.Drift.SurfaceFile.Embedded("types.json")?.Types ?? new Dictionary<string, string>());

    private static void RequireUnchanged(Type type)
    {
        var refusal = ProLeak.Core.Drift.AdvancedCheck.Refusal(ProLeakPlugin.Features, type.FullName ?? type.Name,
            () => ProLeak.Core.Drift.Fingerprint.Type(type), () => BuiltTypes.Value);
        if (refusal != null) { throw new AdvancedUnavailableException(ProLeak.Core.Drift.AdvancedCheck.Feature, refusal); }
    }

    public string ResolveType(string owner, string name)
    {
        var type = GameSurface.ByName(name) ?? throw new ArgumentException($"no type named '{name}'");
        RequireUnchanged(type);
        var refusal = AdvancedPolicy.Refusal(type.FullName!, null, _rt.Gate.Kind, CosmeticTable.Default);
        if (refusal != null) { throw new AdvancedRefusedException(refusal); }
        return type.FullName!;
    }

    public long Patch(string owner, string target, PyObject? pre, PyObject? post)
    {
        if (pre == null && post == null) { throw new ArgumentException("give pre, post or both"); }
        var colon = target.LastIndexOf(':');
        if (colon <= 0 || colon == target.Length - 1) { throw new ArgumentException("target must be 'Namespace.Type:Method'"); }
        var typeName = target.Substring(0, colon);
        var methodName = target.Substring(colon + 1);
        var type = GameSurface.ByName(typeName) ?? throw new ArgumentException($"no type named '{typeName}'");
        RequireUnchanged(type);
        var methods = AccessTools.GetDeclaredMethods(type).Where(m => m.Name == methodName && !m.IsAbstract && !m.ContainsGenericParameters)
            .Cast<MethodBase>().ToList();
        if (methods.Count == 0) { throw new ArgumentException($"{typeName} has no patchable method '{methodName}'"); }
        var refusal = AdvancedPolicy.Refusal(type.FullName!, methodName, _rt.Gate.Kind, CosmeticTable.Default);
        if (refusal != null) { throw new AdvancedRefusedException(refusal); }

        var reg = new Registration(owner, target, pre, post);
        lock (_write)
        {
            var table = new Dictionary<MethodBase, Registration[]>(_byMethod);
            foreach (var m in methods)
            {
                if (!table.TryGetValue(m, out var list))
                {
                    var returnsValue = m is MethodInfo mi && mi.ReturnType != typeof(void);
                    Patches.Install(_harmony, m, ProLeak.Core.Drift.AdvancedCheck.Feature,
                        prefix: new HarmonyMethod(typeof(AdvancedApi), nameof(Prefix)),
                        postfix: new HarmonyMethod(typeof(AdvancedApi), returnsValue ? nameof(PostfixResult) : nameof(PostfixVoid)));
                    list = Array.Empty<Registration>();
                }
                table[m] = list.Concat(new[] { reg }).ToArray();
            }
            Volatile.Write(ref _byMethod, table);
        }
        return _rt.Owners.Add(owner, new OwnedAction("advanced_patch", () => Remove(reg, methods)));
    }

    private void Remove(Registration reg, List<MethodBase> methods)
    {
        lock (_write)
        {
            var table = new Dictionary<MethodBase, Registration[]>(_byMethod);
            foreach (var m in methods)
            {
                if (!table.TryGetValue(m, out var list)) { continue; }
                var rest = list.Where(r => r != reg).ToArray();
                if (rest.Length == 0)
                {
                    table.Remove(m);
                    _harmony.Unpatch(m, HarmonyPatchType.All, HarmonyId);
                }
                else
                {
                    table[m] = rest;
                }
            }
            Volatile.Write(ref _byMethod, table);
        }
        _rt.Host.Run(() =>
        {
            reg.Pre?.Dispose();
            reg.Post?.Dispose();
        });
    }

    private bool Allowed(MethodBase m, Registration reg) =>
        _rt.Plugins.IsActive(reg.Owner)
        && _rt.Gate.Allows(Capability.Actions)
        && AdvancedPolicy.Refusal(m.DeclaringType!.FullName!, m.Name, _rt.Gate.Kind, CosmeticTable.Default) == null;

    // Patch bodies never throw into game code: a failure of ProLeak's own turns the advanced API
    // off and the original runs; a plugin handler's failure is the plugin's (Call).
    [PatchBody]
    private static bool Prefix(MethodBase __originalMethod, object __instance, object[] __args)
    {
        var api = _instance;
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            if (api == null || !Volatile.Read(ref api._byMethod).TryGetValue(__originalMethod, out var list)) { return true; }
            var runOriginal = true;
            foreach (var reg in list)
            {
                if (reg.Pre == null || !api.Allowed(__originalMethod, reg)) { continue; }
                if (api.Call(reg, reg.Pre, __instance, __args, null, withResult: false) is false) { runOriginal = false; }
            }
            return runOriginal;
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    // Post catches everything.
    [PatchBody(Total = true)]
    private static void PostfixVoid(MethodBase __originalMethod, object __instance, object[] __args) =>
        Post(__originalMethod, __instance, __args, null);

    [PatchBody(Total = true)]
    private static void PostfixResult(MethodBase __originalMethod, object __instance, object[] __args, object __result) =>
        Post(__originalMethod, __instance, __args, __result);

    private static void Post(MethodBase original, object instance, object[] args, object? result)
    {
        var api = _instance;
        if (!PatchGuard.Active(original)) { return; }
        try
        {
            if (api == null || !Volatile.Read(ref api._byMethod).TryGetValue(original, out var list)) { return; }
            foreach (var reg in list)
            {
                if (reg.Post == null || !api.Allowed(original, reg)) { continue; }
                api.Call(reg, reg.Post, instance, args, result, withResult: true);
            }
        }
        catch (Exception e) { PatchGuard.Fail(original, e); }
    }

    private object? Call(Registration reg, PyObject fn, object? instance, object[] args, object? result, bool withResult)
    {
        object? returned = null;
        Exception? failure = null;
        var budget = _rt.Config.BudgetFor(reg.Owner).StopMs;
        _rt.Host.Run(() =>
        {
            try
            {
                using var r = withResult
                    ? _rt.Host.Runtime.InvokeMethod("run_handler", reg.Owner.ToPython(), budget.ToPython(), fn,
                        instance.ToPython(), args.ToPython(), result.ToPython())
                    : _rt.Host.Runtime.InvokeMethod("run_handler", reg.Owner.ToPython(), budget.ToPython(), fn,
                        instance.ToPython(), args.ToPython());
                returned = r.IsNone() ? null : r.As<object>();
            }
            catch (PythonException e)
            {
                failure = PythonHandler.Translate(reg.Owner, e);
            }
            catch (Exception e)
            {
                failure = e;   // conversion of the game's arguments or result failed
            }
        });
        if (failure != null) { _rt.Plugins.OnHandlerException(reg.Owner, "advanced.patch " + reg.Target, failure); }
        return returned;
    }
}
