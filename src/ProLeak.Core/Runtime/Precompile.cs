using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace ProLeak.Core.Runtime;

/// <summary>
/// Compiles an assembly's methods before their first call. The game's runtime compiles a method
/// the first time it runs, so code that first runs all at once (a local game's first wave: its
/// movement, combat and abilities) stalls the frame it runs in. Generic code is compiled once per
/// set of types it is used with, so each generic method or type an assembly's code calls with its
/// own types is compiled for those types too, and so are the generic calls inside it, a few levels
/// down. Only assemblies that touch no game state are compiled this way: compiling can run a
/// type's static initializer.
/// </summary>
public static class Precompile
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.DeclaredOnly;
    // How far into the generic calls of generic calls the scan follows.
    private const int Depth = 3;

    // Each opcode's operand by its bytes (0xFE00 and up for the two-byte ones).
    private static readonly Dictionary<int, OperandType> Operands = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => f.GetValue(null)).OfType<OpCode>().GroupBy(o => o.Value & 0xFFFF).ToDictionary(g => g.Key, g => g.First().OperandType);

    /// <summary>
    /// Compiles every method and constructor with a body, and the generic instantiations they
    /// call; returns how many were compiled and how many failed.
    /// </summary>
    public static (int Compiled, int Failed) Assembly(Assembly assembly)
    {
        Type[] types;
        try { types = assembly.GetTypes(); }
        catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray()!; }
        var compiled = 0;
        var failed = 0;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var generic = new Queue<(MethodBase Method, int Depth)>();
        foreach (var type in types)
        {
            if (type.ContainsGenericParameters) { continue; }
            foreach (var method in type.GetMethods(Declared).Cast<MethodBase>().Concat(type.GetConstructors(Declared)))
            {
                if (!HasBody(method)) { continue; }
                if (Prepare(method)) { compiled++; } else { failed++; }
                foreach (var called in GenericCalls(method)) { generic.Enqueue((called, 1)); }
            }
        }
        while (generic.Count > 0)
        {
            var (method, depth) = generic.Dequeue();
            if (!seen.Add(Key(method)) || !HasBody(method)) { continue; }
            if (Prepare(method)) { compiled++; } else { failed++; }
            if (depth < Depth)
            {
                foreach (var called in GenericCalls(method)) { generic.Enqueue((called, depth + 1)); }
            }
        }
        return (compiled, failed);
    }

    private static bool Prepare(MethodBase method)
    {
        try
        {
            var typeArgs = method.DeclaringType is { IsGenericType: true } t ? t.GetGenericArguments() : Type.EmptyTypes;
            var methodArgs = method.IsGenericMethod ? method.GetGenericArguments() : Type.EmptyTypes;
            if (typeArgs.Length + methodArgs.Length == 0) { RuntimeHelpers.PrepareMethod(method.MethodHandle); }
            else { RuntimeHelpers.PrepareMethod(method.MethodHandle, typeArgs.Concat(methodArgs).Select(a => a.TypeHandle).ToArray()); }
            return true;
        }
        catch (Exception) { return false; }
    }

    /// <summary>
    /// Each closed generic method, or method of a closed generic type, that <paramref name="method"/>'s
    /// body calls, makes a delegate of or constructs.
    /// </summary>
    public static IEnumerable<MethodBase> GenericCalls(MethodBase method)
    {
        byte[]? il;
        try { il = method.GetMethodBody()?.GetILAsByteArray(); }
        catch (Exception) { yield break; }
        if (il == null) { yield break; }
        var typeArgs = method.DeclaringType is { IsGenericType: true } t ? t.GetGenericArguments() : null;
        var methodArgs = method.IsGenericMethod ? method.GetGenericArguments() : null;
        for (var at = 0; at < il.Length;)
        {
            int code = il[at++];
            if (code == 0xFE && at < il.Length) { code = 0xFE00 | il[at++]; }
            if (!Operands.TryGetValue(code, out var operand)) { yield break; }
            if (operand == OperandType.InlineMethod && at + 4 <= il.Length)
            {
                var token = BitConverter.ToInt32(il, at);
                MethodBase? called = null;
                try { called = method.Module.ResolveMethod(token, typeArgs, methodArgs); }
                catch (Exception) { }
                if (called != null && !called.ContainsGenericParameters
                    && (called.IsGenericMethod || called.DeclaringType is { IsConstructedGenericType: true }))
                {
                    yield return called;
                }
            }
            at += Size(operand, il, at);
        }
    }

    private static int Size(OperandType operand, byte[] il, int at) => operand switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => at + 4 <= il.Length ? 4 + 4 * BitConverter.ToInt32(il, at) : il.Length,
        _ => 4,
    };

    private static string Key(MethodBase m) =>
        m.DeclaringType?.AssemblyQualifiedName + "|" + m + "|" + string.Join(",", m.IsGenericMethod ? m.GetGenericArguments().Select(a => a.AssemblyQualifiedName) : Array.Empty<string>());

    private static bool HasBody(MethodBase m) =>
        !m.IsAbstract && !m.ContainsGenericParameters && (m.Attributes & MethodAttributes.PinvokeImpl) == 0
        && (m.MethodImplementationFlags & (MethodImplAttributes.InternalCall | MethodImplAttributes.Runtime)) == 0;
}
