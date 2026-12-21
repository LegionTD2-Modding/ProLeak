using System;
using System.Collections.Generic;
using System.Linq;
using Python.Runtime;

namespace ProLeak.Python.Modes;

/// <summary>
/// A mode's card on the game's Solo &amp; Co-op screen: its title and subtitle, its picture, the
/// tooltip shown over it, the hue its hover glow takes, and the link under it with the text it
/// opens.
/// </summary>
public sealed class ModeCard
{
    public ModeCard(string title, string subtitle, string image = "", string tooltip = "", double? hue = null, string info = "", string infoPopup = "")
    {
        Title = title;
        Subtitle = subtitle;
        Image = image;
        Tooltip = tooltip;
        Hue = hue;
        Info = info;
        InfoPopup = infoPopup;
    }

    public string Title { get; }
    public string Subtitle { get; }
    /// <summary>Its picture, as the HUD loads it from its image folder; empty for the default.</summary>
    public string Image { get; }
    /// <summary>Shown over the card while the pointer is on it; empty for none.</summary>
    public string Tooltip { get; }
    /// <summary>The hue of its hover glow in degrees (0 to 360); null for the default purple.</summary>
    public double? Hue { get; }
    /// <summary>The link under the card; empty for none.</summary>
    public string Info { get; }
    /// <summary>The text the link opens in a popup.</summary>
    public string InfoPopup { get; }

    /// <summary>Why the card cannot show, or null.</summary>
    public string? Problem()
    {
        if (string.IsNullOrWhiteSpace(Title) || string.IsNullOrWhiteSpace(Subtitle)) { return "a mode needs a title and a subtitle"; }
        if (Hue is { } h && (double.IsNaN(h) || h < 0 || h > 360)) { return $"a mode's hue is 0 to 360 degrees, got {h}"; }
        if (!string.IsNullOrWhiteSpace(Info) && string.IsNullOrWhiteSpace(InfoPopup)) { return "a mode's info link needs the info_popup it opens"; }
        if (string.IsNullOrWhiteSpace(Info) && !string.IsNullOrWhiteSpace(InfoPopup)) { return "a mode's info_popup needs the info link that opens it"; }
        return null;
    }
}

/// <summary>A game mode a plugin registered.</summary>
public sealed class ModeEntry
{
    public ModeEntry(string owner, string name, ModeCard card, string map, int players, PyObject? setup, PyObject? seat = null)
    {
        Seat = seat;
        Owner = owner;
        Name = name;
        Card = card;
        Map = map;
        Players = players;
        Setup = setup;
    }

    public string Id => Owner + ":" + Name;
    public string Owner { get; }
    public string Name { get; }
    public ModeCard Card { get; }
    public string Title => Card.Title;
    public string Map { get; }
    /// <summary>Players a side the mode is made for; 0 when it does not say.</summary>
    public int Players { get; }
    public PyObject? Setup { get; }
    /// <summary>The mode's seat function, as its runner (lobby JSON in, lanes JSON out); null when its setup sets the lanes.</summary>
    public PyObject? Seat { get; }
    /// <summary>The game's sounds, models and effects the mode uses, loaded as its server starts.</summary>
    public IReadOnlyList<string> Assets { get; set; } = Array.Empty<string>();
    /// <summary>Whether its games are recorded when Record games is on; ProLeak's own copy of the game is.</summary>
    public bool Record { get; set; }
    /// <summary>The options its settings window shows before the game; none opens no window.</summary>
    public ProLeak.Core.Modes.ModeOptions Options { get; set; } = ProLeak.Core.Modes.ModeOptions.None;
    /// <summary>Picks the map from the options' values (their JSON in, a map name out); null when <see cref="Map"/> is fixed.</summary>
    public PyObject? MapFn { get; set; }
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

    /// <summary>The picture of a card that has none: ProLeak's helmet, lit part by part.</summary>
    public const string DefaultImage = "../../proleak/mode-card.gif";

    /// <summary>The ProLeak Local card's picture: the helmet lit part by part on its dark card art.</summary>
    public const string ClassicImage = "../../proleak/classic-card.gif";

    public ModeEntry Register(string owner, string name, ModeCard card, string map, int players, PyObject? setup, PyObject? seat = null)
    {
        if (card.Problem() is { } problem) { throw new ArgumentException(problem, nameof(card)); }
        if (string.IsNullOrEmpty(name) || name.Any(c => !(char.IsLetterOrDigit(c) || c == '_' || c == '-')))
        {
            throw new ArgumentException($"a mode's name is letters, digits, '_' and '-': '{name}'", nameof(name));
        }
        if (_modes.Any(m => m.Owner == owner && m.Name == name)) { throw new ArgumentException($"{owner} already has a mode '{name}'", nameof(name)); }
        var shown = string.IsNullOrEmpty(card.Image) ? new ModeCard(card.Title, card.Subtitle, DefaultImage, card.Tooltip, card.Hue, card.Info, card.InfoPopup) : card;
        var entry = new ModeEntry(owner, name, shown, map, Math.Max(0, players), setup, seat);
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
