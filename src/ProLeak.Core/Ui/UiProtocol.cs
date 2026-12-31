using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ProLeak.Core.Text;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ProLeak.Core.Ui;

public sealed class UiIncoming
{
    public UiIncoming(string op, string owner, string json)
    {
        Op = op;
        Owner = owner;
        Json = json;
    }

    public string Op { get; }

    /// <summary>Plugin id or "core"; empty for "ready" and "postgame.reopen".</summary>
    public string Owner { get; }
    public string Json { get; }
}

/// <summary>Checks every message between the game's page and ProLeak. JSON is parsed with YamlDotNet (JSON is YAML).</summary>
public static class UiProtocol
{
    /// <summary>The largest message the game's page may send ProLeak.</summary>
    public const int MaxMessageBytes = 65536;

    /// <summary>
    /// The largest message ProLeak or a plugin may send the game's page: a whole page (the Mods
    /// menu with its tabs) goes as one.
    /// </summary>
    public const int MaxOutgoingBytes = 1 << 20;

    private static readonly Regex Owner = new("^(core|[a-z0-9]+([.-][a-z0-9]+)*)/[A-Za-z0-9_./:-]{1,120}$", RegexOptions.CultureInvariant);

    // Incoming op -> id fields that must agree on one owner.
    private static readonly Dictionary<string, string[]> In = new(StringComparer.Ordinal)
    {
        ["ready"] = Array.Empty<string>(),
        ["postgame.reopen"] = Array.Empty<string>(),
        ["playback.control"] = new[] { "id" },
        ["menu.click"] = new[] { "id" },
        ["event"] = new[] { "page", "wid" },
        ["key.mouse"] = new[] { "page", "wid" },
        ["popup.result"] = new[] { "id" },
        ["page.closed"] = new[] { "page" },
        ["page.shown"] = new[] { "page" },
        ["fit"] = new[] { "page" },
        ["js"] = new[] { "id" },
        ["unitmenu.pick"] = new[] { "id" },
        ["modes.play"] = new[] { "id" },
        ["modes.want"] = new[] { "id" },
        ["modes.ask_install"] = new[] { "id" },
        ["lobby.party.act"] = new[] { "id" },
        ["history.watch"] = new[] { "id" },
        ["history.share"] = new[] { "id" },
        ["overview.hover"] = new[] { "id" },
        ["overview.go"] = new[] { "id" },
        ["overview.point"] = new[] { "id" },
        ["waves.cheat"] = new[] { "id" },
        ["bar.open"] = new[] { "id" },
        ["bar.tip"] = new[] { "id" },
        ["bar.pick"] = new[] { "id" },
        ["waves.signal"] = new[] { "id" },
        ["waves.hover"] = new[] { "id" },
        ["chat.muted"] = new[] { "id" },
        ["tooltip.shown"] = new[] { "id" },
        ["tooltip.hidden"] = new[] { "id" },
        ["profile.shown"] = new[] { "id" },
        ["profile.hidden"] = new[] { "id" },
        ["loading.player_shown"] = new[] { "id" },
        ["cursor.point"] = new[] { "id" },
        ["cameras.tune"] = new[] { "id" },
        ["gamemenu.through"] = new[] { "id" },
        ["hud.click"] = new[] { "id" },
        ["hud.spell"] = new[] { "id" },
        ["core.restart"] = new[] { "id" },
    };

    // Outgoing op -> id fields (dotted paths) that must start with the sender.
    private static readonly Dictionary<string, string[]> Out = new(StringComparer.Ordinal)
    {
        ["menu.add"] = new[] { "item.id" },
        ["menu.remove"] = new[] { "id" },
        ["page.set"] = new[] { "id" },
        ["page.open"] = new[] { "id" },
        ["page.remove"] = new[] { "id" },
        ["widget.update"] = new[] { "page", "wid" },
        ["popup"] = new[] { "id" },
        ["popup.remove"] = new[] { "id" },
        ["toast"] = Array.Empty<string>(),
        ["panel.set"] = new[] { "id" },
        ["panel.remove"] = new[] { "id" },
        ["panel.send"] = new[] { "id" },
        ["script.load"] = new[] { "id" },
        ["script.unload"] = new[] { "id" },
        ["unitmenu.open"] = new[] { "id" },
        ["logo.loading"] = new[] { "id" },
        ["loading"] = new[] { "id" },
        ["playback.bar"] = new[] { "id" },
        ["modes.cards"] = new[] { "id" },
        ["lobby.party"] = new[] { "id" },
        ["history.recordings"] = new[] { "id" },
        ["stickers.donors"] = new[] { "id" },
        ["gamemenu.backdrop"] = new[] { "id" },
        ["overview.shown"] = new[] { "id" },
        ["overview.layout"] = new[] { "id" },
        ["overview.hover"] = new[] { "id" },
        ["overview.players"] = new[] { "id" },
        ["overview.waves"] = new[] { "id" },
        ["overview.key"] = new[] { "id" },
        ["board.set"] = new[] { "id" },
        ["board.remove"] = new[] { "id" },
        ["waves.set"] = new[] { "id" },
        ["waves.debug"] = new[] { "id" },
        ["waves.looks"] = new[] { "id" },
        ["waves.vote"] = new[] { "id" },
        ["hud.king_bar"] = new[] { "id" },
        ["hud.end_line"] = new[] { "id" },
        ["hud.buttons"] = new[] { "id" },
        ["hud.objectives"] = new[] { "id" },
        ["hud.hide"] = new[] { "id" },
        ["hud.screen"] = new[] { "id" },
        ["hud.ready"] = new[] { "id" },
        ["hud.cooldowns"] = new[] { "id" },
        ["hud.unit_spells"] = new[] { "id" },
        ["hud.end_banner"] = new[] { "id" },
        ["hud.continuous"] = new[] { "id" },
        ["hud.announce"] = new[] { "id" },
        ["hud.image_popup"] = new[] { "id" },
        ["hud.left"] = new[] { "id" },
        ["menu.go"] = new[] { "id" },
        ["tooltip.extend"] = new[] { "id" },
        ["tooltip.detailed"] = new[] { "id" },
        ["bar.units"] = new[] { "id" },
        ["bar.tip"] = new[] { "id" },
        ["bar.close"] = new[] { "id" },
    };

    /// <summary>The ops the game's page may send ProLeak.</summary>
    public static IReadOnlyCollection<string> IncomingOps => In.Keys;

    [ThreadStatic] private static string? _lastRefusal;

    public static string? LastRefusal => _lastRefusal;

    public static UiIncoming? Incoming(string json)
    {
        var map = Parse(json, MaxMessageBytes, out var reason);
        if (map == null) { return Refuse(reason); }
        var op = Scalar(map, "op");
        if (op == null || !In.TryGetValue(op, out var fields)) { return Refuse($"unknown op '{op}'"); }
        string? owner = null;
        foreach (var f in fields)
        {
            var v = Scalar(map, f);
            if (v == null || !Owner.IsMatch(v)) { return Refuse($"{op}: bad {f}"); }
            var o = v.Substring(0, v.IndexOf('/'));
            if (owner != null && owner != o) { return Refuse($"{op}: ids of two owners"); }
            owner = o;
        }
        return new UiIncoming(op, owner ?? "", json);
    }

    public static string? CheckOutgoing(string sender, string json)
    {
        var map = Parse(json, MaxOutgoingBytes, out var reason);
        if (map == null) { return reason; }
        var op = Scalar(map, "op");
        if (op == null || !Out.TryGetValue(op, out var fields)) { return $"unknown op '{op}'"; }
        foreach (var path in fields)
        {
            var v = Path(map, path);
            if (v == null || !Owner.IsMatch(v) || !v.StartsWith(sender + "/", StringComparison.Ordinal))
            {
                return $"{op}: {path} must start with '{sender}/'";
            }
        }
        return null;
    }

    /// <summary>
    /// A plugin's hidden HUD parts (op hud.hide, sent after <see cref="CheckOutgoing"/> passed it):
    /// its id and the parts named, or null for any other message.
    /// </summary>
    public static (string Id, IReadOnlyList<string> Parts)? HudHide(string json)
    {
        var map = Parse(json, MaxOutgoingBytes, out _);
        if (map == null || Scalar(map, "op") != "hud.hide" || Scalar(map, "id") is not { } id) { return null; }
        var parts = map.Children.TryGetValue(new YamlScalarNode("parts"), out var node) && node is YamlSequenceNode list
            ? list.Children.OfType<YamlScalarNode>().Select(n => n.Value ?? "").ToList()
            : new List<string>();
        return (id, parts);
    }

    private static UiIncoming? Refuse(string reason)
    {
        _lastRefusal = reason;
        return null;
    }

    private static YamlMappingNode? Parse(string json, int most, out string reason)
    {
        reason = "";
        if (json.Length > most)
        {
            reason = $"message too large ({json.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)} characters, at most {most.ToString(System.Globalization.CultureInfo.InvariantCulture)})";
            return null;
        }
        var shape = JsonShape.Check(json);
        if (shape != null) { reason = "not JSON: " + shape; return null; }
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(json));
            if (stream.Documents.FirstOrDefault()?.RootNode is YamlMappingNode m) { return m; }
            reason = "not a JSON object";
        }
        catch (YamlException e)
        {
            reason = "not JSON: " + e.Message;
        }
        return null;
    }

    private static string? Scalar(YamlMappingNode m, string key) =>
        m.Children.TryGetValue(new YamlScalarNode(key), out var v) ? (v as YamlScalarNode)?.Value : null;

    private static string? Path(YamlMappingNode m, string dotted)
    {
        var parts = dotted.Split('.');
        YamlNode? node = m;
        foreach (var p in parts)
        {
            if (node is not YamlMappingNode mm || !mm.Children.TryGetValue(new YamlScalarNode(p), out node)) { return null; }
        }
        return (node as YamlScalarNode)?.Value;
    }
}
