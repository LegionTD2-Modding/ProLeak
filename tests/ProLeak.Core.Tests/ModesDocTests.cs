using System;
using System.IO;
using System.Linq;
using ProLeak.Core.Modes;
using Xunit;

namespace ProLeak.Core.Tests;

// The modes page names every server event, system, policy and chat command the server has.
public class ModesDocTests
{
    private static string Page()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "ProLeak.slnx"))) { dir = dir.Parent; }
        return File.ReadAllText(Path.Combine(dir!.FullName, "docs", "modes.md"));
    }

    [Fact]
    public void ThePageNamesEveryServerEventSystemAndPolicy()
    {
        var page = Page();
        var names = ServerEvents.Registry().All.Select(s => s.Name)
            .Concat(ModeSystems.Names)
            .Concat(ModePolicies.BySystem.SelectMany(kv => kv.Value));
        Assert.Equal(Array.Empty<string>(), names.Where(n => !page.Contains("`" + n + "`")).ToArray());
    }

    [Fact]
    public void ThePageNamesEveryChatCommand() =>
        Assert.Equal(Array.Empty<string>(), ModeCommands.Names.Where(n => !Page().Contains("`-" + n)).ToArray());
}
