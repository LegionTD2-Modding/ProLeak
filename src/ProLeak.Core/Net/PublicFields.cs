using System;
using System.Collections.Concurrent;
using System.Reflection;

namespace ProLeak.Core.Net;

/// <summary>A message's public fields by name, as plugin events read them; null when it has no such field.</summary>
public static class PublicFields
{
    private static readonly ConcurrentDictionary<(Type, string), FieldInfo?> Cache = new();

    public static FieldInfo? Of(Type type, string name) =>
        Cache.GetOrAdd((type, name), k => k.Item1.GetField(k.Item2, BindingFlags.Public | BindingFlags.Instance));

    public static object? Value(object target, string name) => Of(target.GetType(), name)?.GetValue(target);
}
