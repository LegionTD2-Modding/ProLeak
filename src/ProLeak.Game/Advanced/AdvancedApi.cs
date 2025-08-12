using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ProLeak.Core.Gating;
using ProLeak.Core.Net;
using ProLeak.Core.Ownership;
using ProLeak.Python;
using Python.Runtime;

namespace ProLeak.Game.Advanced;

internal sealed class AdvancedApi
{
    private const string HarmonyId = "ltd2.proleak.advanced";
    private static AdvancedApi? _instance;

    private readonly ProLeakRuntime _rt;
    private readonly Harmony _harmony = new(HarmonyId);
    private readonly Dictionary<MethodBase, List<Registration>> _byMethod = new();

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

    public string ResolveType(string owner, string name)
    {
        var type = AccessTools.TypeByName(name) ?? throw new ArgumentException($"no type named '{name}'");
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
        var type = AccessTools.TypeByName(typeName) ?? throw new ArgumentException($"no type named '{typeName}'");
        var methods = AccessTools.GetDeclaredMethods(type).Where(m => m.Name == methodName && !m.IsAbstract && !m.ContainsGenericParameters)
            .Cast<MethodBase>().ToList();
        if (methods.Count == 0) { throw new ArgumentException($"{typeName} has no patchable method '{methodName}'"); }
        var refusal = AdvancedPolicy.Refusal(type.FullName!, methodName, _rt.Gate.Kind, CosmeticTable.Default);
        if (refusal != null) { throw new AdvancedRefusedException(refusal); }

        var reg = new Registration(owner, target, pre, post);
        foreach (var m in methods)
        {
            if (!_byMethod.TryGetValue(m, out var list))
            {
                _byMethod[m] = list = new List<Registration>();
                var returnsValue = m is MethodInfo mi && mi.ReturnType != typeof(void);
                _harmony.Patch(m,
                    prefix: new HarmonyMethod(typeof(AdvancedApi), nameof(Prefix)),
                    postfix: new HarmonyMethod(typeof(AdvancedApi), returnsValue ? nameof(PostfixResult) : nameof(PostfixVoid)));
            }
            list.Add(reg);
        }
        return _rt.Owners.Add(owner, new OwnedAction("advanced_patch", () => Remove(reg, methods)));
    }

    private void Remove(Registration reg, List<MethodBase> methods)
    {
        foreach (var m in methods)
        {
            if (!_byMethod.TryGetValue(m, out var list)) { continue; }
            list.Remove(reg);
            if (list.Count == 0)
            {
                _byMethod.Remove(m);
                _harmony.Unpatch(m, HarmonyPatchType.All, HarmonyId);
            }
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

    private static bool Prefix(MethodBase __originalMethod, object __instance, object[] __args)
    {
        var api = _instance;
        if (api == null || !api._byMethod.TryGetValue(__originalMethod, out var list)) { return true; }
        var runOriginal = true;
        foreach (var reg in list.ToArray())
        {
            if (reg.Pre == null || !api.Allowed(__originalMethod, reg)) { continue; }
            if (api.Call(reg, reg.Pre, __instance, __args, null, withResult: false) is false) { runOriginal = false; }
        }
        return runOriginal;
    }

    private static void PostfixVoid(MethodBase __originalMethod, object __instance, object[] __args) =>
        Post(__originalMethod, __instance, __args, null);

    private static void PostfixResult(MethodBase __originalMethod, object __instance, object[] __args, object __result) =>
        Post(__originalMethod, __instance, __args, __result);

    private static void Post(MethodBase original, object instance, object[] args, object? result)
    {
        var api = _instance;
        if (api == null || !api._byMethod.TryGetValue(original, out var list)) { return; }
        foreach (var reg in list.ToArray())
        {
            if (reg.Post == null || !api.Allowed(original, reg)) { continue; }
            api.Call(reg, reg.Post, instance, args, result, withResult: true);
        }
    }

    private object? Call(Registration reg, PyObject fn, object? instance, object[] args, object? result, bool withResult)
    {
        object? returned = null;
        Exception? failure = null;
        var budget = _rt.Config.BudgetFor(reg.Owner).HandlerMs;
        _rt.Host.Run(() =>
        {
            try
            {
                using var r = withResult
                    ? _rt.Host.Runtime.InvokeMethod("invoke", reg.Owner.ToPython(), budget.ToPython(), fn,
                        instance.ToPython(), args.ToPython(), result.ToPython())
                    : _rt.Host.Runtime.InvokeMethod("invoke", reg.Owner.ToPython(), budget.ToPython(), fn,
                        instance.ToPython(), args.ToPython());
                returned = r.IsNone() ? null : r.As<object>();
            }
            catch (PythonException e)
            {
                failure = PythonHandler.Translate(reg.Owner, e);
            }
        });
        if (failure != null) { _rt.Plugins.OnHandlerException(reg.Owner, "advanced.patch " + reg.Target, failure); }
        return returned;
    }
}
