using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Hooks;

namespace ProLeak.Core.Drift;

/// <summary>
/// Which ProLeak features each part of ProLeak.Game serves, so a changed game member switches off
/// only what uses it. A user is <c>Type::Method</c>; the longest matching prefix wins, and a user
/// no rule covers is an error.
/// </summary>
public static class FeatureMap
{
    public const string Core = "core";

    private static string[] Hooks(Func<HookTarget, bool> which) => HookTable.All.Where(which).Select(t => "hook." + t.Id).ToArray();

    private static readonly (string Prefix, string[] Features)[] Rules =
    {
        ("ProLeak.Game.GameServices::Build", new[] { "actions.build" }),
        ("ProLeak.Game.GameServices::Train", new[] { "actions.train" }),
        ("ProLeak.Game.GameServices::Hire", new[] { "actions.hire" }),
        ("ProLeak.Game.GameServices::Upgrade", new[] { "actions.upgrade" }),
        ("ProLeak.Game.GameServices::Pause", new[] { "actions.toggle_pause" }),
        ("ProLeak.Game.GameServices::Chat", new[] { "chat" }),
        ("ProLeak.Game.GameServices::Camera", new[] { "camera" }),
        ("ProLeak.Game.GameServices::Sound", new[] { "sounds" }),
        ("ProLeak.Game.GameServices", new[] { Core }),
        ("ProLeak.Game.Gating.", new[] { Core }),
        ("ProLeak.Game.Hooks.PurchaseHooks", new[] { "purchase.failed" }),
        ("ProLeak.Game.Hooks.UnitHooks", Hooks(t => t.Id.StartsWith("unit.", StringComparison.Ordinal) || t.Id == "hud.name")),
        ("ProLeak.Game.Hooks.InputHooks", Hooks(t => t.Id.StartsWith("input.", StringComparison.Ordinal))),
        ("ProLeak.Game.LocalServer.", new[] { "local-server", "playback" }),
        ("ProLeak.Game.Recording.PlaybackWelcome", new[] { "playback" }),
        ("ProLeak.Game.Recording.", new[] { "recorder", "playback" }),
        ("ProLeak.Game.Net.", new[] { Core }),
        ("ProLeak.Game.Requests.", new[] { "request-edits" }),
        ("ProLeak.Game.RuntimeMessages", new[] { Core }),
        ("ProLeak.Game.ProLeakPlugin::StartCapture", new[] { "capture" }),
        ("ProLeak.Game.ProLeakPlugin::StartRecording", new[] { "recorder" }),
        ("ProLeak.Game.ProLeakPlugin::WarmData", new[] { "world" }),
        ("ProLeak.Game.ProLeakPlugin", new[] { Core }),
        ("ProLeak.Game.StartupLogin", new[] { "startup.login" }),
        ("ProLeak.Game.OldLogsSnooze", new[] { "startup.old-logs" }),
        ("ProLeak.Game.GameLogMarks", new[] { "logs.mark" }),
        ("ProLeak.Game.Ui.ContinuousPlay", new[] { "local-server" }),
        ("ProLeak.Game.Ui.PovCamera", new[] { "camera" }),
        ("ProLeak.Game.Ui.SpectatorOverview", new[] { "camera" }),
        ("ProLeak.Game.Ui.ScreenPanes", new[] { "camera" }),
        ("ProLeak.Game.Ui.WatchHud", new[] { "camera" }),
        ("ProLeak.Game.Ui.WatchPhase", new[] { "camera" }),
        ("ProLeak.Game.Ui.LeakMarks", new[] { "camera" }),
        ("ProLeak.Game.Ui.PaneFloats", new[] { "camera" }),
        ("ProLeak.Game.Ui.GroundOverlay", new[] { "camera" }),
        ("ProLeak.Game.Ui.GroundCards", new[] { "camera" }),
        ("ProLeak.Game.Ui.GroundMarks", new[] { "camera" }),
        ("ProLeak.Game.Ui.GroundSwords", new[] { "camera" }),
        ("ProLeak.Game.Ui.GroundLines", new[] { "camera" }),
        ("ProLeak.Game.Ui.MouseAim", new[] { "camera" }),
        ("ProLeak.Game.World.WalkPaths", new[] { "camera" }),
        ("ProLeak.Game.Ui.LaneNight", new[] { "camera" }),
        ("ProLeak.Game.Ui.GroundArt", new[] { "camera" }),
        ("ProLeak.Game.Ui.SendIcons", new[] { "camera" }),
        ("ProLeak.Game.Ui.WatchHides", new[] { "camera" }),
        ("ProLeak.Game.Ui.FighterBars", new[] { "camera" }),
        ("ProLeak.Game.Ui.PanePicking", new[] { "camera" }),
        ("ProLeak.Game.Ui.", new[] { "ui" }),
        ("ProLeak.Game.World.", new[] { "world" }),
        ("ProLeak.Game.Advanced.", new[] { "advanced" }),
        ("ProLeak.Game.GameAssets.AssetStore", new[] { "assets.resources", "assets.sounds", "assets.music", "assets.models" }),
        ("ProLeak.Game.GameAssets.SceneAssets", new[] { "assets.map", "assets.effects", "assets.lighting" }),
        ("ProLeak.Game.GameAssets.LaneShaders", new[] { "assets.lanes" }),
    };

    /// <summary>The features <paramref name="user"/> serves; null when no rule covers it.</summary>
    public static IReadOnlyList<string>? FeaturesOf(string user)
    {
        var best = Rules.Where(r => user.StartsWith(r.Prefix, StringComparison.Ordinal)).OrderByDescending(r => r.Prefix.Length).FirstOrDefault();
        return best.Features;
    }

    /// <summary>The player actions' feature ids.</summary>
    public static readonly IReadOnlyList<string> Actions = new[] { "actions.build", "actions.train", "actions.hire", "actions.upgrade", "actions.toggle_pause" };

    /// <summary>Every feature id a rule or the game surface names.</summary>
    public static IReadOnlyCollection<string> AllFeatures =>
        Rules.SelectMany(r => r.Features).Concat(Surface.Entries.SelectMany(e => e.Features)).Distinct(StringComparer.Ordinal).ToList();
}
