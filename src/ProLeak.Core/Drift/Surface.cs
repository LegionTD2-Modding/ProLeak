using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ProLeak.Core.Drift;

public enum SurfaceKind { Type, Field, Property, Method, Event }

/// <summary>
/// One game member ProLeak reaches by name: its id, its kind, the assembly and type that declare
/// it, the member's name, its parameter types for a method that needs them (canonical names, as
/// <see cref="IlNames"/> writes them), and the ProLeak features that use it.
/// </summary>
public sealed class SurfaceEntry
{
    public SurfaceEntry(string id, SurfaceKind kind, string assembly, string typeName, string member, IReadOnlyList<string>? parameters,
        params string[] features)
    {
        Id = id;
        Kind = kind;
        Assembly = assembly;
        TypeName = typeName;
        Member = member;
        Parameters = parameters;
        Features = features;
    }

    public string Id { get; }
    public SurfaceKind Kind { get; }
    public string Assembly { get; }
    /// <summary>The declaring type's full name as reflection gives it (<c>UserDataCache`1</c> for a generic).</summary>
    public string TypeName { get; }
    public string Member { get; }
    public IReadOnlyList<string>? Parameters { get; }
    public IReadOnlyList<string> Features { get; }
}

/// <summary>
/// Every game type and member ProLeak reaches by name rather than by a compiled reference. Each
/// has a recorded fingerprint the running game is compared against; lookups go through here, so
/// a member missing on this game version resolves to null.
/// </summary>
public static class Surface
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
        | BindingFlags.DeclaredOnly;
    private const string Game = "Assembly-CSharp";
    private const string FirstPass = "Assembly-CSharp-firstpass";
    private const string Natives = "Natives";
    private const string DarkRift = "DarkRift1";
    private const string PostProcessing = "Unity.Postprocessing.Runtime";
    private const string Volume = "UnityEngine.Rendering.PostProcessing.PostProcessVolume";
    private const string Multiplayer = "Assets.Services.Multiplayer";
    private const string PlayFabApi = "Assets.Api.PlayFabApi";
    private const string GameService = "Assets.Services.Game";
    private const string Server = "DarkRift1.DarkRiftServer";
    private const string Welcome = "aag.Natives.Lib.Networking.Messages.GameServerWelcomeMessage";
    private const string Message = "aag.Natives.Lib.Networking.Common.GenericMessage";
    private const string Inspector = "Assets.Features.Dev.PropertyInspector";
    private const string Sync = "Assets.Features.Dev.SyncInspector";
    private const string ReaderWrapper = "aag.Natives.Lib.Networking.Wrappers.DarkRift1ReaderWrapper";
    private const string WriterWrapper = "aag.Natives.Lib.Networking.Wrappers.DarkRift1WriterWrapper";
    private const string Received = "Assets.Features.Core.ReceiveServerMessages";
    private const string Timeline = "aag.Natives.Lib.Collections.Timeline`1";
    private const string Actions = "aag.Natives.Lib.Collections.ActionTimeline";
    private const string StreamCamera = "Assets.Features.Dev.StreamCamera";
    private const string DevLog = "aag.Natives.Api.DeveloperApi";

    private static SurfaceEntry E(string id, SurfaceKind kind, string assembly, string type, string member, params string[] features) =>
        new(id, kind, assembly, type, member, null, features);

    private static SurfaceEntry M(string id, string assembly, string type, string member, string[] parameters, params string[] features) =>
        new(id, SurfaceKind.Method, assembly, type, member, parameters, features);

    public static readonly IReadOnlyList<SurfaceEntry> Entries = new[]
    {
        E("core.multiplayer", SurfaceKind.Type, Game, Multiplayer, "", "core"),
        E("core.network-time.now", SurfaceKind.Property, Game, "Assets.Api.NetworkTimeApi", "Now", "core"),
        E("core.multiplayer.disconnected", SurfaceKind.Event, Game, Multiplayer, "OnDisconnectedFromServer", "core"),
        E("core.multiplayer.connected", SurfaceKind.Event, Game, Multiplayer, "OnConnectionEstablished", "core"),
        E("message.serialize", SurfaceKind.Method, Natives, Message, "SerializePayload", "recorder", "playback"),
        E("message.deserialize", SurfaceKind.Method, Natives, Message, "DeserializePayload", "events", "recorder", "playback"),
        E("wire.writer", SurfaceKind.Type, Natives, WriterWrapper, "", "recorder", "playback"),
        E("wire.writer.base", SurfaceKind.Property, Natives, WriterWrapper, "BaseWriter", "recorder", "playback"),
        E("wire.reader", SurfaceKind.Type, Natives, ReaderWrapper, "", "recorder", "playback"),
        E("wire.reader.inner", SurfaceKind.Field, Natives, ReaderWrapper, "reader", "recorder", "playback"),
        E("wire.reader.stream", SurfaceKind.Property, "mscorlib", "System.IO.BinaryReader", "BaseStream", "recorder"),
        E("playback.welcome.spectate", SurfaceKind.Field, Natives, Welcome, "isSpectate", "playback"),
        E("playback.welcome.hostname", SurfaceKind.Field, Natives, Welcome, "hostname", "playback"),
        E("playback.welcome.tcp-port", SurfaceKind.Field, Natives, Welcome, "tcpPort", "playback"),
        E("playback.welcome.udp-port", SurfaceKind.Field, Natives, Welcome, "udpPort", "playback"),
        E("playback.welcome.match", SurfaceKind.Field, Natives, Welcome, "matchInfo", "playback"),
        E("playback.welcome.slot-ids", SurfaceKind.Field, Natives, Welcome, "slotIds", "playback"),
        E("playback.welcome.avatars", SurfaceKind.Field, Natives, Welcome, "avatars", "playback"),
        E("playback.welcome.names", SurfaceKind.Field, Natives, Welcome, "displayNames", "playback"),
        E("playback.welcome.total-xps", SurfaceKind.Field, Natives, Welcome, "totalXps", "playback"),
        E("playback.welcome.ratings", SurfaceKind.Field, Natives, Welcome, "ratings", "playback"),
        M("playback.playfab.refresh-info", Game, PlayFabApi, "RefreshPlayerInfo", new[] { "System.String", "System.Boolean" }, "playback"),
        E("playback.playfab.display-name", SurfaceKind.Method, Game, PlayFabApi, "GetPlayerDisplayName", "playback"),
        E("playback.playfab.combined-info", SurfaceKind.Method, Game, PlayFabApi, "GetPlayerCombinedInfo", "playback"),
        M("playback.playfab.match-history", Game, PlayFabApi, "RefreshPlayerMatchHistory", new[] { "System.String", "System.Action", "System.Boolean" },
            "playback"),
        E("playback.playfab.match-history-full", SurfaceKind.Method, Game, PlayFabApi, "RefreshPlayerMatchHistoryFull", "playback"),
        E("playback.playfab.entity-objects", SurfaceKind.Method, Game, PlayFabApi, "RefreshPlayerEntityObjects", "playback"),
        E("playback.playfab.account-info", SurfaceKind.Method, Game, PlayFabApi, "GetPlayerAccountInfoFromPlayFabId", "playback"),
        E("playback.playfab.past-season", SurfaceKind.Method, Game, PlayFabApi, "GetPlayerStatisticsPastSeason", "playback"),
        M("playback.playfab.leaderboard-around", Game, PlayFabApi, "GetLeaderboardAroundPlayer",
            new[] { "System.String", "System.String", "System.Action<System.Collections.Generic.List<PlayFab.ClientModels.PlayerLeaderboardEntry>,System.Int32>",
                "System.Int32", "System.Boolean", "System.Action<PlayFab.PlayFabError>" }, "playback"),
        E("playback.playfab.report", SurfaceKind.Method, Game, PlayFabApi, "ReportPlayer", "playback"),
        E("playback.playfab.items-cache", SurfaceKind.Field, Game, PlayFabApi, "UserItemsCache", "playback"),
        E("playback.playfab.user-data-cache", SurfaceKind.Field, Game, PlayFabApi, "UserDataRecordCache", "playback"),
        E("playback.profile-cache.set", SurfaceKind.Method, Natives, "aag.Natives.Lib.Collections.UserDataCache`1", "Set", "playback"),
        E("playback.welcome.game-id", SurfaceKind.Field, Natives, Welcome, "hexGameId", "playback"),
        E("playback.welcome.server-id", SurfaceKind.Field, Natives, Welcome, "serverId", "playback"),
        E("playback.map.player", SurfaceKind.Field, Natives, "aag.Natives.Lib.Networking.Messages.MapMessage", "player", "playback"),
        E("playback.force-player.player", SurfaceKind.Field, Natives, "aag.Natives.Lib.Networking.Messages.ForceSetPlayerIdMessage", "player", "playback"),
        E("playback.match.spectators", SurfaceKind.Field, Natives, "aag.Natives.Lib.Matchmaking.Common.Match", "Spectators", "playback"),
        E("local-server.multiplayer.z", SurfaceKind.Property, Game, Multiplayer, "Z", "local-server", "playback"),
        E("local-server.multiplayer.connect", SurfaceKind.Method, Game, Multiplayer, "Connect", "local-server", "playback"),
        E("local-server.multiplayer.last-hostname", SurfaceKind.Property, Game, Multiplayer, "LastHostname", "local-server", "recorder"),
        E("local-server.playfab.to-port-list", SurfaceKind.Method, Game, PlayFabApi, "ToPortList", "local-server", "playback"),
        E("local-server.playfab.items-cache", SurfaceKind.Field, Game, PlayFabApi, "UserItemsCache", "local-server"),
        M("local-server.playfab.monument-slots", Game, PlayFabApi, "GetMonumentSlots", new[] { "PlayFab.ClientModels.ItemInstance", "System.Boolean" },
            "local-server"),
        E("local-server.items-cache.last-value", SurfaceKind.Method, Natives, "aag.Natives.Lib.Collections.UserDataCache`1", "GetLastValue",
            "local-server"),
        E("local-server.items-cache.refresh", SurfaceKind.Method, Natives, "aag.Natives.Lib.Collections.UserDataCache`1", "RefreshAndRun",
            "local-server"),
        E("local-server.item.custom-data", SurfaceKind.Field, "PlayFab", "PlayFab.ClientModels.ItemInstance", "CustomData", "local-server"),
        E("local-server.pass.items", SurfaceKind.Field, Game, "Assets.Features.Hud.HudStore", "EquippedItemsViaPass", "local-server"),
        E("local-server.pass.until", SurfaceKind.Property, Game, "Assets.Features.Hud.HudStore", "MonthlyPassActiveUntilTicks", "local-server"),
        E("local-server.item.class", SurfaceKind.Field, "PlayFab", "PlayFab.ClientModels.ItemInstance", "ItemClass", "local-server"),
        E("local-server.item.id", SurfaceKind.Field, "PlayFab", "PlayFab.ClientModels.ItemInstance", "ItemId", "local-server"),
        M("local-server.sell-gold", Game, "Assets.Features.Hud.HudAbilityTooltips", "CalculateSellGold", new[] { "System.Int16", "System.String", "System.Single" },
            "local-server"),
        M("local-server.sell-text", Game, "Assets.Features.Hud.HudAbilityTooltips", "GetAbilityTooltip", new[] { "System.String" }, "local-server"),
        M("local-server.hud.bot-name", Game, "Assets.Api.HudApi", "GetLocalizedBotName",
            new[] { "System.UInt16", "System.Boolean", "System.Boolean", "System.String", "System.Int32" }, "local-server"),
        M("local-server.hud.chat-send", Game, "Assets.Api.HudApi", "RenderAndSendInGameChatMessage",
            new[] { "System.String", "System.Boolean", "aag.Natives.ChatMessageType", "System.Boolean" }, "local-server"),
        M("local-server.hud.bot-icon", Game, "Assets.Api.HudApi", "GetBotIcon", new[] { "System.UInt16" }, "local-server"),
        M("local-server.kings.hide-enemy", Game, "Assets.Features.Gameplay.Kings", "HideEnemyKing", new[] { "System.Int16" }, "local-server"),
        E("local-server.sync-controller.read", SurfaceKind.Method, Natives, "aag.Natives.Lib.Networking.Messages.SyncPlayerControllerMessage",
            "DeserializePayload", "local-server"),
        E("local-server.force-sync-player.read", SurfaceKind.Method, Natives, "aag.Natives.Lib.Networking.Messages.ForceSyncPlayerMessage",
            "DeserializePayload", "local-server"),
        E("local-server.welcome.read", SurfaceKind.Method, Natives, Welcome, "DeserializePayload", "local-server"),
        M("local-server.scene.seasonal", Game, "Assets.Features.Gameplay.SceneManagement", "EnableSeasonalDecorations", new[] { "System.Boolean" }, "local-server"),
        E("local-server.server.listener", SurfaceKind.Field, DarkRift, Server, "listener", "local-server", "playback"),
        M("local-server.server.close", DarkRift, Server, "Close", new[] { "System.Boolean" }, "local-server", "playback"),
        E("local-server.server.bootstrap", SurfaceKind.Method, DarkRift, Server, "FinishBootstrapping", "local-server", "playback"),
        E("ui.view.send-create", SurfaceKind.Method, FirstPass, "CoherentUIGTView", "SendCreateView", "ui"),
        E("playback.history.compact", SurfaceKind.Method, Game, "Assets.Features.Hud.HudMatchHistory", "GetCompactMatchHistoryCombined", "playback"),
        M("playback.lighting.theme", Game, "Assets.Api.EnvironmentApi", "SetLightingTheme", new[] { "System.String" }, "playback"),
        E("playback.rewind.force-synced", SurfaceKind.Field, Game, Received, "lastTimeForceSynced", "playback"),
        E("playback.rewind.west-enemies", SurfaceKind.Field, Game, Received, "lastWestEnemiesMessageNumber", "playback"),
        E("playback.rewind.east-enemies", SurfaceKind.Field, Game, Received, "lastEastEnemiesMessageNumber", "playback"),
        E("playback.rewind.rolls-number", SurfaceKind.Field, Game, Received, "mostRecentRollsMessageNumber", "playback"),
        E("playback.rewind.last-heartbeat", SurfaceKind.Field, Game, Received, "LastTimeCheck", "playback"),
        E("playback.rewind.activated", SurfaceKind.Field, Game, "Assets.Features.Gameplay.UnitModels", "lastActivatedTick", "playback"),
        E("playback.rewind.timeline-keyframes", SurfaceKind.Field, Natives, Timeline, "keyframes", "playback"),
        E("playback.rewind.timeline-numbers", SurfaceKind.Field, Natives, Timeline, "keyframeMessageNumbers", "playback"),
        E("playback.rewind.timeline-recent-tick", SurfaceKind.Field, Natives, Timeline, "mostRecentValueTick", "playback"),
        E("playback.rewind.timeline-recent", SurfaceKind.Field, Natives, Timeline, "mostRecentValue", "playback"),
        E("playback.rewind.timeline-initial", SurfaceKind.Field, Natives, Timeline, "initialValue", "playback"),
        E("playback.rewind.step-previous", SurfaceKind.Field, Natives, "aag.Natives.Lib.Collections.StepTimeline`1", "previous", "playback"),
        E("playback.rewind.actions-keyframes", SurfaceKind.Field, Natives, Actions, "keyframes", "playback"),
        E("playback.rewind.actions-index", SurfaceKind.Field, Natives, Actions, "lastIndex", "playback"),
        E("playback.rewind.actions-checked", SurfaceKind.Property, Natives, Actions, "LastTimeChecked", "playback"),
        E("playback.rewind.pulses-actions", SurfaceKind.Field, Natives, "aag.Natives.Lib.Collections.PulseTimeline`1", "timeline", "playback"),
        M("panes.lifebar-overlay", Game, StreamCamera, "CreateLifebarOverlay", new[] { "UnityEngine.Camera", "System.String" }, "camera"),
        E("panes.lifebar-sync", SurfaceKind.Type, Game, "Assets.Features.Dev.StreamLifebarOverlaySync", "", "camera"),
        E("panes.game-camera", SurfaceKind.Property, Game, "Assets.Api.EnvironmentApi", "GameCameraComponent", "camera"),
        M("panes.pick", Game, "Assets.Features.Hud.InterfaceBindings", "Run",
            new[] { "aag.Natives.ActionType", "System.Boolean", "System.Boolean", "System.Boolean", "UnityEngine.KeyCode", "System.Int32" }, "camera"),
        M("panes.pick-held", Game, "Assets.Features.Hud.InterfaceBindings", "RunHeld",
            new[] { "aag.Natives.ActionType", "System.Boolean", "System.Boolean", "System.Boolean", "UnityEngine.KeyCode", "System.Int32" }, "camera"),
        M("panes.click", Game, "Assets.Api.InputApi", "ClickScreen", new[] { "Assets.MouseButtonType", "UnityEngine.Vector3" }, "camera"),
        M("panes.box-start", Game, "Assets.Api.SelectionApi", "StartBoxSelection", new[] { "UnityEngine.Vector2" }, "camera"),
        M("panes.box-begin", Game, "Assets.Api.SelectionApi", "BeginDragBoxSelection", new[] { "UnityEngine.Vector2" }, "camera"),
        M("panes.box-drag", Game, "Assets.Api.SelectionApi", "DragBoxSelection", new[] { "UnityEngine.Vector2" }, "camera"),
        M("panes.box-end", Game, "Assets.Api.SelectionApi", "EndBoxSelection", new[] { "UnityEngine.Vector2" }, "camera"),
        E("panes.range-circles", SurfaceKind.Field, Game, "Assets.Features.Hud.RangeCircles", "rangeCircles", "camera"),
        E("panes.blur-volume", SurfaceKind.Type, PostProcessing, Volume, "", "camera"),
        E("panes.blur-profile", SurfaceKind.Property, PostProcessing, Volume, "profile", "camera"),
        E("panes.blur-settings", SurfaceKind.Field, PostProcessing, "UnityEngine.Rendering.PostProcessing.PostProcessProfile", "settings", "camera"),
        E("panes.blur-active", SurfaceKind.Field, PostProcessing, "UnityEngine.Rendering.PostProcessing.PostProcessEffectSettings", "active", "camera"),
        E("panes.motion-blur", SurfaceKind.Type, PostProcessing, "UnityEngine.Rendering.PostProcessing.MotionBlur", "", "camera"),
        E("panes.ability-range-circles", SurfaceKind.Field, Game, "Assets.Features.Hud.RangeCircles", "abilityRangeCircles", "camera"),
        E("panes.aura-containers", SurfaceKind.Field, Game, "Assets.Features.Hud.RangeCircles", "auraContainers", "camera"),
        E("panes.aoi-off", SurfaceKind.Field, Game, "Assets.Features.Gameplay.AreaOfInterest", "forceDisableAOI", "camera"),
        E("overview.camera", SurfaceKind.Type, Game, StreamCamera, "", "camera"),
        M("overview.hearing", Game, "Assets.Features.Gameplay.AudioPlayers", "ApplyHearingRange", new[] { "UnityEngine.AudioSource" }, "camera"),
        E("overview.fader", SurfaceKind.Field, Game, StreamCamera, "fader", "camera"),
        E("overview.main-view", SurfaceKind.Field, Game, StreamCamera, "MainCameraPosition", "camera"),
        E("overview.west-king", SurfaceKind.Field, Game, StreamCamera, "WestTeamKingCamera", "camera"),
        E("overview.east-king", SurfaceKind.Field, Game, StreamCamera, "EastTeamKingCamera", "camera"),
        E("overview.shadow-reach", SurfaceKind.Field, Game, StreamCamera, "StreamMainCameraShadowDistance", "camera"),
        E("overview.fader-type", SurfaceKind.Type, Game, "Assets.Features.Dev.StreamCameraFader", "", "camera"),
        E("overview.fader-banners", SurfaceKind.Method, Game, "Assets.Features.Dev.StreamCameraFader", "ClearGameEndBanners", "camera"),
        E("overview.fader-results", SurfaceKind.Method, Game, "Assets.Features.Dev.StreamCameraFader", "SetGameEndResults", "camera"),
        E("overview.fader-crossfade", SurfaceKind.Method, Game, "Assets.Features.Dev.StreamCameraFader", "CrossFade", "camera"),
        E("overview.camera-locked", SurfaceKind.Field, Game, "Assets.Features.Gameplay.GameCamera", "locked", "camera"),
        E("overview.camera-cinematic", SurfaceKind.Field, Game, "Assets.Features.Gameplay.GameCamera", "cinematic", "camera"),
        M("watch.scoreboard", Game, "Assets.Api.HudApi", "EnableScoreboard", new[] { "System.Boolean" }, "camera"),
        M("watch.focus", Game, "Assets.Api.CameraApi", "FocusCameraOnSelectedUnitOrBuilder", Array.Empty<string>(), "camera"),
        M("pov.game-keys", Game, "Assets.Services.PlayerInput", "TriggerOnKeyboardInput", Array.Empty<string>(), "camera"),
        M("pov.game-clicks", Game, "Assets.Services.PlayerInput", "TriggerOnRaycastedInput", Array.Empty<string>(), "camera"),
        M("ui.right-click-ping", Game, "Assets.Features.Hud.HudOptions", "get_EnableRightClickToPing", Array.Empty<string>(), "ui"),
        M("debug.wave-number", Game, "Assets.Api.HudApi", "SetWaveNumber", new[] { "System.Int32" }, "ui"),
        M("waves.fighter-bar", Game, "Assets.Api.HudApi", "RefreshHudSource", new[] { "aag.Natives.HudSection" }, "ui"),
        M("waves.next-wave", Game, "Assets.Api.HudApi", "GetNextWaveNumber", Array.Empty<string>(), "ui"),
        E("bar.mouse-over-hud", SurfaceKind.Property, Game, GameService + "+HudConstraints", "IsMouseOverHudCoherent", "ui"),
        E("ui.aimer", SurfaceKind.Field, Game, "Assets.Api.HudApi", "aimer", "ui"),
        E("pov.menu-open", SurfaceKind.Property, Game, GameService + "+HudConstraints", "IsMenuActive", "camera"),
        E("pov.chat-open", SurfaceKind.Property, Game, GameService + "+HudConstraints", "IsChatActive", "camera"),
        E("watch.ping-event", SurfaceKind.Field, Game, "Assets.Features.Hud.MinimapGraphics", "OnPing", "camera"),
        E("watch.ping-sounds", SurfaceKind.Type, Game, "Assets.Features.Hud.HudSounds", "", "camera"),
        M("watch.versus", Game, "Assets.Features.Hud.HudMasteries", "ShowVersusWindow", new[] { "Coherent.UIGT.View" }, "camera"),
        E("watch.unit-focused", SurfaceKind.Field, Game, "Assets.Api.SelectionApi", "OnUnitFocused", "camera"),
        E("watch.unit-hovered", SurfaceKind.Field, Game, "Assets.Api.SelectionApi", "OnUnitHovered", "camera"),
        E("watch.world-tooltips", SurfaceKind.Type, Game, "Assets.Features.Hud.WorldTooltips", "", "camera"),
        E("watch.gaia-pointers", SurfaceKind.Type, Game, "Assets.Features.Gameplay.GaiaShieldVfx", "", "camera"),
        E("watch.mindwarp-pointers", SurfaceKind.Type, Game, "Assets.Features.Gameplay.MindwarpVfx", "", "camera"),
        E("watch.devotion-pointers", SurfaceKind.Type, Game, "Assets.Features.Gameplay.DevotionVfx", "", "camera"),
        E("watch.dominion-pointers", SurfaceKind.Type, Game, "Assets.Features.Gameplay.DominionVfx", "", "camera"),
        M("watch.chat-output", Game, "Assets.Api.HudApi", "WriteGameChatOutput", new[] { "System.String" }, "camera"),
        E("watch.chat-rendered", SurfaceKind.Field, Game, "Assets.Features.Chat.ChatInGame", "OnChatMessageRendered", "camera"),
        M("watch.player-ping", Game, "Assets.Features.Hud.HudSounds", "IsPlayerPlacedPing", new[] { "aag.Natives.PingType" }, "camera"),
        M("watch.bounty-text", Game, "Assets.Api.VfxApi", "CreateBountyText", new[] { "System.String", "aag.Natives.Lib.Primitives.Point" }, "camera"),
        M("watch.heal-text", Game, "Assets.Api.VfxApi", "CreateHealText", new[] { "System.String", "aag.Natives.Lib.Primitives.Point" }, "camera"),
        M("watch.damage-text", Game, "Assets.Api.VfxApi", "CreateDamageText",
            new[] { "System.Int32", "aag.Natives.Lib.Primitives.Point", "aag.Natives.Lib.Primitives.Point", "aag.Natives.FloatingTextStyle" }, "camera"),
        M("watch.end-music", Game, "Assets.Api.SfxApi", "PlayBackgroundMusic", new[] { "System.String" }, "camera"),
        M("watch.full-screen-effect", Game, "Assets.Features.Hud.HudVfx", "EnableFullScreenEffect", new[] { "Assets.FullScreenEffectType", "System.Boolean" }, "camera"),
        M("game.json-write", "Newtonsoft.Json", "Newtonsoft.Json.JsonConvert", "SerializeObject", new[] { "System.Object" }, "world"),
        M("watch.hud-sound", Game, "Assets.Features.Hud.HudSounds", "TryPlaySound", new[] { "System.String", "System.Boolean" }, "camera"),
        M("watch.wave-tooltip", Game, "Assets.Features.Hud.HudMasthead", "GetWaveTooltipText", new[] { "System.Int32" }, "camera"),
        E("watch.loading-stickers", SurfaceKind.Field, Game, "Assets.Features.Hud.HudLoadingScreen", "lastLoadingStickerProperties", "camera"),
        E("watch.enemy-lane-glows", SurfaceKind.Field, Game, "Assets.Features.Gameplay.GridOverlay", "enemyLaneGlows", "camera"),
        E("lanes.grid-overlays", SurfaceKind.Field, Game, "Assets.Features.Gameplay.GridOverlay", "gridOverlays", "assets.lanes", "local-server"),
        E("lanes.build-cursor", SurfaceKind.Field, Game, "Assets.States.Objects.GridAimer", "SavedGridAimer", "assets.lanes"),
        E("lanes.build-cursor-cells", SurfaceKind.Field, Game, "Assets.States.Objects.GridAimer", "Cells", "assets.lanes"),
        E("watch.merc-icon-player", SurfaceKind.Field, Game, "Assets.States.Components.MercenaryIconHandler", "player", "camera"),
        E("watch.guild-emblems", SurfaceKind.Field, Game, "Assets.Features.Gameplay.GuildEmblems", "guildEmblemContainers", "camera"),
        E("watch.upgrade-arrows", SurfaceKind.Field, Game, "Assets.Features.Hud.HudUpgradeAvailable", "savedUpgradeAvailableVfx", "camera"),
        M("watch.click-me", Game, "Assets.Features.Gameplay.BuffVfx", "CreateBuff", new[] { "System.Int16", "System.String", "System.Boolean" }, "camera"),
        M("playback.board.activate", Game, "Assets.Features.Gameplay.UnitModels", "RunActivateUnit", new[] { "System.Int16", "System.Int64", "System.Boolean" }, "playback"),
        M("playback.board.make-model", Game, "Assets.Features.Core.Rendering", "CreateUnitModel", new[] { "System.Int16", "System.String", "System.Action" }, "playback"),
        M("playback.board.file-tower", Game, "Assets.Features.NewTower", "ShowTowerOnScoreboard", new[] { "System.Int16", "aag.Natives.Lib.Primitives.Point", "System.String", "System.UInt16" }, "playback"),
        M("playback.quiet.sound-at-point", Game, "Assets.Api.SfxApi", "PlaySoundAtPoint", new[] { "System.String", "aag.Natives.Lib.Primitives.Point", "System.Boolean", "System.Int32", "System.Int16" }, "playback"),
        M("playback.quiet.clip-at-point", Game, "Assets.Api.SfxApi", "PlaySoundAtPoint", new[] { "UnityEngine.AudioClip", "aag.Natives.Lib.Primitives.Point", "System.Int32", "System.Int16" }, "playback"),
        M("playback.quiet.loud-clip-at-point", Game, "Assets.Api.SfxApi", "PlayHighPrioritySoundAtPoint", new[] { "UnityEngine.AudioClip", "aag.Natives.Lib.Primitives.Point" }, "playback"),
        M("playback.quiet.unit-sound", Game, "Assets.Api.SfxApi", "PlaySoundFromUnit", new[] { "System.String", "System.Int16" }, "playback"),
        M("playback.quiet.what-sound", Game, "Assets.Api.SfxApi", "PlayUnitWhatSound", new[] { "System.Int16", "System.String" }, "playback"),
        M("playback.quiet.death-sound", Game, "Assets.Api.SfxApi", "PlayUnitDeathSound", new[] { "System.Int16", "System.String" }, "playback"),
        M("playback.quiet.global-sound", Game, "Assets.Api.SfxApi", "PlayGlobalSound", new[] { "UnityEngine.AudioClip" }, "playback"),
        E("ui.hud.register-bindings", SurfaceKind.Method, Game, "Assets.Controllers.HudController", "RegisterBindings", "ui"),
        E("ui.hud.view", SurfaceKind.Field, Game, "Assets.Controllers.HudController", "view", "ui"),
        E("ui.codex.light", SurfaceKind.Field, Game, "Assets.Features.Hud.HudCodex", "light", "ui"),
        E("ui.codex.preview-refreshed", SurfaceKind.Event, Game, "Assets.Features.Hud.HudCodex", "OnRefreshPreviewUnit", "ui"),
        M("ui.view.bind-call", "CoherentUIGTNet", "Coherent.UIGT.View", "BindCall", new[] { "System.String", "System.Delegate" }, "ui"),
        M("ui.panel.buffs", Game, "Assets.Features.Hud.HudUnits+HudBuffProperties", "CreateBuffs", new[] { "System.Int16" }, "ui"),
        E("ui.panel.last-life", SurfaceKind.Field, Game, "Assets.Features.Hud.HudUnits", "lastUnitHp", "ui"),
        E("ui.panel.last-mana", SurfaceKind.Field, Game, "Assets.Features.Hud.HudUnits", "lastUnitMana", "ui"),
        E("ui.panel.last-bonus-unit", SurfaceKind.Field, Game, "Assets.Features.Hud.HudUnits", "lastUnitForBonusDamage", "ui"),
        E("ui.panel.last-reduction-unit", SurfaceKind.Field, Game, "Assets.Features.Hud.HudUnits", "lastUnitForDamageReduction", "ui"),
        E("ui.panel.last-regen-unit", SurfaceKind.Field, Game, "Assets.Features.Hud.HudUnits", "lastUnitForRegen", "ui"),
        E("ui.panel.last-attack-unit", SurfaceKind.Field, Game, "Assets.Features.Hud.HudUnits", "lastUnitForAttackTarget", "ui"),
        E("ui.panel.last-targeted-unit", SurfaceKind.Field, Game, "Assets.Features.Hud.HudUnits", "lastUnitForAttackTargetedBy", "ui"),
        E("ui.panel.last-buffs-unit", SurfaceKind.Field, Game, "Assets.Features.Hud.HudUnits", "lastTargetBuffsUnit", "ui"),
        E("local-server.inspector.enabled", SurfaceKind.Property, Game, Sync, "Enabled", "local-server"),
        E("local-server.inspector.properties", SurfaceKind.Field, Game, Inspector, "properties", "local-server"),
        E("local-server.inspector.positions", SurfaceKind.Field, Game, Inspector, "positions", "local-server"),
        E("local-server.inspector.lines", SurfaceKind.Field, Game, Inspector, "lines", "local-server"),
        E("local-server.inspector.arrows", SurfaceKind.Field, Game, Inspector, "arrows", "local-server"),
        E("local-server.inspector.property-name", SurfaceKind.Field, Game, Inspector + "+DebugProperty", "Name", "local-server"),
        E("local-server.inspector.property-value", SurfaceKind.Field, Game, Inspector + "+DebugProperty", "PropertyValue", "local-server"),
        M("local-server.inspector.position-render", Game, Inspector + "+DebugPosition", "Render", Array.Empty<string>(), "local-server"),
        E("local-server.inspector.position-get", SurfaceKind.Field, Game, Inspector + "+DebugPosition", "GetPosition", "local-server"),
        E("local-server.inspector.position-color", SurfaceKind.Field, Game, Inspector + "+DebugPosition", "GetColor", "local-server"),
        E("local-server.inspector.position-pin", SurfaceKind.Field, Game, Inspector + "+DebugPosition", "pin", "local-server"),
        E("local-server.inspector.line-get", SurfaceKind.Field, Game, Inspector + "+DebugLine", "getLine", "local-server"),
        E("local-server.inspector.line-color", SurfaceKind.Field, Game, Inspector + "+DebugLine", "color", "local-server"),
        E("local-server.inspector.arrow-ray", SurfaceKind.Field, Game, Inspector + "+DebugArrow", "GetRay", "local-server"),
        E("local-server.inspector.arrow-color", SurfaceKind.Field, Game, Inspector + "+DebugArrow", "Color", "local-server"),
        E("local-server.inspector.arrow-length", SurfaceKind.Field, Game, Inspector + "+DebugArrow", "length", "local-server"),
        E("local-server.inspector.views", SurfaceKind.Field, Game, "Assets.Api.ClientApi", "onDebugViewEnabled", "local-server"),
        E("local-server.inspector.frame-title", SurfaceKind.Field, Game, "Assets.States.Components.DebugFrame", "titleText", "local-server"),
        E("world.game.z", SurfaceKind.Property, Game, GameService, "Z", "world"),
        E("world.stand-ins.processors", SurfaceKind.Field, Game, Multiplayer, "MessageProcessor", "world"),
        E("world.game.units", SurfaceKind.Field, Game, GameService, "Units", "world"),
        E("world.game.selected", SurfaceKind.Field, Game, GameService, "SelectedUnits", "world"),
        M("world.select-unit", Game, "Assets.Api.SelectionApi", "SelectUnit", new[] { "System.Int16" }, "world"),
        M("world.deselect-unit", Game, "Assets.Api.SelectionApi", "DeselectUnit", new[] { "System.Int16" }, "world"),
        M("world.clear-selection", Game, "Assets.Api.SelectionApi", "ClearSelection", Array.Empty<string>(), "world"),
        E("world.globals.lane-region", SurfaceKind.Field, Game, "Assets.Features.Globals", "LaneRegion", "world"),
        E("world.lifebars", SurfaceKind.Field, Game, "Assets.Features.Gameplay.UnitLifebars", "Lifebars", "world"),
        E("world.lifebar.container", SurfaceKind.Field, Game, "Assets.States.Objects.LifebarContainer", "Container", "world"),
        E("world.field-table.dict", SurfaceKind.Field, "GameData", "aag.GameData.Reader.FieldTable", "dict", "world"),
        E("sounds.hud.stored-clips", SurfaceKind.Field, Game, "Assets.Features.Hud.HudSounds", "storedClips", "sounds", "assets.resources"),
        E("assets.resources", SurfaceKind.Field, Natives, "aag.Natives.Extensions", "loadedResources", "assets.resources", "assets.sounds", "assets.music"),
        E("assets.loading.add-tasks", SurfaceKind.Event, Game, "Assets.Features.Core.MapData", "OnAddLoadingTasks", "assets.resources"),
        M("assets.loading.add-task", Game, "Assets.Features.Gameplay.LoadingScreen", "AddLoadingTask", new[] { "System.Collections.IEnumerator" },
            "assets.resources"),
        M("assets.loading.finish-task", Game, "Assets.Features.Gameplay.LoadingScreen", "FinishTask", Array.Empty<string>(), "assets.resources"),
        M("assets.effects.initialize", Game, "Assets.Helpers", "InitializeVfx", new[] { "PopcornFX.PKFxEmitter", "System.String" }, "assets.effects"),
        E("assets.hitbox.on-hover", SurfaceKind.Field, Game, "Assets.Engine.Components.Hitbox", "OnHover", "assets.map"),
        E("assets.hitbox.on-unhover", SurfaceKind.Field, Game, "Assets.Engine.Components.Hitbox", "OnUnhover", "assets.map"),
        E("assets.hitbox.on-click", SurfaceKind.Field, Game, "Assets.Engine.Components.Hitbox", "OnClick", "assets.map"),
        M("assets.lighting.theme", Game, "Assets.Api.EnvironmentApi", "SetLightingTheme", new[] { "System.String" }, "assets.lighting"),
        M("assets.music.play-clips", Game, "Assets.Api.SfxApi", "PlayBackgroundMusic", new[] { "UnityEngine.AudioClip[]" }, "assets.music"),
        M("startup.login.try", Game, "Assets.Features.Lobby.Login", "TryLoginIfReady", Array.Empty<string>(), "startup.login"),
        M("startup.old-logs.hud-event", Game, "Assets.Api.HudApi", "TriggerHudEvent", new[] { "System.String", "System.String" }, "startup.old-logs"),
        M("logs.mark.write", Natives, DevLog, "LogCanvas", new[] { "System.String" }, "logs.mark"),
        M("logs.mark.new-file", Natives, DevLog, "StartNewLogfile", new[] { "System.String" }, "logs.mark"),
        M("logs.mark.renamed", Natives, DevLog, "RenameHtmlLogPath", new[] { "System.String", "System.Boolean" }, "logs.mark"),
        M("logs.mark.server", DarkRift, "DarkRift1.Interface", "LogWarning", new[] { "System.String" }, "logs.mark"),
        E("request-edits.emote-items", SurfaceKind.Field, Game, "Assets.Features.Hud.PingWheel", "emoteItems", "request-edits"),
        M("request-edits.emote-animation", Game, "Assets.Features.Hud.HudOptions", "GetEmoteAnimationType", new[] { "System.String" }, "request-edits"),
    };

    private static readonly Dictionary<string, SurfaceEntry> ById = Entries.ToDictionary(e => e.Id, StringComparer.Ordinal);

    /// <summary>The entry with this id; an id that is not listed is a programming error.</summary>
    public static SurfaceEntry Entry(string id) =>
        ById.TryGetValue(id, out var e) ? e : throw new ArgumentException($"no game surface entry '{id}'", nameof(id));

    /// <summary>The entry's declaring type, in <paramref name="assembly"/>; null when it has none.</summary>
    public static Type? TypeIn(Assembly assembly, string id)
    {
        var e = Entry(id);
        return assembly.GetType(e.TypeName, throwOnError: false);
    }

    /// <summary>The entry's field on <paramref name="type"/> or one of its base types; null when there is none.</summary>
    public static FieldInfo? Field(Type type, string id) => Find(type, Expect(id, SurfaceKind.Field), (t, e) => t.GetField(e.Member, All));

    public static PropertyInfo? Property(Type type, string id) =>
        Find(type, Expect(id, SurfaceKind.Property), (t, e) => t.GetProperties(All).FirstOrDefault(p => p.Name == e.Member));

    public static EventInfo? Event(Type type, string id) => Find(type, Expect(id, SurfaceKind.Event), (t, e) => t.GetEvent(e.Member, All));

    /// <summary>
    /// The entry's method on <paramref name="type"/> or a base type, matching its parameter types
    /// when the entry lists them; null when there is none or, without parameter types, more than one.
    /// </summary>
    public static MethodInfo? Method(Type type, string id) => Find(type, Expect(id, SurfaceKind.Method), (t, e) =>
    {
        var named = t.GetMethods(All).Where(m => m.Name == e.Member).ToList();
        if (e.Parameters != null)
        {
            return named.FirstOrDefault(m => m.GetParameters().Select(p => IlNames.Type(p.ParameterType)).SequenceEqual(e.Parameters));
        }
        return named.Count == 1 ? named[0] : null;
    });

    private static SurfaceEntry Expect(string id, SurfaceKind kind)
    {
        var e = Entry(id);
        return e.Kind == kind ? e : throw new ArgumentException($"game surface entry '{id}' is a {e.Kind}, not a {kind}", nameof(id));
    }

    private static T? Find<T>(Type type, SurfaceEntry e, Func<Type, SurfaceEntry, T?> on) where T : class
    {
        for (var t = type; t != null; t = t.BaseType)
        {
            var found = on(t, e);
            if (found != null) { return found; }
        }
        return null;
    }
}
