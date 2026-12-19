using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ProLeak.Core.Lobby;

/// <summary>A player's team in the lobby: Red is the west (slots 1 to 4), Blue the east.</summary>
public enum Team
{
    None,
    Red,
    Blue,
}

/// <summary>What a lobby member is doing.</summary>
public enum MemberState
{
    Menu,
    Busy,
    Installing,
    Game,
}

/// <summary>A plugin a member holds: its id, version, and whether it is a hand-installed or developer copy.</summary>
public sealed class PluginHeld
{
    public PluginHeld(string id, string version, bool dev)
    {
        Id = id;
        Version = version;
        Dev = dev;
    }

    public string Id { get; }
    public string Version { get; }
    public bool Dev { get; }
}

/// <summary>How lobby and member data values are written and read.</summary>
public static class MemberData
{
    /// <summary>A member's plugin list stays under Steam's 8192-byte value limit.</summary>
    public const int MostPluginBytes = 8000;

    private const char DevMark = '*';

    /// <summary><c>id@version</c> each, a developer copy marked <c>*</c>, comma-separated; cut at a whole entry.</summary>
    public static string WritePlugins(IEnumerable<PluginHeld> plugins)
    {
        var text = new StringBuilder();
        foreach (var p in plugins)
        {
            var entry = p.Id + "@" + p.Version + (p.Dev ? DevMark.ToString() : "");
            var bytes = Encoding.UTF8.GetByteCount(text.ToString()) + Encoding.UTF8.GetByteCount(entry) + (text.Length > 0 ? 1 : 0);
            if (bytes > MostPluginBytes) { break; }
            if (text.Length > 0) { text.Append(','); }
            text.Append(entry);
        }
        return text.ToString();
    }

    /// <summary>The plugins of <see cref="WritePlugins"/>; broken entries are skipped.</summary>
    public static IReadOnlyList<PluginHeld> ReadPlugins(string text)
    {
        var held = new List<PluginHeld>();
        foreach (var entry in text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var at = entry.IndexOf('@');
            if (at <= 0 || at == entry.Length - 1) { continue; }
            var version = entry.Substring(at + 1);
            var dev = version.EndsWith(DevMark.ToString(), StringComparison.Ordinal);
            if (dev) { version = version.Substring(0, version.Length - 1); }
            if (version.Length == 0) { continue; }
            held.Add(new PluginHeld(entry.Substring(0, at), version, dev));
        }
        return held;
    }

    public static string WriteTeam(Team team) => team switch
    {
        Team.Red => "red",
        Team.Blue => "blue",
        _ => "",
    };

    public static Team ReadTeam(string text) => text switch
    {
        "red" => Team.Red,
        "blue" => Team.Blue,
        _ => Team.None,
    };

    public static string WriteState(MemberState state) => state switch
    {
        MemberState.Busy => "busy",
        MemberState.Installing => "installing",
        MemberState.Game => "game",
        _ => "menu",
    };

    public static MemberState ReadState(string text) => text switch
    {
        "busy" => MemberState.Busy,
        "installing" => MemberState.Installing,
        "game" => MemberState.Game,
        _ => MemberState.Menu,
    };

    public static string WriteIds(IEnumerable<ulong> ids) => string.Join(",", ids.Select(i => i.ToString(CultureInfo.InvariantCulture)));

    /// <summary>The Steam ids of <see cref="WriteIds"/>; anything not a nonzero id is skipped.</summary>
    public static IReadOnlyList<ulong> ReadIds(string text) =>
        text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => ulong.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0UL)
            .Where(id => id != 0)
            .ToList();
}
