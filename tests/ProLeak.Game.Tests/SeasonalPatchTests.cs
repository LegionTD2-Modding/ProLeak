using System.Reflection;
using ProLeak.Game.LocalServer;
using Xunit;

namespace ProLeak.Game.Tests;

// The map's seasonal decorations stay hidden in a local game unless local_seasonal is set.
public class SeasonalPatchTests
{
    private static bool _hidden;

    // HarmonyX cannot patch inside the .NET 10 test host, so the body is called as Harmony would call it.
    private static bool Shown(bool asked)
    {
        var body = typeof(SeasonalPatch).GetMethod("Show", BindingFlags.NonPublic | BindingFlags.Static)!;
        var args = new object?[] { body, asked };
        body.Invoke(null, args);
        return Assert.IsType<bool>(args[1]);
    }

    [Fact]
    public void ALocalGameHidesTheDecorationsAndAnyOtherGameShowsThemAsAsked()
    {
        SeasonalPatch.Hidden = () => _hidden;
        _hidden = true;
        Assert.False(Shown(true));
        Assert.False(Shown(false));
        _hidden = false;
        Assert.True(Shown(true));
        Assert.False(Shown(false));
    }
}
