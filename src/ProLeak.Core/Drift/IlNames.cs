using System;
using System.Linq;
using System.Reflection;

namespace ProLeak.Core.Drift;

/// <summary>
/// Names of types, methods and fields that read the same on every runtime and build: namespace
/// and name, generic arguments in angle brackets, generic parameters as <c>!0</c> (type) and
/// <c>!!0</c> (method), and never an assembly. A method is <c>Type::Name&lt;!!0&gt;(P1,P2):Ret</c>,
/// a field <c>Type::name:FieldType</c>.
/// </summary>
public static class IlNames
{
    public static string Type(Type t)
    {
        if (t.IsByRef) { return Type(t.GetElementType()!) + "&"; }
        if (t.IsPointer) { return Type(t.GetElementType()!) + "*"; }
        if (t.IsArray)
        {
            var rank = t.GetArrayRank();
            return Type(t.GetElementType()!) + "[" + new string(',', rank - 1) + "]";
        }
        if (t.IsGenericParameter) { return (t.DeclaringMethod != null ? "!!" : "!") + t.GenericParameterPosition; }
        if (!t.IsGenericType) { return Plain(t); }
        return Plain(t) + "<" + string.Join(",", t.GetGenericArguments().Select(Type)) + ">";
    }

    public static string Method(MethodBase m)
    {
        var generic = m.IsGenericMethod ? "<" + string.Join(",", m.GetGenericArguments().Select(Type)) + ">" : "";
        var parameters = string.Join(",", m.GetParameters().Select(p => Type(p.ParameterType)));
        var ret = m is MethodInfo mi ? ":" + Type(mi.ReturnType) : "";
        return Owner(m.DeclaringType) + "::" + m.Name + generic + "(" + parameters + ")" + ret;
    }

    public static string Field(FieldInfo f) => Owner(f.DeclaringType) + "::" + f.Name + ":" + Type(f.FieldType);

    private static string Owner(Type? t) => t == null ? "<module>" : Type(t);

    // The name without generic arity: Outer+Inner for a nested type.
    private static string Plain(Type t)
    {
        var name = t.Name;
        var tick = name.IndexOf('`');
        if (tick >= 0) { name = name.Substring(0, tick); }
        if (t.IsNested && t.DeclaringType != null) { return Plain(t.DeclaringType) + "+" + name; }
        return string.IsNullOrEmpty(t.Namespace) ? name : t.Namespace + "." + name;
    }
}
