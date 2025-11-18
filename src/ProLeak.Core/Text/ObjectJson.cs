using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ProLeak.Core.Text;

/// <summary>
/// Any object as JSON: public instance fields, or public properties when a type has no public
/// fields; lists, dictionaries and enums (by name) as <see cref="Json"/> writes them. A graph
/// deeper than the limit, a cycle included, ends in <c>"..."</c>.
/// </summary>
public static class ObjectJson
{
    public const int DefaultDepth = 8;
    private const string Cut = "...";

    public static string Write(object? value, int maxDepth = DefaultDepth) => Json.Write(Plain(value, maxDepth));

    private static object? Plain(object? v, int depth)
    {
        switch (v)
        {
            case null:
            case string:
            case bool:
            case Enum:
            case IFormattable:
                return v;
        }
        if (depth <= 0) { return Cut; }
        switch (v)
        {
            case IDictionary dict:
                var map = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (DictionaryEntry kv in dict) { map[Convert.ToString(kv.Key, System.Globalization.CultureInfo.InvariantCulture) ?? ""] = Plain(kv.Value, depth - 1); }
                return map;
            case IEnumerable list:
                return list.Cast<object?>().Select(item => Plain(item, depth - 1)).ToList();
        }
        var type = v.GetType();
        var result = new OrderedFields();
        var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
        if (fields.Length > 0)
        {
            foreach (var f in fields) { result.Add(f.Name, Plain(f.GetValue(v), depth - 1)); }
            return result;
        }
        foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (p.CanRead && p.GetIndexParameters().Length == 0) { result.Add(p.Name, Plain(p.GetValue(v), depth - 1)); }
        }
        return result.Count > 0 ? result : v.ToString();
    }

    // Keeps the declaration order of fields, which a plain dictionary does not promise.
    private sealed class OrderedFields : IDictionary
    {
        private readonly List<DictionaryEntry> _entries = new();

        public void Add(object key, object? value) => _entries.Add(new DictionaryEntry(key, value));
        public int Count => _entries.Count;
        public IDictionaryEnumerator GetEnumerator() => new Entries(_entries);
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public object? this[object key] { get => _entries.FirstOrDefault(e => Equals(e.Key, key)).Value; set => Add(key, value); }
        public bool Contains(object key) => _entries.Any(e => Equals(e.Key, key));
        public ICollection Keys => _entries.Select(e => e.Key).ToList();
        public ICollection Values => _entries.Select(e => e.Value).ToList();
        public bool IsReadOnly => false;
        public bool IsFixedSize => false;
        public void Clear() => _entries.Clear();
        public void Remove(object key) => _entries.RemoveAll(e => Equals(e.Key, key));
        public void CopyTo(Array array, int index)
        {
            for (var i = 0; i < _entries.Count; i++) { array.SetValue(_entries[i], index + i); }
        }
        public bool IsSynchronized => false;
        public object SyncRoot => this;

        private sealed class Entries : IDictionaryEnumerator
        {
            private readonly List<DictionaryEntry> _list;
            private int _at = -1;

            public Entries(List<DictionaryEntry> list) => _list = list;
            public DictionaryEntry Entry => _list[_at];
            public object Key => Entry.Key;
            public object? Value => Entry.Value;
            public object Current => Entry;
            public bool MoveNext() => ++_at < _list.Count;
            public void Reset() => _at = -1;
        }
    }
}
