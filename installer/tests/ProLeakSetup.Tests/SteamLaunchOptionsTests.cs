using System;
using System.IO;
using ProLeakSetup.Core;
using Xunit;

namespace ProLeakSetup.Tests;

public class SteamLaunchOptionsTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "proleak-launch-" + Guid.NewGuid().ToString("N"));

    public SteamLaunchOptionsTests() => Directory.CreateDirectory(_home);

    public void Dispose() => Directory.Delete(_home, true);

    // A localconfig.vdf as Steam writes it, with the game's entry holding `game` (null: no entry).
    private static string Config(string? game, string otherApp = "\t\t\t\t\t\"220\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"LaunchOptions\"\t\t\"-novid\"\n\t\t\t\t\t}\n") =>
        "\"UserLocalConfigStore\"\n{\n\t\"Software\"\n\t{\n\t\t\"Valve\"\n\t\t{\n\t\t\t\"Steam\"\n\t\t\t{\n\t\t\t\t\"apps\"\n\t\t\t\t{\n"
        + otherApp
        + (game == null ? "" : "\t\t\t\t\t\"469600\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"Playtime\"\t\t\"72214\"\n" + game + "\t\t\t\t\t}\n")
        + "\t\t\t\t}\n\t\t\t}\n\t\t}\n\t}\n}\n";

    private static string Line(string value) => "\t\t\t\t\t\t\"LaunchOptions\"\t\t\"" + value + "\"\n";

    [Fact]
    public void TheOverrideJoinsWhateverOptionsTheGameHas()
    {
        Assert.Equal("WINEDLLOVERRIDES=\"winhttp=n,b\" %command%", SteamLaunchOptions.With(null));
        Assert.Equal("WINEDLLOVERRIDES=\"winhttp=n,b\" %command%", SteamLaunchOptions.With("  "));
        Assert.Equal("WINEDLLOVERRIDES=\"winhttp=n,b\" %command% -dev", SteamLaunchOptions.With("WINEDLLOVERRIDES=\"winhttp=n,b\" %command% -dev"));
        Assert.Equal("WINEDLLOVERRIDES=\"dxgi=n;winhttp=n,b\" %command%", SteamLaunchOptions.With("WINEDLLOVERRIDES=\"dxgi=n\" %command%"));
        Assert.Equal("WINEDLLOVERRIDES=\"winhttp=n,b\" gamemoderun %command%", SteamLaunchOptions.With("gamemoderun %command%"));
        Assert.Equal("WINEDLLOVERRIDES=\"winhttp=n,b\" %command% -windowed", SteamLaunchOptions.With("-windowed"));
    }

    [Fact]
    public void TheOverrideLeavesAndTheOtherOptionsStay()
    {
        Assert.Equal("", SteamLaunchOptions.Without(SteamLaunchOptions.Wanted));
        Assert.Equal("", SteamLaunchOptions.Without(""));
        Assert.Equal("gamemoderun %command%", SteamLaunchOptions.Without("WINEDLLOVERRIDES=\"winhttp=n,b\" gamemoderun %command%"));
        Assert.Equal("WINEDLLOVERRIDES=\"dxgi=n\" %command%", SteamLaunchOptions.Without("WINEDLLOVERRIDES=\"dxgi=n;winhttp=n,b\" %command%"));
        Assert.Equal("%command% -windowed", SteamLaunchOptions.Without("WINEDLLOVERRIDES=\"winhttp=n,b\" %command% -windowed"));
        Assert.Equal("PROTON_LOG=1 %command%", SteamLaunchOptions.Without("PROTON_LOG=1 WINEDLLOVERRIDES=\"winhttp=n,b\" %command%"));
        Assert.Equal("gamemoderun %command%", SteamLaunchOptions.Without("gamemoderun %command%"));
        // Each option the override joined comes back out.
        foreach (var options in new[] { "gamemoderun %command%", "WINEDLLOVERRIDES=\"dxgi=n\" %command%", "" })
        {
            Assert.Equal(options, SteamLaunchOptions.Without(SteamLaunchOptions.With(options)));
        }
    }

    [Fact]
    public void TheGamesOptionsAreSetWhereSteamKeepsThemAndNothingElseMoves()
    {
        var before = Config(Line("gamemoderun %command%"));
        var after = SteamLaunchOptions.Set(before)!;
        Assert.Equal(before.Replace("\"gamemoderun %command%\"", "\"WINEDLLOVERRIDES=\\\"winhttp=n,b\\\" gamemoderun %command%\""), after);
        Assert.Equal("WINEDLLOVERRIDES=\"winhttp=n,b\" gamemoderun %command%", SteamLaunchOptions.Current(after));
        // The other game keeps its own.
        Assert.Contains("\"-novid\"", after);
    }

    [Fact]
    public void AnEntryWithoutOptionsGetsALineOfItsOwn()
    {
        var after = SteamLaunchOptions.Set(Config(""))!;
        Assert.Contains("\t\t\t\t\t\t\"Playtime\"\t\t\"72214\"\n\t\t\t\t\t\t\"LaunchOptions\"\t\t\"WINEDLLOVERRIDES=\\\"winhttp=n,b\\\" %command%\"\n\t\t\t\t\t}\n", after);
        Assert.Equal(SteamLaunchOptions.Wanted, SteamLaunchOptions.Current(after));
    }

    [Fact]
    public void AConfigWithoutTheGameIsLeftAlone()
    {
        Assert.Null(SteamLaunchOptions.Current(Config(null)));
        Assert.Null(SteamLaunchOptions.Set(Config(null)));
        // Keys Steam writes in another case still lead to the game.
        Assert.Equal("", SteamLaunchOptions.Current(Config("").Replace("\"Valve\"", "\"valve\"").Replace("\"Steam\"", "\"steam\"")));
    }

    private string Account(string id, string text)
    {
        var dir = Path.Combine(_home, ".local", "share", "Steam", "userdata", id, "config");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "localconfig.vdf");
        File.WriteAllText(file, text);
        return file;
    }

    [Fact]
    public void WithSteamOpenNothingIsWrittenAndClosedEveryAccountGetsIt()
    {
        var played = Account("111", Config(Line("")));
        var other = Account("222", Config(null));
        var before = File.ReadAllText(played);
        Assert.False(SteamLaunchOptions.AlreadySet(_home));
        Assert.Equal(SteamLaunchOptions.Outcome.SteamRunning, SteamLaunchOptions.Apply(_home, steamRunning: true));
        Assert.Equal(before, File.ReadAllText(played));
        Assert.False(File.Exists(played + SteamLaunchOptions.BackupSuffix));

        Assert.Equal(SteamLaunchOptions.Outcome.Changed, SteamLaunchOptions.Apply(_home, steamRunning: false));
        Assert.Equal(SteamLaunchOptions.Wanted, SteamLaunchOptions.Current(File.ReadAllText(played)));
        Assert.Equal(before, File.ReadAllText(played + SteamLaunchOptions.BackupSuffix));
        Assert.Equal(Config(null), File.ReadAllText(other));
        Assert.True(SteamLaunchOptions.AlreadySet(_home));
        Assert.Equal(SteamLaunchOptions.Outcome.Unchanged, SteamLaunchOptions.Apply(_home, steamRunning: true));
    }

    [Fact]
    public void RemovingWaitsForSteamToCloseAndGivesTheOtherOptionsBack()
    {
        var played = Account("111", Config(Line("WINEDLLOVERRIDES=\\\"winhttp=n,b\\\" gamemoderun %command%")));
        var before = File.ReadAllText(played);
        Assert.Equal(SteamLaunchOptions.Outcome.SteamRunning, SteamLaunchOptions.Remove(_home, steamRunning: true));
        Assert.Equal(before, File.ReadAllText(played));

        Assert.Equal(SteamLaunchOptions.Outcome.Changed, SteamLaunchOptions.Remove(_home, steamRunning: false));
        Assert.Equal(Config(Line("gamemoderun %command%")), File.ReadAllText(played));
        Assert.Equal(before, File.ReadAllText(played + SteamLaunchOptions.BackupSuffix));
        Assert.Equal(SteamLaunchOptions.Outcome.Unchanged, SteamLaunchOptions.Remove(_home, steamRunning: true));
    }

    [Fact]
    public void AnEntryWithoutOptionsHasNothingToRemove()
    {
        var played = Account("111", Config(""));
        Assert.Equal(SteamLaunchOptions.Outcome.Unchanged, SteamLaunchOptions.Remove(_home, steamRunning: false));
        Assert.Equal(Config(""), File.ReadAllText(played));
        Assert.False(File.Exists(played + SteamLaunchOptions.BackupSuffix));
    }

    [Fact]
    public void WithoutAnAccountThatPlayedTheGameThereIsNothingToSet()
    {
        Assert.Equal(SteamLaunchOptions.Outcome.NoEntry, SteamLaunchOptions.Apply(_home, steamRunning: false));
        Account("111", Config(null));
        Assert.Equal(SteamLaunchOptions.Outcome.NoEntry, SteamLaunchOptions.Apply(_home, steamRunning: false));
        Assert.False(SteamLaunchOptions.AlreadySet(_home));
    }

    [Fact]
    public void AnAccountSeenThroughTwoSteamFoldersIsCountedOnce()
    {
        Account("111", Config(Line("")));
        Directory.CreateDirectory(Path.Combine(_home, ".steam"));
        Directory.CreateSymbolicLink(Path.Combine(_home, ".steam", "steam"), Path.Combine(_home, ".local", "share", "Steam"));
        Assert.Single(SteamLaunchOptions.ConfigFiles(_home));
    }
}
