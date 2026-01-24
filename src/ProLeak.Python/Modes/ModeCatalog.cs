using System;
using System.Collections.Generic;
using System.Linq;
using Python.Runtime;

namespace ProLeak.Python.Modes;

/// <summary>A game mode a plugin registered.</summary>
public sealed class ModeEntry
{
    public ModeEntry(string owner, string name, string title, string description, string image, string map, int players, PyObject? setup)
    {
        Owner = owner;
        Name = name;
        Title = title;
        Description = description;
        Image = image;
        Map = map;
        Players = players;
        Setup = setup;
    }

    public string Id => Owner + ":" + Name;
    public string Owner { get; }
    public string Name { get; }
    public string Title { get; }
    public string Description { get; }
    /// <summary>Its card's picture, as the HUD loads it from its image folder.</summary>
    public string Image { get; }
    public string Map { get; }
    /// <summary>Players a side the mode is made for; 0 when it does not say.</summary>
    public int Players { get; }
    public PyObject? Setup { get; }
}

/// <summary>A server-scope handler a plugin subscribed, used while its mode runs.</summary>
public sealed class ModeHandler
{
    public ModeHandler(long id, string owner, string eventName, bool pre, int priority, PyObject fn)
    {
        Id = id;
        Owner = owner;
        Event = eventName;
        Pre = pre;
        Priority = priority;
        Fn = fn;
    }

    public long Id { get; }
    public string Owner { get; }
    public string Event { get; }
    public bool Pre { get; }
    public int Priority { get; }
    public PyObject Fn { get; }
}

/// <summary>The modes plugins registered, and their server-scope handlers, by plugin.</summary>
public sealed class ModeCatalog
{
    public const string ClassicId = "proleak:classic";
    private readonly List<ModeEntry> _modes = new();
    private readonly List<ModeHandler> _handlers = new();
    private long _ids;

    public IReadOnlyList<ModeEntry> Modes => _modes;

    public const string DefaultImage = "play/Custom.png";

    public ModeEntry Register(string owner, string name, string title, string description, string image, string map, int players, PyObject? setup)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description)) { throw new ArgumentException("a mode needs a title and a description"); }
        if (string.IsNullOrEmpty(name) || name.Any(c => !(char.IsLetterOrDigit(c) || c == '_' || c == '-')))
        {
            throw new ArgumentException($"a mode's name is letters, digits, '_' and '-': '{name}'", nameof(name));
        }
        if (_modes.Any(m => m.Owner == owner && m.Name == name)) { throw new ArgumentException($"{owner} already has a mode '{name}'", nameof(name)); }
        var entry = new ModeEntry(owner, name, title, description, string.IsNullOrEmpty(image) ? DefaultImage : image, map, Math.Max(0, players), setup);
        _modes.Add(entry);
        return entry;
    }

    public ModeHandler On(string owner, string eventName, bool pre, int priority, PyObject fn)
    {
        var handler = new ModeHandler(++_ids, owner, eventName, pre, priority, fn);
        _handlers.Add(handler);
        return handler;
    }

    public void Off(long handler) => _handlers.RemoveAll(h => h.Id == handler);

    public void Forget(string owner, string name) => _modes.RemoveAll(m => m.Owner == owner && m.Name == name);

    public IReadOnlyList<ModeHandler> HandlersOf(string owner) => _handlers.Where(h => h.Owner == owner).ToList();

    /// <summary>A mode by its id (<c>owner:name</c>), or by its name among the caller's own.</summary>
    public ModeEntry? Find(string name, string? caller) =>
        _modes.FirstOrDefault(m => m.Id == name) ?? (caller == null ? null : _modes.FirstOrDefault(m => m.Owner == caller && m.Name == name));
}
