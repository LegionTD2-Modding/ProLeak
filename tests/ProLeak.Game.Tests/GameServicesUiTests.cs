using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;

namespace ProLeak.Game.Tests;

// ProLeak sends the page its game menu background while it starts, before the plugin has finished
// wiring the game's services: the services take the page's send when they are made, so that first
// message reaches the page. Loads ProLeak.Game against the installed game; on CI (no game) it only
// checks that CI is set.
public class GameServicesUiTests
{
    [Fact]
    public void AMessageSentStraightAfterTheServicesAreMadeReachesThePage()
    {
        var game = Environment.GetEnvironmentVariable("LTD2_DIR") ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share/Steam/steamapps/common/Legion TD 2");
        var managed = Path.Combine(game, "Legion TD 2_Data", "Managed");
        if (!File.Exists(Path.Combine(managed, "Natives.dll")))
        {
            Assert.NotNull(Environment.GetEnvironmentVariable("CI"));
            return;
        }
        var configuration = AppContext.BaseDirectory.Contains($"{Path.DirectorySeparatorChar}Release{Path.DirectorySeparatorChar}") ? "Release" : "Debug";
        var built = Path.Combine(SurfaceCoverageTests.Root(), "src", "ProLeak.Game", "bin", configuration, "netstandard2.1", "ProLeak.Game.dll");
        var nuget = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        var context = new SurfaceCoverageTests.GameFirst(managed, Path.GetDirectoryName(built)!, nuget);
        try
        {
            var services = context.LoadFromAssemblyPath(built).GetType("ProLeak.Game.GameServices", throwOnError: true)!;
            var make = services.GetConstructor(new[] { typeof(Action<string>) });
            Assert.True(make != null, "GameServices takes the page's send when it is made");
            var sent = new List<string>();
            var made = make!.Invoke(new object?[] { new Action<string>(sent.Add) });
            services.GetMethod("UiSend")!.Invoke(made, new object[] { "{\"op\":\"gamemenu.backdrop\"}" });
            Assert.Equal(new[] { "{\"op\":\"gamemenu.backdrop\"}" }, sent);
            // Without a UI, nothing is sent and nothing fails.
            services.GetMethod("UiSend")!.Invoke(make.Invoke(new object?[] { null }), new object[] { "{}" });
        }
        finally
        {
            context.Unload();
        }
    }
}
