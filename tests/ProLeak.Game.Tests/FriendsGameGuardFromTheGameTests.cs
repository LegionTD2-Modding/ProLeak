using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using ProLeak.Core.Drift;
using ProLeak.Game.LocalServer;
using Xunit;

namespace ProLeak.Game.Tests;

public class FriendsGameGuardFromTheGameTests
{
    // Harmony hands the connect guard the game's arguments by their names.
    [Fact]
    public void TheConnectGuardNamesTheGamesArguments()
    {
        var game = Environment.GetEnvironmentVariable("LTD2_DIR") ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share/Steam/steamapps/common/Legion TD 2");
        var managed = Path.Combine(game, "Legion TD 2_Data", "Managed");
        if (!File.Exists(Path.Combine(managed, "Assembly-CSharp.dll")))
        {
            Assert.NotNull(Environment.GetEnvironmentVariable("CI"));
            return;
        }
        // The guard's own signature names a Natives type, which the tests do not ship.
        Func<AssemblyLoadContext, AssemblyName, Assembly?> natives = (c, name) =>
            name.Name == "Natives" ? c.LoadFromAssemblyPath(Path.Combine(managed, "Natives.dll")) : null;
        AssemblyLoadContext.Default.Resolving += natives;
        var body = typeof(FriendsGameGuard).GetMethod("Connect", BindingFlags.NonPublic | BindingFlags.Static)!;
        var context = new AssemblyLoadContext("friends-guard", isCollectible: true);
        context.Resolving += (c, name) =>
            File.Exists(Path.Combine(managed, name.Name + ".dll")) ? c.LoadFromAssemblyPath(Path.Combine(managed, name.Name + ".dll")) : null;
        try
        {
            var assembly = context.LoadFromAssemblyPath(Path.Combine(managed, "Assembly-CSharp.dll"));
            var target = Surface.Method(Surface.TypeIn(assembly, "local-server.multiplayer.connect")!, "local-server.multiplayer.connect")!;
            var named = target.GetParameters().Select(p => p.Name).ToList();
            Assert.All(body.GetParameters().Skip(1).Select(p => p.Name), n => Assert.Contains(n, named));
            var messages = context.LoadFromAssemblyPath(Path.Combine(managed, "Natives.dll"));
            foreach (var read in new[] { "local-server.sync-controller.read", "local-server.force-sync-player.read", "local-server.welcome.read" })
            {
                Assert.NotNull(Surface.Method(Surface.TypeIn(messages, read)!, read));
            }
        }
        finally
        {
            context.Unload();
            AssemblyLoadContext.Default.Resolving -= natives;
        }
    }
}
