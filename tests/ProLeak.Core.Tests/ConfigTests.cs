using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Config;
using ProLeak.Core.Manifest;
using Xunit;

namespace ProLeak.Core.Tests;

public class ConfigTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-cfg-" + Guid.NewGuid().ToString("N"));

    public ConfigTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, true);

    private string Write(string name, string text)
    {
        var p = Path.Combine(_dir, name);
        File.WriteAllText(p, text);
        return p;
    }

    [Fact]
    public void MissingCoreConfigGivesDefaults()
    {
        var c = CoreConfig.Load(Path.Combine(_dir, "nope.yml"));
        Assert.False(c.Dev);
        Assert.Equal("!", c.ChatPrefix);
        Assert.Empty(c.Disabled);
        Assert.Equal(Budget.Default, c.BudgetFor("any.plugin"));
        Assert.Empty(c.Warnings);
    }

    [Fact]
    public void ProLeaksOwnCodeHasItsOwnBudgetUnlessSet()
    {
        // The Mods menu reads files on a click (a page of recordings, a debug report): past a plugin's 50 ms.
        Assert.Equal(Budget.Core, CoreConfig.Load(Path.Combine(_dir, "nope.yml")).BudgetFor("core"));
        Assert.True(Budget.Core.HandlerMs > Budget.Default.HandlerMs);
        // A low limit moves what counts as slow, never when a handler is stopped.
        Assert.Equal((2000, 2000, 3000), (new Budget(10, 1).StopMs, Budget.Default.StopMs, new Budget(3000, 1).StopMs));
        var c = CoreConfig.Load(Write("proleak.yml", "budgets:\n  core: {handler_ms: 300}\n"));
        Assert.Equal(new Budget(300, Budget.Default.LoadMs), c.BudgetFor("core"));
    }

    [Fact]
    public void ThePluginsTimeLimitIsEveryPluginsUnlessItsOwnBudgetSetsOne()
    {
        var c = CoreConfig.Load(Write("limit.yml", "plugin_handler_ms: 120\nbudgets:\n  slow.plugin: {load_ms: 5000}\n  quick.plugin: {handler_ms: 20}\n"));
        Assert.Equal(new Budget(120, Budget.Default.LoadMs), c.BudgetFor("other"));
        Assert.Equal(new Budget(120, 5000), c.BudgetFor("slow.plugin"));
        Assert.Equal(new Budget(20, Budget.Default.LoadMs), c.BudgetFor("quick.plugin"));
        Assert.Equal(Budget.Core, c.BudgetFor("core"));
        foreach (var bad in new[] { "9", "501", "50.5", "slow" })
        {
            var refused = CoreConfig.Load(Write("bad-limit.yml", "plugin_handler_ms: " + bad + "\n"));
            Assert.Equal(Budget.Default.HandlerMs, refused.PluginHandlerMs);
            Assert.Contains("plugin_handler_ms: expected a whole number from 10 to 500", refused.Warnings);
        }
        var path = Path.Combine(_dir, "saved-limit.yml");
        c.Save(path);
        var saved = CoreConfig.Load(path);
        Assert.Equal((120, new Budget(120, 5000)), (saved.PluginHandlerMs, saved.BudgetFor("slow.plugin")));
        new CoreConfig().Save(path);
        Assert.DoesNotContain("plugin_handler_ms", File.ReadAllText(path));
    }

    [Fact]
    public void CoreConfigReadsAllKeys()
    {
        var c = CoreConfig.Load(Write("proleak.yml", @"
dev: true
chat_prefix: ""/""
disabled: [a.b, c.d]
budgets:
  slow.plugin: {handler_ms: 200, load_ms: 5000}
"));
        Assert.True(c.Dev);
        Assert.Equal("/", c.ChatPrefix);
        Assert.Equal(new HashSet<string> { "a.b", "c.d" }, c.Disabled);
        Assert.Equal(new Budget(200, 5000), c.BudgetFor("slow.plugin"));
        Assert.Equal(Budget.Default, c.BudgetFor("other"));
    }

    [Fact]
    public void BadCoreKeysFallBackWithWarnings()
    {
        var c = CoreConfig.Load(Write("proleak.yml", "dev: maybe\nchat_prefix: \"\"\nbudgets: {p: {handler_ms: -1}}\nzzz: 1\n"));
        Assert.False(c.Dev);
        Assert.Equal("!", c.ChatPrefix);
        Assert.Equal(Budget.Default, c.BudgetFor("p"));
        Assert.Equal(4, c.Warnings.Count);
    }

    [Fact]
    public void CoreConfigRoundTrips()
    {
        var p = Path.Combine(_dir, "proleak.yml");
        var c = CoreConfig.Load(p);
        c.Disabled.Add("x.y");
        c.Save(p);
        Assert.Contains("x.y", CoreConfig.Load(p).Disabled);
    }

    [Fact]
    public void DistributionOverridesApplyInDevMode()
    {
        var c = CoreConfig.Load(Write("proleak.yml", "dev: true\nauthority: file:///tmp/a.json\nreleases: /tmp/releases\nrelease_key: /tmp/dev.pem\n"));
        Assert.Empty(c.Warnings);
        Assert.Equal("file:///tmp/a.json", c.AuthorityOverride);
        Assert.Equal("/tmp/releases", c.ReleasesOverride);
        Assert.Equal("/tmp/dev.pem", c.ReleaseKeyOverride);
    }

    [Fact]
    public void DistributionOverridesAreIgnoredOutsideDevMode()
    {
        var c = CoreConfig.Load(Write("proleak.yml", "authority: file:///tmp/a.json\nreleases: /tmp/releases\nrelease_key: /tmp/dev.pem\ndev: false\n"));
        Assert.Null(c.AuthorityOverride);
        Assert.Null(c.ReleasesOverride);
        Assert.Null(c.ReleaseKeyOverride);
        Assert.Equal(3, c.Warnings.Count(w => w.Contains("dev mode")));
    }

    [Fact]
    public void DistributionOverridesSurviveASave()
    {
        var p = Write("proleak.yml", "dev: true\nauthority: file:///tmp/a.json\nreleases: /tmp/releases\nrelease_key: /tmp/dev.pem\n");
        var c = CoreConfig.Load(p);
        c.Disabled.Add("x.y");
        c.Save(p);
        var again = CoreConfig.Load(p);
        Assert.Equal("file:///tmp/a.json", again.AuthorityOverride);
        Assert.Equal("/tmp/releases", again.ReleasesOverride);
        Assert.Equal("/tmp/dev.pem", again.ReleaseKeyOverride);
        Assert.DoesNotContain("authority", File.ReadAllText(Write("plain.yml", "")) + SaveFresh());
    }

    private string SaveFresh()
    {
        var p = Path.Combine(_dir, "fresh.yml");
        CoreConfig.Load(p).Save(p);
        return File.ReadAllText(p);
    }

    [Fact]
    public void ASettingAddedAfterASaveIsRead()
    {
        var p = Path.Combine(_dir, "a.b.yml");
        PluginSettingsStore.Save(p, new Dictionary<string, object?> { ["refresh"] = 60L });
        Assert.DoesNotContain("\n...", File.ReadAllText(p));
        File.AppendAllText(p, "channel: \"kidev\"\n");
        Assert.Equal("kidev", PluginSettingsStore.Load(p, Specs).Values["channel"]);
    }

    [Fact]
    public void ALineAddedAfterASaveIsRead()
    {
        var p = Path.Combine(_dir, "proleak.yml");
        CoreConfig.Load(p).Save(p);
        Assert.DoesNotContain("\n...", File.ReadAllText(p));
        File.AppendAllText(p, "stream: true\n");          // a key the saved file does not hold yet
        var c = CoreConfig.Load(p);
        Assert.True(c.Stream);
        Assert.Empty(c.Warnings);
    }

    [Fact]
    public void TheStreamIsOffOnTheDefaultPort()
    {
        var c = CoreConfig.Load(Path.Combine(_dir, "none.yml"));
        Assert.False(c.Stream);
        Assert.Equal(ProLeak.Core.Streaming.StreamOptions.DefaultPort, c.StreamPort);
        Assert.Equal(47600, ProLeak.Core.Streaming.StreamOptions.DefaultPort);
        Assert.Empty(c.StreamOrigins);
    }

    [Fact]
    public void StreamKeysAreReadAndSaved()
    {
        var p = Write("proleak.yml", "stream: true\nstream_port: 50000\nstream_origins: [\"null\", \"http://localhost:8080\"]\n");
        var c = CoreConfig.Load(p);
        Assert.Empty(c.Warnings);
        Assert.True(c.Stream);
        Assert.Equal(50000, c.StreamPort);
        Assert.Equal(new[] { "null", "http://localhost:8080" }, c.StreamOrigins);
        c.Stream = false;
        c.Save(p);
        var again = CoreConfig.Load(p);
        Assert.False(again.Stream);
        Assert.Equal(50000, again.StreamPort);
        Assert.Equal(new[] { "null", "http://localhost:8080" }, again.StreamOrigins);
    }

    [Fact]
    public void TheStreamSharesItsEventsAndTheWorldTenTimesASecondByDefault()
    {
        var c = CoreConfig.Load(Path.Combine(_dir, "none.yml"));
        Assert.True(c.StreamEvents);
        Assert.False(c.StreamLog);
        Assert.True(c.StreamWorld);
        Assert.Equal(5, c.StreamWorldRate);
    }

    [Fact]
    public void TheStreamSharesAreReadAndSaved()
    {
        var p = Write("shares.yml", "stream_events: false\nstream_log: true\nstream_world: false\nstream_world_rate: 30\n");
        var c = CoreConfig.Load(p);
        Assert.Empty(c.Warnings);
        Assert.False(c.StreamEvents);
        Assert.True(c.StreamLog);
        Assert.False(c.StreamWorld);
        Assert.Equal(30, c.StreamWorldRate);
        c.Save(p);
        var again = CoreConfig.Load(p);
        Assert.False(again.StreamEvents);
        Assert.True(again.StreamLog);
        Assert.False(again.StreamWorld);
        Assert.Equal(30, again.StreamWorldRate);
        // The defaults are not written.
        var d = Path.Combine(_dir, "defaults.yml");
        CoreConfig.Load(Path.Combine(_dir, "none.yml")).Save(d);
        Assert.DoesNotContain("stream_", File.ReadAllText(d));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("31")]
    [InlineData("fast")]
    public void AWorldRateOutsideOneToThirtyWarnsAndKeepsTheDefault(string rate)
    {
        var c = CoreConfig.Load(Write("rate.yml", "stream_world_rate: " + rate + "\n"));
        Assert.Equal(5, c.StreamWorldRate);
        Assert.Contains(c.Warnings, w => w.StartsWith("stream_world_rate:", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("1v1", 1)]
    [InlineData("2v2", 2)]
    [InlineData("4v4", 4)]
    public void LocalTeamsNameThePlayersASide(string text, int perSide)
    {
        var c = CoreConfig.Load(Write("teams.yml", "local_teams: " + text + "\n"));
        Assert.Equal(perSide, c.LocalTeams);
        Assert.Equal(perSide, c.LocalSettings.Teams);
    }

    [Theory]
    [InlineData("2v1")]
    [InlineData("5v5")]
    [InlineData("0v0")]
    [InlineData("two")]
    public void ABadLocalTeamsWarnsAndPlaysAlone(string text)
    {
        var c = CoreConfig.Load(Write("bad-teams.yml", "local_teams: " + text + "\n"));
        Assert.Null(c.LocalTeams);
        Assert.Contains("local_teams: expected 1v1, 2v2, 3v3 or 4v4", c.Warnings);
    }

    [Fact]
    public void LocalTeamsAreSaved()
    {
        var path = Path.Combine(_dir, "saved-teams.yml");
        new CoreConfig { LocalTeams = 2 }.Save(path);
        Assert.Equal(2, CoreConfig.Load(path).LocalTeams);
    }

    [Fact]
    public void RenderSavingsAreOnUnlessTurnedOff()
    {
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "none.yml")).RenderSavings);
        Assert.False(CoreConfig.Load(Write("savings.yml", "render_savings: false\n")).RenderSavings);
        var bad = CoreConfig.Load(Write("bad-savings.yml", "render_savings: maybe\n"));
        Assert.True(bad.RenderSavings);
        Assert.Contains("render_savings: expected true or false", bad.Warnings);
    }

    [Fact]
    public void RenderSavingsAreSavedOnlyWhenOff()
    {
        var path = Path.Combine(_dir, "saved-savings.yml");
        new CoreConfig { RenderSavings = false }.Save(path);
        Assert.False(CoreConfig.Load(path).RenderSavings);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("render_savings", File.ReadAllText(path));
    }

    [Fact]
    public void CaveSendsAreCountedUnlessTurnedOff()
    {
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "none.yml")).CountCaveSends);
        Assert.False(CoreConfig.Load(Write("cave.yml", "count_cave_sends: false\n")).CountCaveSends);
        var bad = CoreConfig.Load(Write("bad-cave.yml", "count_cave_sends: maybe\n"));
        Assert.True(bad.CountCaveSends);
        Assert.Contains("count_cave_sends: expected true or false", bad.Warnings);
    }

    [Fact]
    public void KeysActingAsModifiersAreReadAndSavedAndAModifierKeyIsRefused()
    {
        var c = CoreConfig.Load(Write("binds.yml", "shift_key: Mouse3\nalt_key: Mouse4\n"));
        Assert.Equal("Mouse3", c.ModifierKeys["shift"]);
        Assert.Equal("Mouse4", c.ModifierKeys["alt"]);
        Assert.False(c.ModifierKeys.ContainsKey("ctrl"));
        var saved = Path.Combine(_dir, "binds-saved.yml");
        c.Save(saved);
        Assert.Equal("Mouse3", CoreConfig.Load(saved).ModifierKeys["shift"]);
        var bad = CoreConfig.Load(Write("bad-binds.yml", "ctrl_key: RightAlt\nshift_key: Mouse 3\n"));
        Assert.Empty(bad.ModifierKeys);
        Assert.Contains("ctrl_key: a modifier key cannot act as another", bad.Warnings);
        Assert.Contains("shift_key: Mouse 3 is no key", bad.Warnings);
    }

    [Fact]
    public void TheGameMenuOpacityIsReadAsAPercentAndAnythingElseIsRefused()
    {
        Assert.Equal(CoreConfig.DefaultGameMenuOpacity, CoreConfig.Load(Path.Combine(_dir, "none.yml")).GameMenuOpacity);
        Assert.Equal(40, CoreConfig.Load(Write("menu.yml", "game_menu_opacity: 40\n")).GameMenuOpacity);
        Assert.Equal(0, CoreConfig.Load(Write("menu-clear.yml", "game_menu_opacity: 0\n")).GameMenuOpacity);
        foreach (var bad in new[] { "101", "-5", "0.5", "half" })
        {
            var c = CoreConfig.Load(Write("bad-menu.yml", "game_menu_opacity: " + bad + "\n"));
            Assert.Equal(CoreConfig.DefaultGameMenuOpacity, c.GameMenuOpacity);
            Assert.Contains("game_menu_opacity: expected a whole number from 0 to 100", c.Warnings);
        }
    }

    [Fact]
    public void TheGameMenuOpacityIsSavedOnlyWhenNotTheDefault()
    {
        var path = Path.Combine(_dir, "saved-menu.yml");
        new CoreConfig { GameMenuOpacity = 35 }.Save(path);
        Assert.Equal(35, CoreConfig.Load(path).GameMenuOpacity);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("game_menu_opacity", File.ReadAllText(path));
    }

    [Fact]
    public void CountedCaveSendsAreSavedOnlyWhenOff()
    {
        var path = Path.Combine(_dir, "saved-cave.yml");
        new CoreConfig { CountCaveSends = false }.Save(path);
        Assert.False(CoreConfig.Load(path).CountCaveSends);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("count_cave_sends", File.ReadAllText(path));
    }

    [Theory]
    [InlineData("wave_signals")]
    [InlineData("wave_timer_types")]
    [InlineData("wave_type_chart")]
    [InlineData("wave_hover_fighter")]
    public void EachWaveBarSettingIsOnUnlessTurnedOffAndSavedOnlyWhenOff(string key)
    {
        bool On(CoreConfig c) => ProLeak.Core.Ui.WaveBarSettings.On(c, key);
        Assert.Contains(key, ProLeak.Core.Ui.WaveBarSettings.Keys);
        Assert.True(On(CoreConfig.Load(Path.Combine(_dir, "none.yml"))));
        var off = CoreConfig.Load(Write("wave.yml", key + ": false\n"));
        Assert.Equal(new[] { key }, ProLeak.Core.Ui.WaveBarSettings.Keys.Where(k => !ProLeak.Core.Ui.WaveBarSettings.On(off, k)));
        var bad = CoreConfig.Load(Write("bad-wave.yml", key + ": maybe\n"));
        Assert.True(On(bad));
        Assert.Contains(key + ": expected true or false", bad.Warnings);
        var path = Path.Combine(_dir, "saved-wave.yml");
        off.Save(path);
        Assert.False(On(CoreConfig.Load(path)));
        Assert.Null(ProLeak.Core.Ui.WaveBarSettings.Set(off, key, "true"));
        off.Save(path);
        Assert.DoesNotContain(key, File.ReadAllText(path));
    }

    [Fact]
    public void AnUnknownWaveBarSettingIsRefused()
    {
        Assert.Contains("is not a setting", ProLeak.Core.Ui.WaveBarSettings.Set(new CoreConfig(), "wave_colors", "false"));
        Assert.Throws<ArgumentException>(() => ProLeak.Core.Ui.WaveBarSettings.On(new CoreConfig(), "wave_colors"));
    }

    [Fact]
    public void DetailedTooltipsAreOffUnlessTurnedOnAndSavedOnlyWhenOn()
    {
        Assert.False(CoreConfig.Load(Path.Combine(_dir, "none.yml")).DetailedTooltips);
        Assert.True(CoreConfig.Load(Write("tooltips.yml", "detailed_tooltips: true\n")).DetailedTooltips);
        var bad = CoreConfig.Load(Write("bad-tooltips.yml", "detailed_tooltips: maybe\n"));
        Assert.False(bad.DetailedTooltips);
        Assert.Contains("detailed_tooltips: expected true or false", bad.Warnings);
        var path = Path.Combine(_dir, "saved-tooltips.yml");
        new CoreConfig { DetailedTooltips = true }.Save(path);
        Assert.True(CoreConfig.Load(path).DetailedTooltips);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("detailed_tooltips", File.ReadAllText(path));
    }

    [Fact]
    public void SandboxRefundsAreOnUnlessTurnedOffAndSavedOnlyWhenOff()
    {
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "none.yml")).SandboxRefunds);
        var bad = CoreConfig.Load(Write("bad-refunds.yml", "sandbox_refunds: maybe\n"));
        Assert.True(bad.SandboxRefunds);
        Assert.Contains("sandbox_refunds: expected true or false", bad.Warnings);
        var path = Path.Combine(_dir, "saved-refunds.yml");
        new CoreConfig { SandboxRefunds = false }.Save(path);
        Assert.False(CoreConfig.Load(path).SandboxRefunds);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("sandbox_refunds", File.ReadAllText(path));
    }

    [Fact]
    public void DebugControlsAreOnUnlessTurnedOffAndSavedOnlyWhenOff()
    {
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "none.yml")).DebugControls);
        Assert.False(CoreConfig.Load(Write("controls.yml", "debug_controls: false\n")).DebugControls);
        var bad = CoreConfig.Load(Write("bad-controls.yml", "debug_controls: maybe\n"));
        Assert.True(bad.DebugControls);
        Assert.Contains("debug_controls: expected true or false", bad.Warnings);
        var path = Path.Combine(_dir, "saved-controls.yml");
        new CoreConfig { DebugControls = false }.Save(path);
        Assert.False(CoreConfig.Load(path).DebugControls);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("debug_controls", File.ReadAllText(path));
    }

    [Fact]
    public void AReplayJumpCatchesUpFastestUnlessSetAndIsSavedOnlyWhenSet()
    {
        Assert.Equal(ProLeak.Core.Recording.CatchUp.Fastest, CoreConfig.Load(Path.Combine(_dir, "none.yml")).ReplayCatchUp);
        Assert.Equal(ProLeak.Core.Recording.CatchUp.Smooth, CoreConfig.Load(Write("catch.yml", "replay_catch_up: smooth\n")).ReplayCatchUp);
        foreach (var bad in new[] { "maybe", "2", "Fast" })
        {
            var read = CoreConfig.Load(Write("bad-catch.yml", $"replay_catch_up: {bad}\n"));
            Assert.Equal(ProLeak.Core.Recording.CatchUp.Fastest, read.ReplayCatchUp);
            Assert.Contains("replay_catch_up: expected normal, smooth, balanced, fast or fastest", read.Warnings);
        }
        var path = Path.Combine(_dir, "saved-catch.yml");
        new CoreConfig { ReplayCatchUp = ProLeak.Core.Recording.CatchUp.Normal }.Save(path);
        Assert.Equal(ProLeak.Core.Recording.CatchUp.Normal, CoreConfig.Load(path).ReplayCatchUp);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("replay_catch_up", File.ReadAllText(path));
    }

    [Fact]
    public void AReplayJumpKeepsTheSameUnitsUnlessSetToMakeEveryOneAgain()
    {
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "none.yml")).ReplayKeepUnits);
        Assert.False(CoreConfig.Load(Write("keep.yml", "replay_keep_units: false\n")).ReplayKeepUnits);
        var bad = CoreConfig.Load(Write("bad-keep.yml", "replay_keep_units: maybe\n"));
        Assert.True(bad.ReplayKeepUnits);
        Assert.Contains("replay_keep_units: expected true or false", bad.Warnings);
        var path = Path.Combine(_dir, "saved-keep.yml");
        new CoreConfig { ReplayKeepUnits = false }.Save(path);
        Assert.Contains("replay_keep_units: false", File.ReadAllText(path));
        Assert.False(CoreConfig.Load(path).ReplayKeepUnits);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("replay_keep_units", File.ReadAllText(path));
    }

    [Fact]
    public void TheReplaySettingsKeepTheirDefaultsUnlessSetAndSaveOnlyWhatDiffers()
    {
        var none = CoreConfig.Load(Path.Combine(_dir, "none.yml"));
        Assert.True(none.ReplayAutotab);
        Assert.Equal(ProLeak.Core.Recording.AutotabIcons.Alone, none.ReplayAutotabIcons);
        Assert.Equal(ProLeak.Core.Recording.ReplayStartView.TopDown, none.ReplayStartView);
        Assert.True(none.ReplayStartHideInterface);
        Assert.True(none.ReplayStartTimeline);
        Assert.Equal(ProLeak.Core.Recording.PhaseView.TopDown, none.ReplayBuildView);
        Assert.Equal(ProLeak.Core.Recording.PhaseView.Overview, none.ReplayFightView);
        Assert.Equal(ProLeak.Core.Recording.LaneMarks.Result | ProLeak.Core.Recording.LaneMarks.Time | ProLeak.Core.Recording.LaneMarks.Survivors,
            none.ReplayLaneMarks);
        var set = CoreConfig.Load(Write("replay.yml", "replay_autotab: false\nreplay_autotab_icons: over\nreplay_start_view: overview\n"
            + "replay_start_hide_interface: false\nreplay_start_timeline: false\nreplay_build_view: keep\nreplay_fight_view: top_down\n"
            + "replay_lane_marks: result\n"));
        Assert.Empty(set.Warnings);
        Assert.False(set.ReplayAutotab);
        Assert.Equal(ProLeak.Core.Recording.AutotabIcons.Over, set.ReplayAutotabIcons);
        Assert.Equal(ProLeak.Core.Recording.ReplayStartView.Overview, set.ReplayStartView);
        Assert.False(set.ReplayStartHideInterface);
        Assert.False(set.ReplayStartTimeline);
        Assert.Equal(ProLeak.Core.Recording.PhaseView.Keep, set.ReplayBuildView);
        Assert.Equal(ProLeak.Core.Recording.PhaseView.TopDown, set.ReplayFightView);
        Assert.Equal(ProLeak.Core.Recording.LaneMarks.Result, set.ReplayLaneMarks);
        var bad = CoreConfig.Load(Write("bad-replay.yml", "replay_autotab: maybe\nreplay_autotab_icons: under\nreplay_start_view: Overview\n"));
        Assert.True(bad.ReplayAutotab);
        Assert.Equal(ProLeak.Core.Recording.AutotabIcons.Alone, bad.ReplayAutotabIcons);
        Assert.Contains("replay_autotab: expected true or false", bad.Warnings);
        Assert.Contains("replay_autotab_icons: expected over, alone or ground", bad.Warnings);
        Assert.Contains("replay_start_view: expected overview, top_down or standard", bad.Warnings);
        var path = Path.Combine(_dir, "saved-replay.yml");
        new CoreConfig { ReplayAutotabIcons = ProLeak.Core.Recording.AutotabIcons.Ground, ReplayStartTimeline = false }.Save(path);
        var text = File.ReadAllText(path);
        Assert.Contains("replay_autotab_icons: ground", text);
        Assert.Contains("replay_start_timeline: false", text);
        Assert.DoesNotContain("replay_autotab:", text);
        Assert.DoesNotContain("replay_start_view", text);
        Assert.Equal(ProLeak.Core.Recording.AutotabIcons.Ground, CoreConfig.Load(path).ReplayAutotabIcons);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("replay_", File.ReadAllText(path));
    }

    [Fact]
    public void The2v2OverviewKeepsOneCameraUnlessSetToTwo()
    {
        Assert.Equal(ProLeak.Core.Recording.Overview2v2.OneCamera, CoreConfig.Load(Path.Combine(_dir, "none-2v2.yml")).ReplayOverview2v2);
        var set = CoreConfig.Load(Write("two.yml", "replay_2v2_overview: two_cameras\n"));
        Assert.Empty(set.Warnings);
        Assert.Equal(ProLeak.Core.Recording.Overview2v2.TwoCameras, set.ReplayOverview2v2);
        var bad = CoreConfig.Load(Write("bad-2v2.yml", "replay_2v2_overview: three\n"));
        Assert.Equal(ProLeak.Core.Recording.Overview2v2.OneCamera, bad.ReplayOverview2v2);
        Assert.Contains("replay_2v2_overview: expected one_camera or two_cameras", bad.Warnings);
        var path = Path.Combine(_dir, "saved-2v2.yml");
        new CoreConfig { ReplayOverview2v2 = ProLeak.Core.Recording.Overview2v2.TwoCameras }.Save(path);
        Assert.Contains("replay_2v2_overview: two_cameras", File.ReadAllText(path));
        Assert.Equal(ProLeak.Core.Recording.Overview2v2.TwoCameras, CoreConfig.Load(path).ReplayOverview2v2);
        Assert.Contains("replay_2v2_overview", ProLeak.Core.Recording.ReplayViews.Keys);
    }

    [Theory]
    [InlineData("overview", true, false)]
    [InlineData("top_down", true, true)]
    [InlineData("standard", false, false)]
    public void AReplayStartsInTheViewItsSettingNames(string name, bool overview, bool topDown)
    {
        Assert.Equal((overview, topDown), ProLeak.Core.Recording.ReplayViews.Camera(ProLeak.Core.Recording.ReplayViews.ParseView(name)!.Value));
    }

    [Theory]
    [InlineData("keep", false, false, false)]
    [InlineData("overview", true, true, false)]
    [InlineData("top_down", true, true, true)]
    public void APhaseSwitchesToTheViewItsSettingNamesOrKeepsTheView(string name, bool switches, bool overview, bool topDown)
    {
        var view = ProLeak.Core.Recording.ReplayViews.Camera(ProLeak.Core.Recording.ReplayViews.ParsePhase(name)!.Value);
        Assert.Equal(switches, view.HasValue);
        if (view is { } v) { Assert.Equal((overview, topDown), v); }
    }

    [Fact]
    public void AReplaySettingRefusesAnUnknownKeyAndAValueItDoesNotTake()
    {
        var c = new CoreConfig();
        Assert.Equal("replay_catch_up is not a replay setting", ProLeak.Core.Recording.ReplayViews.Set(c, "replay_catch_up", "fast"));
        Assert.NotNull(ProLeak.Core.Recording.ReplayViews.Set(c, ProLeak.Core.Recording.ReplayViews.StartView, "top-down"));
        Assert.Equal(ProLeak.Core.Recording.ReplayStartView.TopDown, c.ReplayStartView);
        Assert.Null(ProLeak.Core.Recording.ReplayViews.Set(c, ProLeak.Core.Recording.ReplayViews.StartView, "standard"));
        Assert.Equal(ProLeak.Core.Recording.ReplayStartView.Standard, c.ReplayStartView);
    }

    [Fact]
    public void RecordIsOnUnlessSetOffAndIsSavedOnlyOff()
    {
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "none.yml")).Record);
        Assert.False(CoreConfig.Load(Write("record.yml", "record: false\n")).Record);
        var path = Path.Combine(_dir, "saved-record.yml");
        new CoreConfig { Record = false }.Save(path);
        Assert.Contains("record: false", File.ReadAllText(path));
        Assert.False(CoreConfig.Load(path).Record);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("record", File.ReadAllText(path));
    }

    [Fact]
    public void ABadRecordValueWarnsAndStaysOn()
    {
        var c = CoreConfig.Load(Write("bad-record.yml", "record: maybe\n"));
        Assert.True(c.Record);
        Assert.Contains("record: expected true or false", c.Warnings);
    }

    [Fact]
    public void RecordIsSavedAndReadBack()
    {
        var path = Path.Combine(_dir, "saved-record.yml");
        new CoreConfig { Record = true }.Save(path);
        Assert.True(CoreConfig.Load(path).Record);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("record", File.ReadAllText(path));
    }

    [Fact]
    public void ASharedRecordingKeepsOnlyMyNameUnlessSet()
    {
        Assert.Equal(ProLeak.Core.Recording.ShareKeep.MyName, CoreConfig.Load(Path.Combine(_dir, "none.yml")).ShareKeep);
        var c = CoreConfig.Load(Write("keep.yml", "share_keep: [my_id, ally_names]\n"));
        Assert.Equal(ProLeak.Core.Recording.ShareKeep.MyId | ProLeak.Core.Recording.ShareKeep.AllyNames, c.ShareKeep);
        Assert.Equal(ProLeak.Core.Recording.ShareKeep.None, CoreConfig.Load(Write("keep-none.yml", "share_keep: []\n")).ShareKeep);
    }

    [Fact]
    public void AnUnknownShareKeepWarnsAndTheRestApplies()
    {
        var c = CoreConfig.Load(Write("keep-bad.yml", "share_keep: [my_name, everyone]\n"));
        Assert.Equal(ProLeak.Core.Recording.ShareKeep.MyName, c.ShareKeep);
        Assert.Contains(c.Warnings, w => w.StartsWith("share_keep: everyone is none of", System.StringComparison.Ordinal));
    }

    [Fact]
    public void ShareKeepIsSavedWhenItIsNotTheDefault()
    {
        var path = Path.Combine(_dir, "saved-keep.yml");
        new CoreConfig { ShareKeep = ProLeak.Core.Recording.ShareKeep.EnemyIds }.Save(path);
        Assert.Equal(ProLeak.Core.Recording.ShareKeep.EnemyIds, CoreConfig.Load(path).ShareKeep);
        new CoreConfig { ShareKeep = ProLeak.Core.Recording.ShareKeep.None }.Save(path);
        Assert.Equal(ProLeak.Core.Recording.ShareKeep.None, CoreConfig.Load(path).ShareKeep);
        new CoreConfig().Save(path);
        Assert.DoesNotContain("share_keep", File.ReadAllText(path));
    }

    [Fact]
    public void DebugGamesAreCapturedByDefaultInDevModeUntilTurnedOff()
    {
        Assert.True(CoreConfig.Load(Write("dev-only.yml", "dev: true\n")).CaptureEnabled);
        var off = CoreConfig.Load(Write("dev-off.yml", "dev: true\ncapture: false\n"));
        Assert.False(off.CaptureEnabled);
        var path = Path.Combine(_dir, "off-saved.yml");
        new CoreConfig { Dev = true, Capture = false }.Save(path);
        Assert.False(CoreConfig.Load(path).CaptureEnabled);
        Assert.Contains("capture: false", File.ReadAllText(path));
    }

    [Fact]
    public void CaptureRunsOnlyInDevMode()
    {
        Assert.False(CoreConfig.Load(Path.Combine(_dir, "none.yml")).CaptureEnabled);
        Assert.False(CoreConfig.Load(Write("capture.yml", "capture: true\n")).CaptureEnabled);
        var c = CoreConfig.Load(Write("dev.yml", "dev: true\ncapture: true\n"));
        Assert.Empty(c.Warnings);
        Assert.True(c.CaptureEnabled);
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "saved.yml")).CaptureEnabled);
        Assert.NotEmpty(CoreConfig.Load(Write("bad.yml", "capture: often\n")).Warnings);
    }

    [Fact]
    public void ALocalSandboxIsReadSavedAndGivenToLocalGames()
    {
        Assert.False(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalSettings.Sandbox);
        var c = CoreConfig.Load(Write("sandbox.yml", "local_sandbox: true\n"));
        Assert.Empty(c.Warnings);
        Assert.True(c.LocalSettings.Sandbox);
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "saved.yml")).LocalSettings.Sandbox);
        Assert.Contains("local_sandbox: expected true or false", CoreConfig.Load(Write("bad.yml", "local_sandbox: often\n")).Warnings);
    }

    [Fact]
    public void ALocalGoldRushIsReadSavedAndGivenToLocalGames()
    {
        Assert.False(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalSettings.GoldRush);
        var c = CoreConfig.Load(Write("rush.yml", "local_gold_rush: true\n"));
        Assert.Empty(c.Warnings);
        Assert.True(c.LocalSettings.GoldRush);
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "saved.yml")).LocalSettings.GoldRush);
        Assert.Contains("local_gold_rush: expected true or false", CoreConfig.Load(Write("bad.yml", "local_gold_rush: always\n")).Warnings);
    }

    [Theory]
    [InlineData("local_maphack_shows_king")]
    [InlineData("local_show_all_ready")]
    [InlineData("local_seasonal")]
    public void AWayPastTheGamesIsOffUnlessReadSavedAndGivenToLocalGames(string key)
    {
        bool Of(LocalSettings s) => key switch
        {
            "local_show_all_ready" => s.ShowAllReady,
            "local_seasonal" => s.Seasonal,
            _ => s.MaphackShowsKing,
        };
        Assert.False(Of(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalSettings));
        var c = CoreConfig.Load(Write("on.yml", key + ": true\n"));
        Assert.Empty(c.Warnings);
        Assert.True(Of(c.LocalSettings));
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.True(Of(CoreConfig.Load(Path.Combine(_dir, "saved.yml")).LocalSettings));
        Assert.False(Of(CoreConfig.Load(Write("off.yml", key + ": false\n")).LocalSettings));
        Assert.Contains(key + ": expected true or false", CoreConfig.Load(Write("bad.yml", key + ": often\n")).Warnings);
    }

    [Fact]
    public void ALocalIncomeAndChillIsReadSavedAndGivenToLocalGames()
    {
        Assert.False(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalSettings.IncomeAndChill);
        var c = CoreConfig.Load(Write("chill.yml", "local_income_and_chill: true\n"));
        Assert.Empty(c.Warnings);
        Assert.True(c.LocalSettings.IncomeAndChill);
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "saved.yml")).LocalSettings.IncomeAndChill);
        Assert.Contains("local_income_and_chill: expected true or false", CoreConfig.Load(Write("bad.yml", "local_income_and_chill: maybe\n")).Warnings);
    }

    [Fact]
    public void ALocalSpecialModeIsReadSavedAndGivenToLocalGames()
    {
        Assert.Null(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalSettings.SpecialMode);
        var c = CoreConfig.Load(Write("giga.yml", "local_special_mode: giga_mercs\n"));
        Assert.Empty(c.Warnings);
        Assert.Equal("giga_mercs", c.LocalSettings.SpecialMode);
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.Equal("giga_mercs", CoreConfig.Load(Path.Combine(_dir, "saved.yml")).LocalSettings.SpecialMode);
        var bad = CoreConfig.Load(Write("bad.yml", "local_special_mode: leak2win\n"));
        Assert.Null(bad.LocalSettings.SpecialMode);
        Assert.Contains(bad.Warnings, w => w.StartsWith("local_special_mode: expected one of super_fiesta, ordered_chaos", StringComparison.Ordinal));
        Assert.Equal("leak_2_win", CoreConfig.Load(Write("leak.yml", "local_special_mode: leak_2_win\n")).LocalSettings.SpecialMode);
        Assert.Equal("lizard_invasion", CoreConfig.Load(Write("lizards.yml", "local_special_mode: lizard_invasion\n")).LocalSettings.SpecialMode);
    }

    [Fact]
    public void LocalExperimentalFeaturesAreReadSavedAndGivenToLocalGames()
    {
        Assert.Empty(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalSettings.Experimental);
        var c = CoreConfig.Load(Write("features.yml", "local_experimental: [shared_luck, random_spawns, shared_luck]\n"));
        Assert.Empty(c.Warnings);
        Assert.Equal(new[] { "shared_luck", "random_spawns" }, c.LocalSettings.Experimental);
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.Equal(new[] { "shared_luck", "random_spawns" }, CoreConfig.Load(Path.Combine(_dir, "saved.yml")).LocalSettings.Experimental);
        var bad = CoreConfig.Load(Write("bad.yml", "local_experimental: [luck]\n"));
        Assert.Empty(bad.LocalSettings.Experimental);
        Assert.Contains("local_experimental: expected a list of random_spawns, shared_luck, no_enemy_team, every_lane", bad.Warnings);
    }

    [Theory]
    [InlineData("local_random_spawns: true\n", new[] { "random_spawns" })]
    [InlineData("local_random_spawns: false\n", new string[0])]
    [InlineData("local_random_spawns: true\nlocal_experimental: [random_spawns, shared_luck]\n", new[] { "random_spawns", "shared_luck" })]
    [InlineData("local_experimental: [random_spawns]\nlocal_random_spawns: true\n", new[] { "random_spawns" })]
    public void TheFormerRandomSpawnsKeyBecomesAnExperimentalFeature(string yml, string[] features)
    {
        var c = CoreConfig.Load(Write("former.yml", yml));
        Assert.Empty(c.Warnings);
        Assert.Equal(features, c.LocalSettings.Experimental);
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.DoesNotContain("local_random_spawns", File.ReadAllText(Path.Combine(_dir, "saved.yml")));
        Assert.Equal(features, CoreConfig.Load(Path.Combine(_dir, "saved.yml")).LocalSettings.Experimental);
        Assert.Contains("local_random_spawns: expected true or false", CoreConfig.Load(Write("bad.yml", "local_random_spawns: often\n")).Warnings);
    }

    [Fact]
    public void ALocalSeedIsReadSavedAndGivenToLocalGames()
    {
        Assert.Null(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalSettings.Seed);
        var c = CoreConfig.Load(Write("seed.yml", "local_seed: -2112370840\n"));
        Assert.Empty(c.Warnings);
        Assert.Equal(-2112370840, c.LocalSettings.Seed);
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.Equal(-2112370840, CoreConfig.Load(Path.Combine(_dir, "saved.yml")).LocalSettings.Seed);
        var bad = CoreConfig.Load(Write("bad.yml", "local_seed: lucky\n"));
        Assert.Null(bad.LocalSettings.Seed);
        Assert.Contains(bad.Warnings, w => w.StartsWith("local_seed: expected a whole number", StringComparison.Ordinal));
    }

    [Fact]
    public void LocalArcadeModesAreReadSavedAndGivenToLocalGames()
    {
        Assert.Empty(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalSettings.ArcadeModes);
        var c = CoreConfig.Load(Write("arcade.yml", "local_arcade_modes: [x2, fog, x2]\n"));
        Assert.Empty(c.Warnings);
        Assert.Equal(new[] { "x2", "fog" }, c.LocalSettings.ArcadeModes);
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.Equal(new[] { "x2", "fog" }, CoreConfig.Load(Path.Combine(_dir, "saved.yml")).LocalSettings.ArcadeModes);
        var bad = CoreConfig.Load(Write("bad.yml", "local_arcade_modes: [x2, x3]\n"));
        Assert.Empty(bad.LocalSettings.ArcadeModes);
        Assert.Contains(bad.Warnings, w => w.StartsWith("local_arcade_modes: expected a list of x2, no_t1s", StringComparison.Ordinal));
        Assert.NotEmpty(CoreConfig.Load(Write("scalar.yml", "local_arcade_modes: x2\n")).Warnings);
    }

    [Fact]
    public void TheDriftDumpRunsOnlyInDevMode()
    {
        Assert.False(CoreConfig.Load(Path.Combine(_dir, "none.yml")).DriftDumpEnabled);
        Assert.False(CoreConfig.Load(Write("dump.yml", "drift_dump: true\n")).DriftDumpEnabled);
        var c = CoreConfig.Load(Write("dev.yml", "dev: true\ndrift_dump: true\n"));
        Assert.Empty(c.Warnings);
        Assert.True(c.DriftDumpEnabled);
        c.Save(Path.Combine(_dir, "saved.yml"));
        Assert.True(CoreConfig.Load(Path.Combine(_dir, "saved.yml")).DriftDumpEnabled);
        Assert.NotEmpty(CoreConfig.Load(Write("bad.yml", "drift_dump: often\n")).Warnings);
    }

    [Fact]
    public void TheLocalGameEloIsReadAndSaved()
    {
        Assert.Null(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalGameElo);
        var p = Write("proleak.yml", "local_game_elo: 2400\n");
        var c = CoreConfig.Load(p);
        Assert.Empty(c.Warnings);
        Assert.Equal(2400, c.LocalGameElo);
        c.Save(p);
        Assert.Equal(2400, CoreConfig.Load(p).LocalGameElo);
    }

    [Fact]
    public void TheLocalAutoPickIsReadAndSaved()
    {
        var none = CoreConfig.Load(Path.Combine(_dir, "none.yml"));
        Assert.Equal((null, 20), (none.LocalAutoPick, none.LocalAutoPickSeconds));
        var p = Write("proleak.yml", "local_autopick: mastermind:greed\nlocal_autopick_seconds: 30\n");
        var c = CoreConfig.Load(p);
        Assert.Empty(c.Warnings);
        Assert.Equal(("mastermind:greed", 30), (c.LocalAutoPick, c.LocalAutoPickSeconds));
        c.Save(p);
        var again = CoreConfig.Load(p);
        Assert.Equal(("mastermind:greed", 30), (again.LocalAutoPick, again.LocalAutoPickSeconds));
        var settings = again.LocalSettings;
        Assert.Equal(("mastermind:greed", 30), (settings.AutoPick, settings.AutoPickSeconds));
    }

    [Fact]
    public void TheBotAutoPickIsReadAndSaved()
    {
        Assert.Null(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalBotAutoPick);
        var p = Write("proleak.yml", "local_bot_autopick: mastermind:aristocrat\n");
        var c = CoreConfig.Load(p);
        Assert.Empty(c.Warnings);
        c.Save(p);
        var again = CoreConfig.Load(p);
        Assert.Equal("mastermind:aristocrat", again.LocalBotAutoPick);
        Assert.Equal("mastermind:aristocrat", again.LocalSettings.BotAutoPick);
    }

    [Fact]
    public void ABadBotAutoPickIsLeftOutWithAWarning()
    {
        var c = CoreConfig.Load(Write("proleak.yml", "local_bot_autopick: \"rm -rf\"\n"));
        Assert.Null(c.LocalBotAutoPick);
        Assert.Contains(c.Warnings, w => w.StartsWith("local_bot_autopick:", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("local_autopick: \"rm -rf\"\n", "local_autopick")]
    [InlineData("local_autopick_seconds: soon\n", "local_autopick_seconds")]
    [InlineData("local_autopick_seconds: 99999\n", "local_autopick_seconds")]
    public void ABadLocalAutoPickFallsBackWithAWarning(string yaml, string key)
    {
        var c = CoreConfig.Load(Write("proleak.yml", yaml));
        Assert.Equal((null, 20), (c.LocalAutoPick, c.LocalAutoPickSeconds));
        Assert.Contains(c.Warnings, w => w.StartsWith(key + ":", StringComparison.Ordinal));
    }

    [Fact]
    public void TheLocalMapIsReadAndSaved()
    {
        Assert.Null(CoreConfig.Load(Path.Combine(_dir, "none.yml")).LocalMap);
        var p = Write("proleak.yml", "local_map: legiontd2_2v2\n");
        var c = CoreConfig.Load(p);
        Assert.Empty(c.Warnings);
        Assert.Equal("legiontd2_2v2", c.LocalMap);
        c.Save(p);
        Assert.Equal("legiontd2_2v2", CoreConfig.Load(p).LocalMap);
    }

    [Theory]
    [InlineData("local_map: ../escape\n")]
    [InlineData("local_map: \"\"\n")]
    [InlineData("local_map: Legion TD\n")]
    public void ABadLocalMapFallsBackWithAWarning(string yaml)
    {
        var c = CoreConfig.Load(Write("proleak.yml", yaml));
        Assert.Null(c.LocalMap);
        Assert.Contains(c.Warnings, w => w.StartsWith("local_map", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("local_game_elo: high\n")]
    [InlineData("local_game_elo: -5\n")]
    [InlineData("local_game_elo: 99999\n")]
    public void ABadLocalGameEloFallsBackWithAWarning(string yaml)
    {
        var c = CoreConfig.Load(Write("proleak.yml", yaml));
        Assert.Null(c.LocalGameElo);
        Assert.Contains(c.Warnings, w => w.StartsWith("local_game_elo", StringComparison.Ordinal));
    }

    [Fact]
    public void TheStreamTokenIsKeptBetweenSessions()
    {
        var token = new string('a', 32);
        var p = Write("proleak.yml", $"stream_token: {token}\n");
        var c = CoreConfig.Load(p);
        Assert.Empty(c.Warnings);
        Assert.Equal(token, c.StreamToken);
        c.StreamToken = new string('b', 32);
        c.Save(p);
        Assert.Equal(new string('b', 32), CoreConfig.Load(p).StreamToken);
        Assert.Null(CoreConfig.Load(Path.Combine(_dir, "none.yml")).StreamToken);
    }

    [Theory]
    [InlineData("stream_token: short\n", "stream_token")]
    [InlineData("stream_token: ZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZ\n", "stream_token")]
    [InlineData("stream: maybe\n", "stream")]
    [InlineData("stream_port: 80\n", "stream_port")]
    [InlineData("stream_port: 70000\n", "stream_port")]
    [InlineData("stream_origins: \"null\"\n", "stream_origins")]
    [InlineData("stream_origins: [\"null\", [nested]]\n", "stream_origins")]
    public void BadStreamKeysFallBackWithAWarning(string yaml, string key)
    {
        var c = CoreConfig.Load(Write("proleak.yml", yaml));
        Assert.False(c.Stream);
        Assert.Equal(47600, c.StreamPort);
        Assert.Contains(c.Warnings, w => w.StartsWith(key, StringComparison.Ordinal));
    }

    private static readonly IReadOnlyList<SettingSpec> Specs = new[]
    {
        new SettingSpec("refresh", SettingType.Int, "Refresh", 60L, 10, 600),
        new SettingSpec("channel", SettingType.String, "Channel", ""),
        new SettingSpec("style", SettingType.Choice, "Style", "small", values: new[] { "small", "large" }),
    };

    [Fact]
    public void MissingSettingsFileGivesDefaults()
    {
        var s = PluginSettingsStore.Load(Path.Combine(_dir, "a.yml"), Specs);
        Assert.Equal(60L, s.Values["refresh"]);
        Assert.Equal("small", s.Values["style"]);
        Assert.Empty(s.Warnings);
    }

    [Fact]
    public void WrongTypedKeyFallsBackAndTheRestApplies()
    {
        var s = PluginSettingsStore.Load(Write("a.yml", "refresh: lots\nchannel: kidev\nstyle: huge\nold_key: 1\n"), Specs);
        Assert.Equal(60L, s.Values["refresh"]);
        Assert.Equal("kidev", s.Values["channel"]);
        Assert.Equal("small", s.Values["style"]);
        Assert.Equal(2, s.Warnings.Count);
        Assert.Contains(s.Warnings, w => w.Contains("refresh"));
        Assert.Equal("1", s.Unknown["old_key"]);        // kept for a setting declared from code
    }

    private static readonly SettingSpec Tint = new("tint", SettingType.Color, "Tint", "#ffffff");

    [Fact]
    public void ASettingDeclaredFromCodeTakesItsSavedValue()
    {
        var s = PluginSettingsStore.Load(Write("a.yml", "tint: \"#ff0000\"\n"), Specs);
        var declared = new List<SettingSpec>();
        Assert.Null(PluginSettingsStore.Define(declared, Specs, s.Values, s.Unknown, Tint));
        Assert.Equal("#ff0000", s.Values["tint"]);
        Assert.False(s.Unknown.ContainsKey("tint"));
        Assert.Single(declared);
    }

    [Fact]
    public void ASettingDeclaredFromCodeWithABadSavedValueTakesItsDefault()
    {
        var s = PluginSettingsStore.Load(Write("a.yml", "tint: blue\n"), Specs);
        var warning = PluginSettingsStore.Define(new List<SettingSpec>(), Specs, s.Values, s.Unknown, Tint);
        Assert.Contains("tint", warning);
        Assert.Equal("#ffffff", s.Values["tint"]);
    }

    [Fact]
    public void DeclaringTheSameSettingAgainIsFineAndAClashIsRefused()
    {
        var s = PluginSettingsStore.Load(Path.Combine(_dir, "a.yml"), Specs);
        var declared = new List<SettingSpec>();
        PluginSettingsStore.Define(declared, Specs, s.Values, s.Unknown, Tint);
        Assert.Null(PluginSettingsStore.Define(declared, Specs, s.Values, s.Unknown, new SettingSpec("tint", SettingType.Color, "Tint", "#ffffff")));
        Assert.Single(declared);
        Assert.Throws<ArgumentException>(() => PluginSettingsStore.Define(declared, Specs, s.Values, s.Unknown,
            new SettingSpec("tint", SettingType.Int, "Tint", 1L)));
        Assert.Throws<ArgumentException>(() => PluginSettingsStore.Define(declared, Specs, s.Values, s.Unknown,
            new SettingSpec("refresh", SettingType.Int, "Refresh", 60L)));      // plugin.yml has it
    }

    [Fact]
    public void ADefaultThatDoesNotFitItsTypeIsRefused() =>
        Assert.Throws<ArgumentException>(() => PluginSettingsStore.Define(new List<SettingSpec>(), Specs,
            new Dictionary<string, object?>(), new Dictionary<string, string?>(), new SettingSpec("n", SettingType.Int, "N", 500L, 0, 10)));

    [Fact]
    public void SavedValuesOfSettingsNotDeclaredYetSurviveASave()
    {
        var p = Write("a.yml", "later: 7\n");
        var s = PluginSettingsStore.Load(p, Specs);
        PluginSettingsStore.Set(Specs, s.Values, "refresh", 120L);
        PluginSettingsStore.Save(p, s.Values, s.Unknown);
        Assert.Equal("7", PluginSettingsStore.Load(p, Specs).Unknown["later"]);
    }

    [Fact]
    public void OutOfRangeFallsBack()
    {
        var s = PluginSettingsStore.Load(Write("a.yml", "refresh: 5\n"), Specs);
        Assert.Equal(60L, s.Values["refresh"]);
        Assert.Single(s.Warnings);
    }

    [Fact]
    public void BrokenYamlFallsBackEntirely()
    {
        var s = PluginSettingsStore.Load(Write("a.yml", "refresh: [\n"), Specs);
        Assert.Equal(60L, s.Values["refresh"]);
        Assert.Single(s.Warnings);
    }

    [Fact]
    public void SetValidatesAndSaveRoundTrips()
    {
        var p = Path.Combine(_dir, "a.yml");
        var s = PluginSettingsStore.Load(p, Specs);
        Assert.Throws<ArgumentException>(() => PluginSettingsStore.Set(Specs, s.Values, "refresh", 1L));
        Assert.Throws<ArgumentException>(() => PluginSettingsStore.Set(Specs, s.Values, "nope", 1L));
        PluginSettingsStore.Set(Specs, s.Values, "refresh", 120L);
        PluginSettingsStore.Save(p, s.Values);
        Assert.Equal(120L, PluginSettingsStore.Load(p, Specs).Values["refresh"]);
    }

    [Fact]
    public void UnreadableCoreConfigGivesDefaultsWithAWarning()
    {
        var p = Path.Combine(_dir, "proleak.yml");
        Directory.CreateDirectory(p);
        var c = CoreConfig.Load(p);
        Assert.Equal("!", c.ChatPrefix);
        Assert.Single(c.Warnings);
    }

    [Fact]
    public void UnreadableSettingsFileGivesDefaultsWithAWarning()
    {
        var p = Path.Combine(_dir, "a.yml");
        Directory.CreateDirectory(p);
        var s = PluginSettingsStore.Load(p, Specs);
        Assert.Equal(60L, s.Values["refresh"]);
        Assert.Single(s.Warnings);
    }
}
