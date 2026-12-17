using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using ProLeak.Core.Curated;
using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Game.Tests;

// A request a plugin may edit carries a check, and the check names the game code it copies so a
// game update flags it (tools/game-update.py reads the same comments).
public class RequestSourcesTests
{
    private static readonly Regex CheckClass = new(@"^\s*(?:\w+\s+)*class\s+(\w+)\s*:\s*RequestCheck\b");
    private static readonly Regex Marker = new(@"^\s*// game-sources (.*)$");
    private static readonly Regex Events = new(@"^\s*// events: (.*)$");

    private static HashSet<string> RequestMessages() =>
        File.ReadAllLines(Path.Combine(Root(), "refs", "messages.tsv"))
            .Where(l => l.Length > 0 && !l.StartsWith('#'))
            .Select(l => l.Split('\t'))
            .Where(p => p[1] == MessageSchema.ClientToServerTag.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Select(p => p[0].Substring(p[0].LastIndexOf('.') + 1))
            .ToHashSet();

    private static HashSet<string> GameClasses()
    {
        using var types = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root(), "refs", "types.json")));
        return types.RootElement.GetProperty("types").EnumerateObject()
            .Select(t => t.Name.Split('.', '+').Last())
            .ToHashSet();
    }

    private static IEnumerable<string> CheckFiles() =>
        Directory.GetFiles(Path.Combine(Root(), "src", "ProLeak.Core", "Requests"), "*Checks.cs");

    private static string Root()
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "versions.yml"))) { dir = dir.Parent; }
        return dir?.FullName ?? throw new DirectoryNotFoundException("versions.yml not found");
    }

    private static IEnumerable<string> List(string names) => names.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0);

    [Fact]
    public void EveryEditableRequestHasACheckWithSources()
    {
        var requests = RequestMessages();
        Assert.Contains("HireMessage", requests);
        var mapped = CuratedEvents.Mappings.Where(m => requests.Contains(m.MessageName)).ToList();
        Assert.NotEmpty(mapped);
        foreach (var m in mapped)
        {
            var editable = CuratedEvents.Specs.Single(s => s.Name == m.Event).Fields.Any(f => f.Editable);
            Assert.True(editable == (m.Check != null), $"{m.Event} from {m.MessageName}: editable {editable}, check {m.Check != null}");
        }

        var classes = GameClasses();
        var listed = new HashSet<string>();
        foreach (var file in CheckFiles())
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (Events.Match(lines[i]) is { Success: true } events) { listed.UnionWith(List(events.Groups[1].Value)); }
                if (Marker.Match(lines[i]) is { Success: true } marker)
                {
                    foreach (var part in marker.Groups[1].Value.Split(';'))
                    {
                        var kind = part.Split(':')[0].Trim();
                        Assert.True(kind is "client" or "hud", $"{Path.GetFileName(file)}:{i + 1}: game-sources kind {kind}");
                        if (kind != "client") { continue; }
                        foreach (var name in List(part.Substring(part.IndexOf(':') + 1)))
                        {
                            Assert.True(classes.Contains(name), $"{Path.GetFileName(file)}:{i + 1}: no game type {name}");
                        }
                    }
                }
                if (CheckClass.Match(lines[i]) is { Success: true } check)
                {
                    var above = lines.Take(i).Reverse().TakeWhile(l => Marker.IsMatch(l) || Events.IsMatch(l)).ToList();
                    Assert.True(above.Any(l => Events.IsMatch(l)), $"{Path.GetFileName(file)}: {check.Groups[1].Value} has no events line above it");
                }
            }
        }
        foreach (var m in mapped.Where(m => m.Check != null))
        {
            Assert.True(listed.Contains(m.Event), $"{m.Event} is checked, but no check names it in an events line");
        }
    }
}
