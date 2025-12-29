using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using ProLeak.Core.Reflection;

namespace ProLeak.Core.Drift;

/// <summary>A game member ProLeak depends on, as recorded at build: where it is, what it is, its fingerprint and who uses it.</summary>
public sealed class SurfaceMember
{
    public SurfaceMember(string kind, string assembly, string type, string name, string canonical, string print, IReadOnlyList<string> features)
    {
        Kind = kind;
        Assembly = assembly;
        Type = type;
        Name = name;
        Canonical = canonical;
        Print = print;
        Features = features;
    }

    /// <summary><c>type</c>, <c>method</c>, <c>field</c>, <c>property</c> or <c>event</c>.</summary>
    public string Kind { get; }
    /// <summary>The declaring assembly's name, without extension.</summary>
    public string Assembly { get; }
    /// <summary>The declaring type's full name as reflection gives it (generic definitions as <c>Name`1</c>).</summary>
    public string Type { get; }
    public string Name { get; }
    public string Canonical { get; }
    public string Print { get; }
    public IReadOnlyList<string> Features { get; }

    public string Key => Kind + " " + Canonical;
}

/// <summary>
/// The game members a ProLeak assembly's IL references, their recorded description, and the
/// lookup that finds a recorded member again in a game build.
/// </summary>
public static class SurfaceScan
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
        | BindingFlags.DeclaredOnly;

    /// <summary>
    /// Every game member <paramref name="proleak"/>'s methods reference, with the user (declaring
    /// type and method), normalized to definitions. Tokens that cannot be resolved are named in
    /// <paramref name="problems"/>.
    /// </summary>
    public static List<(string User, MemberInfo Member)> References(Assembly proleak, Func<Assembly, bool> isGame, List<string> problems)
    {
        var found = new List<(string, MemberInfo)>();
        Type[] types;
        try { types = proleak.GetTypes(); }
        catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).Select(t => t!).ToArray(); }
        foreach (var type in types)
        {
            foreach (var method in type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All)))
            {
                byte[]? il;
                try { il = method.GetMethodBody()?.GetILAsByteArray(); }
                catch (Exception) { il = null; }
                if (il == null) { continue; }
                var user = UserOf(type, method);
                var typeArgs = type.IsGenericType ? type.GetGenericArguments() : null;
                var methodArgs = method.IsGenericMethod ? method.GetGenericArguments() : null;
                foreach (var ins in IlReader.Read(il))
                {
                    var kind = ins.OpCode.OperandType;
                    if (kind != OperandType.InlineMethod && kind != OperandType.InlineField && kind != OperandType.InlineType && kind != OperandType.InlineTok) { continue; }
                    MemberInfo? member;
                    try { member = method.Module.ResolveMember(ins.Token, typeArgs, methodArgs); }
                    catch (Exception e)
                    {
                        problems.Add($"{user}: token {ins.Token:x8} does not resolve ({e.GetBaseException().Message})");
                        continue;
                    }
                    var def = member == null ? null : Definition(member);
                    if (def == null) { continue; }
                    var home = def is Type t ? t.Assembly : def.DeclaringType?.Assembly;
                    if (home != null && isGame(home)) { found.Add((user, def)); }
                }
            }
        }
        return found;
    }

    /// <summary>
    /// The method a piece of code belongs to in source: a lambda, a closure or an iterator counts
    /// as the method that wrote it (<c>Plugin+&lt;&gt;c__DisplayClass30_0::&lt;StartRecording&gt;b__4</c>
    /// is <c>Plugin::StartRecording</c>).
    /// </summary>
    public static string UserOf(Type type, MethodBase method)
    {
        var name = type.FullName ?? type.Name;
        var nested = name.IndexOf("+<", StringComparison.Ordinal);
        var outer = nested < 0 ? name : name.Substring(0, nested);
        var member = method.Name;
        if (member.StartsWith("<", StringComparison.Ordinal) && member.IndexOf('>') > 1)
        {
            member = member.Substring(1, member.IndexOf('>') - 1);
        }
        else if (nested >= 0)
        {
            var part = name.Substring(nested + 2);
            var close = part.IndexOf('>');
            if (close > 0) { member = part.Substring(0, close); }
        }
        return outer + "::" + member;
    }

    /// <summary>The definition behind a use: the element of an array or reference, the generic definition, never a generic parameter.</summary>
    public static MemberInfo? Definition(MemberInfo member)
    {
        switch (member)
        {
            case Type t:
                while (t.HasElementType) { t = t.GetElementType()!; }
                if (t.IsGenericParameter) { return null; }
                return t.IsGenericType && !t.IsGenericTypeDefinition ? t.GetGenericTypeDefinition() : t;
            case MethodInfo m when m.IsGenericMethod && !m.IsGenericMethodDefinition:
                return Definition(m.GetGenericMethodDefinition());
            case MethodBase m when m.DeclaringType != null && m.DeclaringType.IsGenericType && !m.DeclaringType.IsGenericTypeDefinition:
                return m.Module.ResolveMethod(m.MetadataToken);
            case FieldInfo f when f.DeclaringType != null && f.DeclaringType.IsGenericType && !f.DeclaringType.IsGenericTypeDefinition:
                return f.Module.ResolveField(f.MetadataToken);
            default:
                return member;
        }
    }

    /// <summary>A member's record: its kind, place, canonical name and fingerprint.</summary>
    public static SurfaceMember Describe(MemberInfo def, IReadOnlyList<string> features)
    {
        var owner = def is Type self ? self : def.DeclaringType!;
        var assembly = owner.Assembly.GetName().Name ?? "";
        var typeName = owner.FullName ?? owner.Name;
        switch (def)
        {
            case Type t:
                return new SurfaceMember("type", assembly, typeName, "", IlNames.Type(t), Fingerprint.Shape(t), features);
            case MethodBase m:
                return new SurfaceMember("method", assembly, typeName, m.Name, IlNames.Method(m), Fingerprint.Method(m), features);
            case FieldInfo f:
                return new SurfaceMember("field", assembly, typeName, f.Name, IlNames.Field(f), Fingerprint.Hash(new[] { (f.IsStatic ? "static " : "") + IlNames.Field(f) }), features);
            case PropertyInfo p:
                var property = IlNames.Type(owner) + "::" + p.Name + ":" + IlNames.Type(p.PropertyType);
                return new SurfaceMember("property", assembly, typeName, p.Name, property, Fingerprint.Hash(new[]
                {
                    property, p.GetMethod == null ? "" : Fingerprint.Method(p.GetMethod), p.SetMethod == null ? "" : Fingerprint.Method(p.SetMethod),
                }), features);
            case EventInfo e:
                var ev = IlNames.Type(owner) + "::" + e.Name + ":" + (e.EventHandlerType == null ? "" : IlNames.Type(e.EventHandlerType));
                return new SurfaceMember("event", assembly, typeName, e.Name, ev, Fingerprint.Hash(new[]
                {
                    ev, e.AddMethod == null ? "" : Fingerprint.Method(e.AddMethod), e.RemoveMethod == null ? "" : Fingerprint.Method(e.RemoveMethod),
                }), features);
            default:
                throw new ArgumentException($"{def.MemberType} members are not recorded", nameof(def));
        }
    }

    /// <summary>
    /// A hook target's method, its type found by <paramref name="byName"/>: the only method of its
    /// name, or the overload its parameter types name; null when there is none or several.
    /// </summary>
    public static MethodInfo? Hook(ProLeak.Core.Hooks.HookTarget target, Func<string, Type?> byName)
    {
        var type = byName(target.TypeName);
        if (type == null) { return null; }
        var named = type.GetMethods(All).Where(m => m.Name == target.MethodName).ToList();
        if (target.Parameters == null) { return named.Count == 1 ? named[0] : null; }
        var parameters = target.Parameters.Select(byName).ToList();
        if (parameters.Any(p => p == null)) { return null; }
        return named.FirstOrDefault(m => m.GetParameters().Select(p => p.ParameterType).SequenceEqual(parameters!));
    }

    /// <summary>The recorded member in <paramref name="assembly"/>, or null when this build has none.</summary>
    public static MemberInfo? Find(Assembly assembly, SurfaceMember m)
    {
        var type = assembly.GetType(m.Type, throwOnError: false);
        if (type == null) { return null; }
        return m.Kind switch
        {
            "type" => type,
            "method" => type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All))
                .FirstOrDefault(x => x.Name == m.Name && IlNames.Method(x) == m.Canonical),
            "field" => type.GetField(m.Name, All) is { } f && IlNames.Field(f) == m.Canonical ? f : null,
            "property" => type.GetProperties(All).FirstOrDefault(p => p.Name == m.Name && IlNames.Type(type) + "::" + p.Name + ":" + IlNames.Type(p.PropertyType) == m.Canonical),
            "event" => type.GetEvent(m.Name, All),
            _ => null,
        };
    }
}
