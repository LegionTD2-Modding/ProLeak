using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ownership;

public interface IOwnedResource
{
    string Kind { get; }
    void Release();
}

public sealed class OwnedAction : IOwnedResource
{
    private readonly Action _release;

    public OwnedAction(string kind, Action release)
    {
        Kind = kind;
        _release = release;
    }

    public string Kind { get; }
    public void Release() => _release();
}

/// <summary>Everything a plugin registers, so unload can release all of it.</summary>
public sealed class OwnershipRegistry
{
    private readonly object _lock = new();
    private readonly Dictionary<long, (string Owner, IOwnedResource Resource)> _byToken = new();
    private long _next;

    public long Add(string owner, IOwnedResource resource)
    {
        lock (_lock)
        {
            var token = ++_next;
            _byToken[token] = (owner, resource);
            return token;
        }
    }

    public bool Remove(long token)
    {
        IOwnedResource resource;
        lock (_lock)
        {
            if (!_byToken.TryGetValue(token, out var entry)) { return false; }
            _byToken.Remove(token);
            resource = entry.Resource;
        }
        resource.Release();
        return true;
    }

    public IReadOnlyList<(string Kind, Exception Error)> ReleaseAll(string owner)
    {
        var errors = new List<(string, Exception)>();
        while (true)
        {
            KeyValuePair<long, (string Owner, IOwnedResource Resource)> last;
            lock (_lock)
            {
                var mine = _byToken.Where(kv => kv.Value.Owner == owner).ToList();
                if (mine.Count == 0) { break; }
                last = mine.OrderByDescending(kv => kv.Key).First();
                _byToken.Remove(last.Key);
            }
            try { last.Value.Resource.Release(); }
            catch (Exception e) { errors.Add((last.Value.Resource.Kind, e)); }
        }
        return errors;
    }

    public int Count(string owner)
    {
        lock (_lock) { return _byToken.Values.Count(v => v.Owner == owner); }
    }

    public IReadOnlyDictionary<string, int> CountByKind(string owner)
    {
        lock (_lock)
        {
            return _byToken.Values.Where(v => v.Owner == owner)
                .GroupBy(v => v.Resource.Kind).ToDictionary(g => g.Key, g => g.Count());
        }
    }
}
