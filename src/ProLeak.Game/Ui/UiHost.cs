using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ProLeak.Core.Logging;
using ProLeak.Core.Runtime;
using ProLeak.Core.Ui;

namespace ProLeak.Game.Ui;

/// <summary>
/// Puts ProLeak's scripts into the game's Coherent page and carries messages both ways.
/// Writes files at startup; touches game objects only from the game's own callbacks.
/// </summary>
internal sealed class UiHost
{
    private const string Folder = "proleak";
    private const string Gateway = "proleak_gateway.html";
    private const string CavePage = "mercenaryicons.html";
    private const string CaveCopy = "proleak_mercenaryicons.html";
    private static readonly string[] Assets =
    {
        "bootstrap.js", "menu.js", "render.js", "panels.js", "logo.js", "playbar.js", "loading.js", "history.js", "overview.js", "waves.js", "hudchat.js",
        "stickers.js", "cards.js", "proleak.css", "boards.js", "logo-base.svg", "logo-a.svg", "logo-b.svg", "logo-c.svg",
        "bot-base.svg", "bot-a.svg", "bot-b.svg", "bot-c.svg", "mode-card.gif", "classic-card.gif", "caveicons.js", "cameras.js", "optionsback.js", "gamemenu.js", "sliders.js",
        "hud.js", "redraw.js", "navigate.js", "tooltips.js", "barpicker.js", "players.js", "speed.js", "wavevotes.js", "wavetypes.js", "party.js", "lobbygame.js",
        "debug/sandbox-start.png", "debug/sandbox-start-hover.png", "debug/sandbox-clear.png", "debug/sandbox-clear-hover.png",
        "debug/sandbox-pause.png", "debug/sandbox-pause-hover.png", "debug/sandbox-pause-on.png", "debug/sandbox-pause-on-hover.png",
        "debug/sandbox-unlock.png", "debug/sandbox-unlock-hover.png", "debug/sandbox-lock.png", "debug/sandbox-lock-hover.png",
        "debug/sandbox-help.png", "debug/sandbox-help-hover.png",
    };
    private static UiHost? _instance;

    /// <summary>Whether the sends over each lane's cave are counted (the setting): read as each game's views are made.</summary>
    public static Func<bool> CountCaveSends { get; set; } = () => true;

    /// <summary>The player pressed the game's button for the last end screen.</summary>
    public event Action? EndScreenAsked;

    /// <summary>The player clicked one of a mode's unit spells: its key and the unit's id, as JSON.</summary>
    public event Action<string>? SpellClicked;

    /// <summary>The player pressed the restart button on the card of an installed ProLeak update.</summary>
    public event Action? RestartAsked;

    /// <summary>A control of the playback bar was used (pause, play, rate, seek, previous, next, quit), with its value.</summary>
    public event Action<string, float>? PlaybackButton;

    private readonly string _aeon;
    private readonly Harmony _harmony;
    private readonly LogHub _log;
    private readonly UiOutbox _outbox = new(new SystemClock());
    private bool _abandonLogged;
    private bool _enabled;

    /// <summary>The game's UI folder (AeonGT).</summary>
    public string Aeon => _aeon;

    public UiHost(string gameRoot, Harmony harmony, LogHub log)
    {
        _aeon = Path.Combine(gameRoot, "Legion TD 2_Data", "uiresources", "AeonGT");
        _harmony = harmony;
        _log = log;
    }

    public event Action<string>? FromJs;

    /// <summary>The page reports what it shows (a HUD action's tooltip, a player's profile or loading card): the event's name and fields.</summary>
    public event Action<string, Dictionary<string, object?>>? PageEvent;

    /// <summary>The game bound its UI view: the game is running. Raised on the main thread.</summary>
    public event Action? Bound;

    /// <summary>
    /// Copies a game mode's card picture into ProLeak's UI folder: its path from the HUD's image
    /// folder (<c>hud/img</c>).
    /// </summary>
    public string ShareModeImage(string owner, string path)
    {
        var dir = Path.Combine(_aeon, Folder, "modes", owner);
        Directory.CreateDirectory(dir);
        var name = Path.GetFileName(path);
        File.Copy(path, Path.Combine(dir, name), overwrite: true);
        return "../../" + Folder + "/modes/" + owner + "/" + name;
    }

    /// <summary>A plugin's picture for the ground, copied into ProLeak's UI folder: its address from the UI's root.</summary>
    public string ShareGroundImage(string owner, string path)
    {
        var dir = Path.Combine(_aeon, Folder, "ground", owner);
        Directory.CreateDirectory(dir);
        var name = Path.GetFileName(path);
        File.Copy(path, Path.Combine(dir, name), overwrite: true);
        return Folder + "/ground/" + owner + "/" + name;
    }

    /// <summary>
    /// Copies a plugin's icon into ProLeak's UI folder: its address from the UI's root, which
    /// changes with the file so the view shows a new icon.
    /// </summary>
    public string SharePluginIcon(string id, string path)
    {
        var dir = Path.Combine(_aeon, Folder, "icons", id);
        Directory.CreateDirectory(dir);
        var name = Path.GetFileName(path);
        File.Copy(path, Path.Combine(dir, name), overwrite: true);
        var stamp = File.GetLastWriteTimeUtc(path).Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return Folder + "/icons/" + id + "/" + name + "?v=" + stamp;
    }

    public void Install()
    {
        Remove();
        var html = File.ReadAllText(Path.Combine(_aeon, "gateway.html"));
        var tags = "<link rel=\"stylesheet\" href=\"proleak/proleak.css\">"
                   + "<script src=\"proleak/menu.js\"></script>"
                   + "<script src=\"proleak/render.js\"></script>"
                   + "<script src=\"proleak/panels.js\"></script>"
                   + "<script src=\"proleak/logo.js\"></script>"
                   + "<script src=\"proleak/speed.js\"></script>"
                   + "<script src=\"proleak/playbar.js\"></script>"
                   + "<script src=\"proleak/loading.js\"></script>"
                   + "<script src=\"proleak/history.js\"></script>"
                   + "<script src=\"proleak/overview.js\"></script>"
                   + "<script src=\"proleak/cameras.js\"></script>"
                   + "<script src=\"proleak/waves.js\"></script>"
                   + "<script src=\"proleak/wavevotes.js\"></script>"
                   + "<script src=\"proleak/wavetypes.js\"></script>"
                   + "<script src=\"proleak/boards.js\"></script>"
                   + "<script src=\"proleak/redraw.js\"></script>"
                   + "<script src=\"proleak/hud.js\"></script>"
                   + "<script src=\"proleak/navigate.js\"></script>"
                   + "<script src=\"proleak/tooltips.js\"></script>"
                   + "<script src=\"proleak/barpicker.js\"></script>"
                   + "<script src=\"proleak/players.js\"></script>"
                   + "<script src=\"proleak/hudchat.js\"></script>"
                   + "<script src=\"proleak/stickers.js\"></script>"
                   + "<script src=\"proleak/cards.js\"></script>"
                   + "<script src=\"proleak/party.js\"></script>"
                   + "<script src=\"proleak/lobbygame.js\"></script>"
                   + "<script src=\"proleak/optionsback.js\"></script>"
                   + "<script src=\"proleak/gamemenu.js\"></script>"
                   + "<script src=\"proleak/sliders.js\"></script>"
                   + "<script src=\"proleak/bootstrap.js\"></script>";
        var injected = GatewayInjector.Inject(html, tags);
        if (injected == null)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, "gateway.html has no </body>; the ProLeak UI is disabled");
            return;
        }
        Directory.CreateDirectory(Path.Combine(_aeon, Folder));
        foreach (var name in Assets)
        {
            using var s = typeof(UiHost).Assembly.GetManifestResourceStream("ProLeak.Game.ui." + name)
                ?? throw new InvalidOperationException(name + " is not embedded");
            var to = Path.Combine(_aeon, Folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            using var file = File.Create(to);
            s.CopyTo(file);
        }
        WriteSolidPictures();
        File.WriteAllText(Path.Combine(_aeon, Gateway), injected);
        // The sends over each lane's cave, each kind once with its count (caveicons.js).
        var cave = Path.Combine(_aeon, CavePage);
        if (File.Exists(cave) && GatewayInjector.Inject(File.ReadAllText(cave), "<script src=\"proleak/caveicons.js\"></script>"
                + "<script>ProLeakCaveIcons.install(document, engine, window.ReactDOM);</script>") is { } counted)
        {
            File.WriteAllText(Path.Combine(_aeon, CaveCopy), counted);
        }
        _instance = this;
        Patches.Install(_harmony, GameSurface.Method("ui.view.send-create") ?? throw new InvalidOperationException("the game has no CoherentUIGTView.SendCreateView"),
            "ui", prefix: new HarmonyMethod(typeof(UiHost), nameof(SendCreateViewPrefix)));
        Patches.Install(_harmony, GameSurface.Method("ui.hud.register-bindings") ?? throw new InvalidOperationException("the game has no HudController.RegisterBindings"),
            "ui", postfix: new HarmonyMethod(typeof(UiHost), nameof(RegisterBindingsPostfix)));
        _enabled = true;
    }

    // The game's faint pictures the UI shows solid (SolidAlpha), put into ProLeak's UI folder from
    // the copies made once from the game's own (SolidPixels.Cache); one that cannot be made is
    // copied as it is.
    private void WriteSolidPictures()
    {
        foreach (var picture in ProLeak.Core.Ui.SolidAlpha.UiPictures)
        {
            var to = Path.Combine(_aeon, ProLeak.Core.Ui.SolidAlpha.Address(Folder, picture));
            try
            {
                var png = File.ReadAllBytes(Path.Combine(_aeon, picture));
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.WriteAllBytes(to, SolidPixels.Of(picture, png) ?? png);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                _log.Log(LogHub.CoreSource, LogLevel.Warning, "solid copy of " + picture + ": " + e.Message);
            }
        }
    }

    /// <summary>Removes generated files (start and exit).</summary>
    public void Remove()
    {
        try
        {
            var dir = Path.Combine(_aeon, Folder);
            if (Directory.Exists(dir)) { Directory.Delete(dir, true); }
            foreach (var (_, copy) in UiPages.All)
            {
                var page = Path.Combine(_aeon, copy);
                if (File.Exists(page)) { File.Delete(page); }
            }
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, "removing UI files: " + e.Message);
        }
    }

    /// <summary>Drops every message not shown yet: ProLeak stopped at the start.</summary>
    public void Discard() => _outbox.Discard();

    public void Send(string json)
    {
        if (_enabled && !_outbox.Enqueue(json)) { LogAbandoned(); }
    }

    private void LogAbandoned()
    {
        if (_abandonLogged) { return; }
        _abandonLogged = true;
        _log.Log(LogHub.CoreSource, LogLevel.Error, "UI disabled: the game page never reported ready; UI messages are dropped");
    }

    /// <summary>Main thread, from the frame pump.</summary>
    public void Flush()
    {
        var batch = _outbox.Drain();
        if (_outbox.Abandoned) { LogAbandoned(); }
        foreach (var json in batch)
        {
            try { global::Assets.Api.HudApi.TriggerHudEvent("proleak", json); }
            catch (Exception e) { _log.Log(LogHub.CoreSource, LogLevel.Error, "UI send: " + e.Message); }
        }
    }

    [PatchBody]
    private static void SendCreateViewPrefix(ref string ___m_Page, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            // A copy that was never written (the game's page lacked a body) leaves the game's page.
            if (UiPages.Redirect(___m_Page, CountCaveSends()) is { } copy && _instance is { } host && File.Exists(Path.Combine(host._aeon, Path.GetFileName(copy))))
            {
                ___m_Page = copy;
            }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    [PatchBody]
    private static void RegisterBindingsPostfix(object __instance, MethodBase __originalMethod)
    {
        var host = _instance;
        if (host == null || !PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            var view = ProLeak.Core.Drift.Surface.Field(__instance.GetType(), "ui.hud.view")?.GetValue(__instance)
                ?? throw new InvalidOperationException("the HUD has no view on this game version");
            UnitPanels.HudView = view as Coherent.UIGT.View;
            var bind = ProLeak.Core.Drift.Surface.Method(view.GetType(), "ui.view.bind-call")
                ?? throw new InvalidOperationException("the HUD's view has no BindCall on this game version");
            bind.Invoke(view, new object[] { "ProLeakCall", new Action<string>(host.OnJs) });
            host._outbox.MarkBound();
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        try
        {
            host.Bound?.Invoke();
        }
        catch (Exception e)
        {
            host._log.Log(LogHub.CoreSource, LogLevel.Error, "after UI binding: " + e);
        }
    }

    private void OnJs(string json)
    {
        try
        {
            var m = UiProtocol.Incoming(json);
            if (m == null)
            {
                _log.Log(LogHub.CoreSource, LogLevel.Warning, "UI message dropped: " + UiProtocol.LastRefusal);
                return;
            }
            if (m.Op == "ready")
            {
                _outbox.MarkReady();
                return;
            }
            if (m.Op == "postgame.reopen")
            {
                EndScreenAsked?.Invoke();
                return;
            }
            if (m.Op == "core.restart")
            {
                if (m.Owner == "core") { RestartAsked?.Invoke(); }
                return;
            }
            if (m.Op == "overview.hover")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> hover)
                {
                    var player = int.TryParse(ProLeak.Core.Text.JsonTree.Str(hover, "player"), out var p) ? p : 0;
                    WatchHud.Hover(player, ProLeak.Core.Text.JsonTree.Str(hover, "all") == "true", ProLeak.Core.Text.JsonTree.Str(hover, "fade") ?? "",
                        ProLeak.Core.Text.JsonTree.Str(hover, "auto") == "true", ProLeak.Core.Text.JsonTree.Str(hover, "legion") == "true");
                }
                return;
            }
            if (m.Op == "tooltip.shown" || m.Op == "tooltip.hidden")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> tip
                    && ProLeak.Core.Ui.Tooltips.Fields(m.Op, tip) is { } fields)
                {
                    PageEvent?.Invoke(m.Op, fields);
                }
                return;
            }
            if (m.Op == "profile.shown" || m.Op == "profile.hidden" || m.Op == "loading.player_shown")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> shown
                    && ProLeak.Core.Ui.ShownPlayers.Fields(m.Op, shown) is { } player)
                {
                    PageEvent?.Invoke(m.Op, player);
                }
                return;
            }
            if (m.Op == "cursor.point")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> cursor)
                {
                    WatchHud.ShowPointer(ProLeak.Core.Text.JsonTree.Str(cursor, "on") == "true");
                }
                return;
            }
            if (m.Op == "gamemenu.through")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> through)
                {
                    CodexLight.Through(ProLeak.Core.Text.JsonTree.Str(through, "on") == "true");
                }
                return;
            }
            if (m.Op == "cameras.tune")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> tune)
                {
                    var steps = int.TryParse(ProLeak.Core.Text.JsonTree.Str(tune, "step"), System.Globalization.NumberStyles.AllowLeadingSign,
                        System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 0;
                    SpectatorOverview.Tune(WatchHud.DevMode(), ProLeak.Core.Text.JsonTree.Str(tune, "key") ?? "", steps);
                    WatchHud.Changed();
                }
                return;
            }
            if (m.Op == "chat.muted")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> chat)
                {
                    SpectatorChat.Muted = ProLeak.Core.Text.JsonTree.Str(chat, "muted") == "true";
                }
                return;
            }
            if (m.Op == "hud.spell")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> spell
                    && ProLeak.Core.Text.JsonTree.Str(spell, "key") is { } key && short.TryParse(ProLeak.Core.Text.JsonTree.Str(spell, "unit"),
                        System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var unit))
                {
                    SpellClicked?.Invoke(ProLeak.Core.Text.Json.Write(new Dictionary<string, object?> { ["key"] = key, ["unit"] = unit }));
                }
                return;
            }
            if (m.Op == "overview.go")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> go
                    && int.TryParse(ProLeak.Core.Text.JsonTree.Str(go, "player"), out var player))
                {
                    WatchHud.Go(player);
                }
                return;
            }
            if (m.Op == "waves.cheat")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> cheat)
                {
                    if (ProLeak.Core.Text.JsonTree.Str(cheat, "lock") == "true") { WatchHud.DebugLock(); }
                    else if (ProLeak.Core.Text.JsonTree.Str(cheat, "command") is { } command) { WatchHud.DebugCommand(command); }
                    else if (int.TryParse(ProLeak.Core.Text.JsonTree.Str(cheat, "wave"), out var wave)) { WatchHud.DebugWave(wave); }
                    else if (float.TryParse(ProLeak.Core.Text.JsonTree.Str(cheat, "rate"), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out var rate)) { WatchHud.DebugRate(rate); }
                }
                return;
            }
            if (m.Op == "bar.open" || m.Op == "bar.tip" || m.Op == "bar.pick")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> bar
                    && int.TryParse(ProLeak.Core.Text.JsonTree.Str(bar, "place"), out var place))
                {
                    var type = ProLeak.Core.Text.JsonTree.Str(bar, "unit") ?? "";
                    if (m.Op == "bar.open") { BarPicker.Open(place); }
                    else if (m.Op == "bar.tip") { BarPicker.Tip(place, type); }
                    else { BarPicker.Pick(place, type); }
                }
                return;
            }
            if (m.Op == "waves.signal" || m.Op == "waves.hover")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> waves
                    && int.TryParse(ProLeak.Core.Text.JsonTree.Str(waves, "wave"), out var at))
                {
                    if (m.Op == "waves.hover") { WaveBar.Hover(at); }
                    else { WaveBar.Signal(ProLeak.Core.Text.JsonTree.Str(waves, "signal"), at); }
                }
                return;
            }
            if (m.Op == "overview.point")
            {
                if (m.Owner == "core" && ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> point
                    && Fraction(point, "x") is { } x && Fraction(point, "y") is { } y)
                {
                    WatchHud.PutMouse(x, y);
                }
                return;
            }
            if (m.Op == "key.mouse")
            {
                if (ProLeak.Core.Ui.KeyBindingMouse.Event(json, HeldMouse) is { } change) { FromJs?.Invoke(change); }
                return;
            }
            if (m.Op == "playback.control")
            {
                if (ProLeak.Core.Text.JsonTree.Parse(json) is IReadOnlyDictionary<string, object?> o && ProLeak.Core.Text.JsonTree.Str(o, "button") is { } pressed)
                {
                    var value = float.TryParse(ProLeak.Core.Text.JsonTree.Str(o, "value"), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0f;
                    PlaybackButton?.Invoke(pressed, value);
                }
                return;
            }
            FromJs?.Invoke(json);
        }
        catch (Exception e)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Error, "UI message: " + e);
        }
    }

    // Whether the game holds a mouse button, by its Unity name (Mouse0 to Mouse6).
    private static bool HeldMouse(string name) =>
        Enum.TryParse<UnityEngine.KeyCode>(name, out var key) && UnityEngine.Input.GetKey(key);

    // The number the page's message holds under key, or null.
    private static double? Fraction(IReadOnlyDictionary<string, object?> message, string key) =>
        double.TryParse(ProLeak.Core.Text.JsonTree.Str(message, key), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : null;
}
