using System;
using System.Collections.Generic;
using ProLeak.Core.Config;

namespace ProLeak.Core.Recording;

/// <summary>The view a replay starts in (<c>replay_start_view:</c>).</summary>
public enum ReplayStartView { Overview, TopDown, Standard }

/// <summary>
/// Where the fighters' icons show while autotab shows every lane (<c>replay_autotab_icons:</c>):
/// over the units, alone with the units and what they carry hidden, or on the ground under the units.
/// </summary>
public enum AutotabIcons { Over, Alone, Ground }

/// <summary>
/// The view a watched game switches to as a build phase or a fight starts
/// (<c>replay_build_view:</c>, <c>replay_fight_view:</c>): none (the view stays), the overview, or
/// the overview looking straight down.
/// </summary>
public enum PhaseView { Keep, Overview, TopDown }

/// <summary>
/// How the overview shows a 2v2 game (<c>replay_2v2_overview:</c>): with one camera over all four
/// lanes, its halves cutting to each side's king, as the game's stream camera shows it; or with two
/// cameras, one pane per team fitted to its lanes, as the 4v4 overview shows each pair.
/// </summary>
public enum Overview2v2 { OneCamera, TwoCameras }

/// <summary>
/// What a lane's mark on the ground shows while a game is watched (<c>replay_lane_marks:</c>): the
/// result (LEAK, the pro leak or CLEARED, with the percent leaked), the time into the fight, and on
/// a clear the share of the lane's fighters still standing. None: no mark.
/// </summary>
[Flags]
public enum LaneMarks { None = 0, Result = 1, Time = 2, Survivors = 4 }

/// <summary>
/// The Mods menu's Replay settings, each a key of proleak.yml: autotab
/// (<c>replay_autotab:</c>), where its icons show (<c>replay_autotab_icons:</c>), and what a replay
/// starts with: its view (<c>replay_start_view:</c>), the interface hidden
/// (<c>replay_start_hide_interface:</c>) and the timeline (<c>replay_start_timeline:</c>), and the
/// view each build phase and each fight switches to (<c>replay_build_view:</c>, <c>replay_fight_view:</c>),
/// how the overview shows a 2v2 game (<c>replay_2v2_overview:</c>), and what the lanes' marks show
/// (<c>replay_lane_marks:</c>).
/// </summary>
public static class ReplayViews
{
    public const string Autotab = "replay_autotab";
    public const string Icons = "replay_autotab_icons";
    public const string StartView = "replay_start_view";
    public const string StartHideInterface = "replay_start_hide_interface";
    public const string StartTimeline = "replay_start_timeline";
    public const string BuildView = "replay_build_view";
    public const string FightView = "replay_fight_view";
    public const string LaneMarksKey = "replay_lane_marks";
    public const string Overview2v2Key = "replay_2v2_overview";

    // Each lane mark part by its name in proleak.yml, in the order it writes them.
    private static readonly (string Name, LaneMarks Mark)[] MarkNames = { ("result", LaneMarks.Result), ("time", LaneMarks.Time), ("survivors", LaneMarks.Survivors) };

    /// <summary>Every key, in the order the menu lists them.</summary>
    public static IReadOnlyList<string> Keys { get; } = new[] { Autotab, Icons, StartView, StartHideInterface, StartTimeline, BuildView, FightView, Overview2v2Key, LaneMarksKey };

    /// <summary>The lane mark parts of a comma-separated list of their names (<c>result, time</c>), <c>off</c> for none, or null.</summary>
    public static LaneMarks? ParseMarks(string? value)
    {
        var text = (value ?? "").Trim();
        if (text == "off") { return LaneMarks.None; }
        var marks = LaneMarks.None;
        foreach (var part in text.Split(','))
        {
            var name = part.Trim();
            var known = Array.Find(MarkNames, m => m.Name == name);
            if (known.Name == null) { return null; }
            marks |= known.Mark;
        }
        return marks;
    }

    public static string Name(LaneMarks marks)
    {
        var names = new List<string>();
        foreach (var (name, mark) in MarkNames)
        {
            if ((marks & mark) != 0) { names.Add(name); }
        }
        return names.Count == 0 ? "off" : string.Join(", ", names);
    }

    /// <summary>The view of its name (<c>overview</c>, <c>top_down</c>, <c>standard</c>), or null.</summary>
    public static ReplayStartView? ParseView(string? name) => name switch
    {
        "overview" => ReplayStartView.Overview,
        "top_down" => ReplayStartView.TopDown,
        "standard" => ReplayStartView.Standard,
        _ => null,
    };

    /// <summary>The placement of its name (<c>over</c>, <c>alone</c>, <c>ground</c>), or null.</summary>
    public static AutotabIcons? ParseIcons(string? name) => name switch
    {
        "over" => AutotabIcons.Over,
        "alone" => AutotabIcons.Alone,
        "ground" => AutotabIcons.Ground,
        _ => null,
    };

    /// <summary>The phase view of its name (<c>keep</c>, <c>overview</c>, <c>top_down</c>), or null.</summary>
    public static PhaseView? ParsePhase(string? name) => name switch
    {
        "keep" => PhaseView.Keep,
        "overview" => PhaseView.Overview,
        "top_down" => PhaseView.TopDown,
        _ => null,
    };

    /// <summary>The 2v2 overview of its name (<c>one_camera</c>, <c>two_cameras</c>), or null.</summary>
    public static Overview2v2? ParseOverview2v2(string? name) => name switch
    {
        "one_camera" => Overview2v2.OneCamera,
        "two_cameras" => Overview2v2.TwoCameras,
        _ => null,
    };

    public static string Name(Overview2v2 overview) => overview == Overview2v2.TwoCameras ? "two_cameras" : "one_camera";

    public static string Name(PhaseView view) => view switch
    {
        PhaseView.Overview => "overview",
        PhaseView.TopDown => "top_down",
        _ => "keep",
    };

    /// <summary>
    /// The overview on and looking straight down that a phase starting in <paramref name="view"/>
    /// switches to, or null when the view stays.
    /// </summary>
    public static (bool Overview, bool TopDown)? Camera(PhaseView view) => view switch
    {
        PhaseView.Overview => (true, false),
        PhaseView.TopDown => (true, true),
        _ => null,
    };

    public static string Name(ReplayStartView view) => view switch
    {
        ReplayStartView.TopDown => "top_down",
        ReplayStartView.Standard => "standard",
        _ => "overview",
    };

    public static string Name(AutotabIcons icons) => icons switch
    {
        AutotabIcons.Alone => "alone",
        AutotabIcons.Ground => "ground",
        _ => "over",
    };

    /// <summary>The overview on, and looking straight down, for a replay started in <paramref name="view"/>.</summary>
    public static (bool Overview, bool TopDown) Camera(ReplayStartView view) => view switch
    {
        ReplayStartView.TopDown => (true, true),
        ReplayStartView.Standard => (false, false),
        _ => (true, false),
    };

    /// <summary>
    /// Sets the key <paramref name="key"/> of <paramref name="config"/> to <paramref name="value"/>,
    /// as proleak.yml writes it. Null, or why not (an unknown key, or a value it does not take).
    /// </summary>
    public static string? Set(CoreConfig config, string key, string? value)
    {
        switch (key)
        {
            case Autotab:
            case StartHideInterface:
            case StartTimeline:
                if (value != "true" && value != "false") { return $"{key}: expected true or false"; }
                var on = value == "true";
                if (key == Autotab) { config.ReplayAutotab = on; }
                else if (key == StartHideInterface) { config.ReplayStartHideInterface = on; }
                else { config.ReplayStartTimeline = on; }
                return null;
            case Icons:
                if (ParseIcons(value) is not { } icons) { return $"{key}: expected over, alone or ground"; }
                config.ReplayAutotabIcons = icons;
                return null;
            case StartView:
                if (ParseView(value) is not { } view) { return $"{key}: expected overview, top_down or standard"; }
                config.ReplayStartView = view;
                return null;
            case BuildView:
            case FightView:
                if (ParsePhase(value) is not { } phase) { return $"{key}: expected keep, overview or top_down"; }
                if (key == BuildView) { config.ReplayBuildView = phase; }
                else { config.ReplayFightView = phase; }
                return null;
            case Overview2v2Key:
                if (ParseOverview2v2(value) is not { } overview) { return $"{key}: expected one_camera or two_cameras"; }
                config.ReplayOverview2v2 = overview;
                return null;
            case LaneMarksKey:
                if (ParseMarks(value) is not { } marks) { return $"{key}: expected off, or any of result, time and survivors, separated by commas"; }
                config.ReplayLaneMarks = marks;
                return null;
            default:
                return $"{key} is not a replay setting";
        }
    }

    /// <summary>The value of <paramref name="key"/> in <paramref name="config"/>, as proleak.yml writes it.</summary>
    public static string Get(CoreConfig config, string key) => key switch
    {
        Autotab => Bool(config.ReplayAutotab),
        Icons => Name(config.ReplayAutotabIcons),
        StartView => Name(config.ReplayStartView),
        StartHideInterface => Bool(config.ReplayStartHideInterface),
        StartTimeline => Bool(config.ReplayStartTimeline),
        BuildView => Name(config.ReplayBuildView),
        FightView => Name(config.ReplayFightView),
        Overview2v2Key => Name(config.ReplayOverview2v2),
        LaneMarksKey => Name(config.ReplayLaneMarks),
        _ => throw new ArgumentException($"{key} is not a replay setting", nameof(key)),
    };

    /// <summary>Whether <paramref name="key"/> holds its default in <paramref name="config"/>, which proleak.yml leaves out.</summary>
    public static bool IsDefault(CoreConfig config, string key) => Get(config, key) == Get(new CoreConfig(), key);

    private static string Bool(bool on) => on ? "true" : "false";
}
