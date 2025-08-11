using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace ProLeak.Core.Net;

/// <summary>Converts game objects to dictionaries, lists and primitives that serialise as JSON.</summary>
public static class PlainValue
{
    private const int MaxDepth = 8;

    private sealed class RefEq : IEqualityComparer<object>
    {
        public static readonly RefEq Instance = new();
        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);
        public int GetHashCode(object o) => RuntimeHelpers.GetHashCode(o);
    }

    public static object? Of(object? value) => Convert(value, 0, new HashSet<object>(RefEq.Instance));

    private static object? Convert(object? v, int depth, HashSet<object> seen)
    {
        switch (v)
        {
            case null: return null;
            case string or bool or sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal:
                return v;
            case char c: return c.ToString();
            case Enum e: return e.ToString();
        }
        if (depth >= MaxDepth) { return "<depth>"; }
        if (!v.GetType().IsValueType && !seen.Add(v)) { return "<cycle>"; }
        try
        {
            if (v is IDictionary dict)
            {
                var d = new Dictionary<string, object?>();
                foreach (DictionaryEntry kv in dict)
                {
                    d[System.Convert.ToString(kv.Key, System.Globalization.CultureInfo.InvariantCulture) ?? ""] = Convert(kv.Value, depth + 1, seen);
                }
                return d;
            }
            if (v is IEnumerable list)
            {
                return list.Cast<object?>().Select(x => Convert(x, depth + 1, seen)).ToList();
            }
            var type = v.GetType();
            var o = new Dictionary<string, object?>();
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            if (fields.Length > 0)
            {
                foreach (var f in fields) { o[f.Name] = Convert(f.GetValue(v), depth + 1, seen); }
                return o;
            }
            foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead && p.GetIndexParameters().Length == 0))
            {
                try { o[p.Name] = Convert(p.GetValue(v), depth + 1, seen); }
                catch (Exception) { o[p.Name] = "<error>"; }
            }
            return o;
        }
        finally
        {
            if (!v.GetType().IsValueType) { seen.Remove(v); }
        }
    }
}
