using System.Collections.Generic;
using System;
using Python.Runtime;

namespace ProLeak.Python;

public interface IGameServices
{
    long Frame { get; }

    /// <summary>What may run on the running game (null: everything, as on the version ProLeak was built for).</summary>
    ProLeak.Core.Drift.FeatureStates? Features { get; }

    /// <summary>Messages the server sent that ProLeak does not know: name, tag, subject, count and first time.</summary>
    IReadOnlyList<IDictionary<string, object?>> UnknownMessages();

    /// <summary>Raised with a nameplate handle the game removed itself (its unit died or left).</summary>
    event Action<long>? NameplateGone;
    /// <summary>A unit view ended by itself: its unit died or left the game.</summary>
    event Action<long>? PovGone;

    /// <summary>This frame's game world as JSON (see WorldFrame), or null when no game is running.</summary>
    string? WorldJson();

    /// <summary>Changes whenever <see cref="WorldJson"/> would return a newer world.</summary>
    long WorldStamp();

    /// <summary>This frame's world without its units, as JSON (its "units" empty), or null when no game is running.</summary>
    string? WorldHeaderJson();

    /// <summary>One unit now as JSON (see UnitState), or "null" when no unit stands on that id.</summary>
    string WorldUnitJson(short id);

    /// <summary>Every entity of a game data module with its fields, keyed by entity id; "{}" before the tables load.</summary>
    string DataModuleJson(string module);
    void ChatSay(string text);
    void ChatSend(string text);
    string AdvancedType(string owner, string name);
    long AdvancedPatch(string owner, string target, PyObject? pre, PyObject? post);
    void UiSend(string json);
    IDictionary<string, object?>? Unit(int id);
    IReadOnlyList<IDictionary<string, object?>> Units();
    int LocalPlayer();
    long Nameplate(string owner, int unit, string text, string color, double size, bool nameSuffix, double spacing);
    void NameplateStyle(long handle, string? color, double? size, double? spacing);
    long WorldText(string owner, double x, double z, string text, string color, double size);
    void NameplateText(long handle, string text);
    void NameplateRemove(long handle);
    /// <summary>A ground mark the game took away (the player left the game).</summary>
    event Action<long>? GroundMarkGone;
    /// <summary>Lays a mark on the ground, its data as the page draws it: its handle, or 0 outside a game.</summary>
    long GroundMark(string owner, string kind, double x, double z, double width, double depth, double opacity, Dictionary<string, object?> data);
    void GroundMarkMove(long handle, double x, double z);
    void GroundMarkRemove(long handle);
    /// <summary>Copies a plugin's picture where the page loads it for the ground: its address from the UI's root, or null.</summary>
    string? ShareGroundImage(string owner, string path);
    string CameraJson();
    void CameraSet(IDictionary<string, double> values);
    void CameraFocus(int unit);
    /// <summary>Turns the overview (the game's stream camera, for a game watched as a spectator) on or off; null, or why it cannot be had.</summary>
    string? CameraOverview(bool on);
    bool CameraOverviewOn();
    /// <summary>Splits the screen into panes, the game camera in the first; false outside a game or while the overview holds the screen.</summary>
    bool Split(IReadOnlyList<ProLeak.Core.World.ScreenArea> areas, bool followMouse = false);
    /// <summary>Back to the game camera alone.</summary>
    void Unsplit();
    /// <summary>The mouse: its screen place, the pane under it and the map point it points at (JSON).</summary>
    string MouseJson();
    void PaneLook(int pane, ProLeak.Core.World.PaneLook look);
    /// <summary>Points a pane so a part of the map fills it.</summary>
    void PaneFit(int pane, float minX, float minZ, float maxX, float maxZ);
    /// <summary>Where a pane looks, or null.</summary>
    string PaneJson(int pane);
    /// <summary>A plugin's split ended without it asking (the game ended, or the overview took the screen).</summary>
    event Action? SplitGone;
    /// <summary>A recording plays through ProLeak's own server.</summary>
    bool Replaying();
    bool Action(string name, IDictionary<string, string> args);
    void Sound(string kind, string name, float x, float z);
    /// <summary>A sound tied to a unit: <c>from</c> plays <paramref name="path"/> from it, <c>what</c> its own line.</summary>
    void SoundUnit(string kind, string path, int unit);
    /// <summary>The UI sound names of the player's sound set; empty until the game has loaded them.</summary>
    IReadOnlyList<string> SoundNames();
    /// <summary>Starts loading a WAV or OGG file, which the game then knows at <paramref name="gamePath"/>; its handle.</summary>
    long SoundLoad(string path, string gamePath);
    /// <summary>Starts loading a Unity asset bundle; its handle.</summary>
    long BundleLoad(string path);
    /// <summary><c>loading</c>, <c>ready</c>, or why the sound or bundle failed to load.</summary>
    string AssetState(long handle);
    /// <summary>The models a loaded bundle holds; empty while it loads.</summary>
    IReadOnlyList<string> BundleNames(long bundle);
    /// <summary>Lets go of a sound or bundle nothing uses any more.</summary>
    void AssetFree(long handle);
    /// <summary>
    /// Puts <paramref name="source"/> (a game path, a plugin sound's path, a bundle model) in place
    /// of the game's asset at <paramref name="target"/> (a path, or <c>ui:</c> and a UI sound's
    /// name), from the next time the game loads it; null gives the game its own back. A source
    /// still loading takes its place once loaded.
    /// </summary>
    void ResourcePlace(string target, string? source);
    /// <summary>The tracks played after the game's own in a game, in order.</summary>
    void MusicTracks(IReadOnlyList<long> sounds);
    /// <summary>Plays a loaded sound as the music now.</summary>
    void MusicPlay(long sound);
    void MusicStop();
    /// <summary>The paths of the sounds and models the game has loaded this session.</summary>
    IReadOnlyList<string> Loaded();
    /// <summary>
    /// The map's doodads as JSON: each one's <c>path</c>, <c>x</c>, <c>y</c>, <c>z</c>,
    /// <c>turn</c>, <c>scale</c>, <c>visible</c>, <c>effect</c> and <c>children</c>, the added
    /// ones with their <c>like</c>; <c>[]</c> while no map is loaded. Only those within
    /// <paramref name="radius"/> of map point (x, z) on the ground plane are listed; an infinite
    /// radius lists them all.
    /// </summary>
    string DoodadsJson(double x, double z, double radius);
    /// <summary>
    /// Loads the game's assets at these paths ahead (a sound, a model, or an effect ending .pkfx),
    /// in the background; with <paramref name="screen"/> the loading popup shows until they have
    /// loaded.
    /// </summary>
    void AssetPrecache(IReadOnlyList<string> paths, bool screen);
    /// <summary>One doodad's row as <see cref="DoodadsJson"/> writes it; JSON null when the map has none at the path.</summary>
    string DoodadJson(string path);
    /// <summary>Gives a doodad (its path, or an added one's id) a look, or its own back (null), on every map that has it.</summary>
    void DoodadSet(string path, ProLeak.Core.GameAssets.DoodadLook? look);
    /// <summary>Adds a copy of a doodad (its path), a game model or a bundle model under <paramref name="id"/>, on every map.</summary>
    void DoodadAdd(string id, string like, ProLeak.Core.GameAssets.DoodadLook look);
    void DoodadRemove(string id);
    /// <summary>From the next time the game starts it, the effect at <paramref name="from"/> shows <paramref name="to"/> (null: its own).</summary>
    void EffectSwap(string from, string? to);
    /// <summary>
    /// Starts an effect for <paramref name="seconds"/> (0: until stopped) at a map point, or on
    /// <paramref name="unit"/> (-1: none), following it; its handle.
    /// </summary>
    long EffectPlay(string path, float x, float z, float y, float seconds, float scale, int unit);
    /// <summary>Starts a lane's skin drawn by a bundle material (and a display material after it); its handle.</summary>
    long LaneShaderStart(int lane, string material, string? display, bool feedback, bool surface, int width, int height, float lift);
    void LaneShaderSet(long shader, string name, float[] value);
    void LaneShaderUnitValues(long shader, IReadOnlyDictionary<string, float> values);
    void LaneShaderStop(long shader);
    void EffectStop(long effect);
    /// <summary>
    /// Shows <paramref name="model"/> (a model, or a bundle's scene ending .unity) in place of the
    /// map's ground and doodads (null: the map again), on every map load.
    /// </summary>
    void MapReplace(string? model);
    /// <summary>The map's lighting as a plugin sets it, or the game's own (null).</summary>
    void Lighting(ProLeak.Core.GameAssets.LightingLook? look);
    void CameraReset();
    void CameraInvert(bool on);
    /// <summary>Starts a unit view (first or third person) on <paramref name="unit"/>; 0 when there is no such unit.</summary>
    long PovStart(int unit, ProLeak.Core.World.PovView view);
    void PovSet(long handle, ProLeak.Core.World.PovView view);
    /// <summary>Ends the view and puts the camera back; a handle already ended is ignored.</summary>
    void PovEnd(long handle);
    /// <summary>JSON <c>{unit, type, anchor}</c>: the unit the camera rides now and where it sits.</summary>
    string PovJson(long handle);
    /// <summary>
    /// Starts a solo game on ProLeak's local server with these settings and sends the client to
    /// it. Null, or why not.
    /// </summary>
    string? PlayLocally(ProLeak.Core.Config.LocalSettings settings);
    /// <summary>
    /// Starts a local game playing a mode: <paramref name="prepare"/> sets up the match's options
    /// (null, or why it cannot start). Null, or why not.
    /// </summary>
    string? PlayMode(ProLeak.Core.Config.LocalSettings settings, string mode, Func<ProLeak.Server.MatchOptions, string?> prepare);
    /// <summary>Copies a mode's card picture where the game's UI loads it: its path from the HUD's image folder, or null.</summary>
    string? ShareModeImage(string owner, string path);
    /// <summary>Copies a plugin's icon where the game's UI loads it: its address from the UI's root, or null.</summary>
    string? SharePluginIcon(string id, string path);
    /// <summary>Plays a recording through the local server, as a spectator or from its player's seat. Null, or why not.</summary>
    /// <summary>Whether a recording plays on the running game: <c>{kind, lines}</c> as JSON.</summary>
    string WatchCheck(string path);
    /// <summary>
    /// Whether a listed recording plays on the running game: <c>current</c>, <c>checking</c>,
    /// <c>translated</c> or <c>refused</c>, its check run away from the frame.
    /// </summary>
    string RecordingState(string path, ProLeak.Core.Recording.DemoHeader header);
    /// <summary>True once after a listed recording's check finished.</summary>
    bool RecordingStatesChanged();

    /// <summary>Plays a recording; one of another game version only with <paramref name="accept"/>. Null, or why not.</summary>
    string? Watch(string path, bool accept);
    /// <summary>Pause, resume, rate (0.5 to 8) or leave the recording playing. Null, or why not.</summary>
    string? WatchControl(string op, float value);
    /// <summary>JSON of the recording playing, or <c>null</c>.</summary>
    string WatchStatusJson();
    /// <summary>Last week's weekly challenge winner as the client holds it (the game's own JSON of it), or "null".</summary>
    string WeeklyWinnerJson();

    /// <summary>Main thread. The player's fighters as the scoreboard (Tab) shows them, as JSON rows.</summary>
    string TabBuildJson(ushort player);

    /// <summary>
    /// Main thread. Selects <paramref name="units"/> as the game's click does, replacing the selection
    /// unless <paramref name="add"/>; those of them now selected.
    /// </summary>
    IReadOnlyList<short> SelectUnits(IReadOnlyList<short> units, bool add);

    /// <summary>Main thread. Deselects <paramref name="units"/>, or every unit when null.</summary>
    void DeselectUnits(IReadOnlyList<short>? units);

    /// <summary>
    /// Main thread. The game's unit panel for <paramref name="unit"/> as it is now, kept under a
    /// handle; 0 for a unit the game does not hold. With <paramref name="follow"/> it is taken again
    /// as the unit dies or the game hides it.
    /// </summary>
    long UnitPanelTake(short unit, bool follow);

    /// <summary>Main thread. Shows a kept unit panel in the game's own.</summary>
    void UnitPanelShow(long handle);

    /// <summary>Main thread. Closes the game's unit panel when it shows a kept one.</summary>
    void UnitPanelHide();

    /// <summary>Forgets a kept unit panel.</summary>
    void UnitPanelDrop(long handle);

    /// <summary>
    /// Main thread. Stands on this client, for <paramref name="owner"/>, the placed fighter the
    /// other team's wave fighter <paramref name="fighter"/> fought for in the last fight: its id,
    /// or -1 when there is none to stand.
    /// </summary>
    short StandIn(short fighter, string owner);

    /// <summary>Main thread. <paramref name="owner"/> lets go of the stand-in <paramref name="placed"/>.</summary>
    void StandInRelease(short placed, string owner);

    /// <summary>Main thread. Whether the game's right click pings (as the player's option says), or never.</summary>
    void RightClickPings(bool on);

    /// <summary>Main thread. A named region of the map as JSON <c>[left, bottom, right, top]</c>, or <c>null</c>.</summary>
    string RegionJson(string name);
    /// <summary>Whether a living unit can walk to a map point around the map's walls.</summary>
    bool UnitReaches(short unit, double x, double z);

    /// <summary>The path of the recording playing, or null.</summary>
    string? WatchingPath();

    /// <summary>
    /// Main thread. Asks where to save a copy of the recording at <paramref name="path"/> (the
    /// system's save dialog), then writes it there without the names and ids <paramref name="keep"/>
    /// leaves out, away from the frame; a card says how it went. Null when the dialog opened, else why not.
    /// </summary>
    string? ShareRecording(string path, ProLeak.Core.Recording.ShareKeep keep);
    /// <summary>
    /// Main thread. Moves each recording of <paramref name="folder"/> that no longer plays on this
    /// game into its <c>.old</c> folder, away from the frame, leaving out the one playing; a card says
    /// how many, and the Recordings tab is drawn again. Null when it started, else why not.
    /// </summary>
    string? MoveOldRecordings(string folder, string? current);

    /// <summary>
    /// Main thread. Asks which recording to import (the system's open dialog), then copies it into
    /// <paramref name="folder"/> away from the frame (<see cref="ProLeak.Core.Recording.RecordingImport"/>);
    /// a card says how it went, and <paramref name="imported"/> runs on the main thread once a file is in.
    /// Null when the dialog opened, else why not.
    /// </summary>
    string? ImportRecording(string folder, Action imported);

    /// <summary>
    /// Main thread. Asks where to save a zip of the official games captured in <paramref name="folder"/>
    /// (all but <paramref name="current"/>, the game being captured), then writes it away from the
    /// frame; a card says how it went and <paramref name="finished"/> runs on the main thread after.
    /// Null when the dialog opened, else why not.
    /// </summary>
    string? ShareDebugGames(string folder, string? current, Action finished);

    /// <summary>
    /// Main thread. Replays each official game captured in <paramref name="folder"/> against
    /// ProLeak's local server away from the frame, telling <paramref name="progress"/> (games done,
    /// games in all) on the main thread after each; then asks where to save the report and writes
    /// it; a card says how it went and <paramref name="finished"/> runs on the main thread after.
    /// Null when the replays started, else why not.
    /// </summary>
    string? ShareDebugReport(string folder, string? current, Action<int, int> progress, Action finished);
    /// <summary>
    /// Main thread. Asks which folder holds a plugin (the system's folder dialog), then hands it to
    /// <paramref name="import"/> on the main thread, which starts the import (null) or says why
    /// not, and calls back once it loaded (null) or did not; a card says how it went. Null when the
    /// dialog opened, else why not.
    /// </summary>
    string? ImportPlugin(Func<string, Action<string?>, string?> import);
    /// <summary>The recording at the path has been read (or failed to be); its check answers at once.</summary>
    bool WatchRead(string path);
    /// <summary>A unit type's icon as the HUD loads it (hud/img/icons/Crab.png); empty when the game has none.</summary>
    string UnitIcon(string unitType);

    /// <summary>The icon of the creature of wave <paramref name="wave"/>, as <see cref="UnitIcon"/> gives it; empty when unknown.</summary>
    string WaveIcon(int wave);

    /// <summary>Main thread. Opens <paramref name="url"/> in the player's browser.</summary>
    void OpenUrl(string url);
    bool KeyWatch(string key);
    void KeyUnwatch(string key);

    /// <summary>Main thread. Whether <paramref name="key"/> (a Unity KeyCode name) is held down now; null when it names no key.</summary>
    bool? KeyHeld(string key);

    /// <summary>Main thread. At a lobby member's computer: tells the leader's mode server, for <paramref name="owner"/>'s mode. Null, or why not.</summary>
    string? TellHost(string owner, string message, string data);

    /// <summary>The ProLeak lobby as JSON: its members, this player's role and its rules; <c>available</c> false without Steam.</summary>
    string LobbyJson();

    /// <summary>
    /// Main thread. Acts on the ProLeak lobby: <c>open</c>, <c>leave</c>, <c>team</c> (red, blue
    /// or none), <c>invite</c>, <c>leader</c> and <c>remove</c> (a Steam id), <c>policy</c>
    /// (leader or all), <c>ask_install</c> (a mode id), <c>answer</c> (yes or no) and <c>rejoin</c>.
    /// Null, or why not.
    /// </summary>
    string? LobbyAct(string action, string arg);

    /// <summary>The player's online Steam friends to invite, as JSON.</summary>
    string FriendsPickerJson();

    /// <summary>The install the lobby's leader asked of this player, as JSON; <c>null</c> when none.</summary>
    string LobbyInstallJson();
}

public sealed class NullGameServices : IGameServices
{
    public ProLeak.Core.Drift.FeatureStates? Features => null;
    public IReadOnlyList<IDictionary<string, object?>> UnknownMessages() => new List<IDictionary<string, object?>>();
    public long Frame => 0;
    public event Action<long>? NameplateGone { add { } remove { } }
    public event Action<long>? PovGone { add { } remove { } }
    public event Action<long>? GroundMarkGone { add { } remove { } }
    public long GroundMark(string owner, string kind, double x, double z, double width, double depth, double opacity, Dictionary<string, object?> data) =>
        throw new InvalidOperationException("not in game");
    public void GroundMarkMove(long handle, double x, double z) { }
    public void GroundMarkRemove(long handle) { }
    public string? ShareGroundImage(string owner, string path) => null;
    public string? WorldJson() => null;
    public long WorldStamp() => 0;
    public string? WorldHeaderJson() => null;
    public string WorldUnitJson(short id) => "null";
    public string DataModuleJson(string module) => "{}";
    public void ChatSay(string text) => throw new InvalidOperationException("not in game");
    public void ChatSend(string text) => throw new InvalidOperationException("not in game");
    public string AdvancedType(string owner, string name) => throw new InvalidOperationException("not in game");
    public void UiSend(string json) { }
    public IDictionary<string, object?>? Unit(int id) => throw new InvalidOperationException("not in game");
    public IReadOnlyList<IDictionary<string, object?>> Units() => throw new InvalidOperationException("not in game");
    public int LocalPlayer() => throw new InvalidOperationException("not in game");
    public void NameplateStyle(long handle, string? color, double? size, double? spacing) { }
    public long Nameplate(string owner, int unit, string text, string color, double size, bool nameSuffix, double spacing) => throw new InvalidOperationException("not in game");
    public long WorldText(string owner, double x, double z, string text, string color, double size) => throw new InvalidOperationException("not in game");
    public void NameplateText(long handle, string text) { }
    public void NameplateRemove(long handle) { }
    public string CameraJson() => throw new InvalidOperationException("not in game");
    public void CameraSet(IDictionary<string, double> values) => throw new InvalidOperationException("not in game");
    public void CameraFocus(int unit) => throw new InvalidOperationException("not in game");
    public string? CameraOverview(bool on) => "not in game";
    public bool CameraOverviewOn() => false;
    public bool Split(IReadOnlyList<ProLeak.Core.World.ScreenArea> areas, bool followMouse = false) => false;
    public void Unsplit() { }
    public string MouseJson() => "null";
    public void PaneLook(int pane, ProLeak.Core.World.PaneLook look) { }
    public void PaneFit(int pane, float minX, float minZ, float maxX, float maxZ) { }
    public string PaneJson(int pane) => "null";
    public bool Replaying() => false;
    public event Action? SplitGone { add { } remove { } }
    public bool Action(string name, IDictionary<string, string> args) => throw new InvalidOperationException("not in game");
    public void Sound(string kind, string name, float x, float z) => throw new InvalidOperationException("not in game");
    public void SoundUnit(string kind, string path, int unit) => throw new InvalidOperationException("not in game");
    public IReadOnlyList<string> SoundNames() => Array.Empty<string>();
    public long SoundLoad(string path, string gamePath) => throw new InvalidOperationException("not in game");
    public long BundleLoad(string path) => throw new InvalidOperationException("not in game");
    public string AssetState(long handle) => "not in game";
    public IReadOnlyList<string> BundleNames(long bundle) => Array.Empty<string>();
    public void AssetFree(long handle) { }
    public void ResourcePlace(string target, string? source) { }
    public void MusicTracks(IReadOnlyList<long> sounds) { }
    public void MusicPlay(long sound) => throw new InvalidOperationException("not in game");
    public void MusicStop() { }
    public IReadOnlyList<string> Loaded() => Array.Empty<string>();
    public string DoodadsJson(double x, double z, double radius) => "[]";
    public void AssetPrecache(IReadOnlyList<string> paths, bool screen) { }
    public string DoodadJson(string path) => "null";
    public void DoodadSet(string path, ProLeak.Core.GameAssets.DoodadLook? look) { }
    public void DoodadAdd(string id, string like, ProLeak.Core.GameAssets.DoodadLook look) { }
    public void DoodadRemove(string id) { }
    public void EffectSwap(string from, string? to) { }
    public long EffectPlay(string path, float x, float z, float y, float seconds, float scale, int unit) => throw new InvalidOperationException("not in game");
    public long LaneShaderStart(int lane, string material, string? display, bool feedback, bool surface, int width, int height, float lift) => throw new InvalidOperationException("not in game");
    public void LaneShaderSet(long shader, string name, float[] value) { }
    public void LaneShaderUnitValues(long shader, IReadOnlyDictionary<string, float> values) { }
    public void LaneShaderStop(long shader) { }
    public void EffectStop(long effect) { }
    public void MapReplace(string? model) { }
    public void Lighting(ProLeak.Core.GameAssets.LightingLook? look) { }
    public void CameraReset() => throw new InvalidOperationException("not in game");
    public void CameraInvert(bool on) => throw new InvalidOperationException("not in game");
    public long PovStart(int unit, ProLeak.Core.World.PovView view) => throw new InvalidOperationException("not in game");
    public void PovSet(long handle, ProLeak.Core.World.PovView view) { }
    public void PovEnd(long handle) { }
    public string PovJson(long handle) => "null";
    public string? PlayLocally(ProLeak.Core.Config.LocalSettings settings) => "not in game";
    public string? PlayMode(ProLeak.Core.Config.LocalSettings settings, string mode, Func<ProLeak.Server.MatchOptions, string?> prepare) => "not in game";
    public string? ShareModeImage(string owner, string path) => null;
    public string? SharePluginIcon(string id, string path) => null;
    public string WatchCheck(string path) => "{\"kind\":\"Refused\",\"lines\":[\"This recording cannot be replayed because the game is not running.\"]}";
    public string RecordingState(string path, ProLeak.Core.Recording.DemoHeader header) => "current";
    public bool RecordingStatesChanged() => false;
    public string? WatchingPath() => null;
    public string? ShareRecording(string path, ProLeak.Core.Recording.ShareKeep keep) => "not in game";
    public string? MoveOldRecordings(string folder, string? current) => "not in game";
    public string? ImportRecording(string folder, Action imported) => "not in game";
    public string? ShareDebugGames(string folder, string? current, Action finished) => "not in game";
    public string? ShareDebugReport(string folder, string? current, Action<int, int> progress, Action finished) => "not in game";
    public string? ImportPlugin(Func<string, Action<string?>, string?> import) => "not in game";
    public bool WatchRead(string path) => true;
    public string UnitIcon(string unitType) => "";
    public string WaveIcon(int wave) => "";
    public void OpenUrl(string url) { }
    public string? Watch(string path, bool accept) => "not in game";
    public string? WatchControl(string op, float value) => "not in game";
    public string WatchStatusJson() => "null";
    public string WeeklyWinnerJson() => "null";
    public string TabBuildJson(ushort player) => "[]";
    public IReadOnlyList<short> SelectUnits(IReadOnlyList<short> units, bool add) => throw new InvalidOperationException("not in game");
    public void DeselectUnits(IReadOnlyList<short>? units) => throw new InvalidOperationException("not in game");
    public string RegionJson(string name) => "null";
    public bool UnitReaches(short unit, double x, double z) => false;
    public long UnitPanelTake(short unit, bool follow) => 0;
    public void UnitPanelShow(long handle) { }
    public void UnitPanelHide() { }
    public void UnitPanelDrop(long handle) { }
    public short StandIn(short fighter, string owner) => -1;
    public void StandInRelease(short placed, string owner) { }
    public void RightClickPings(bool on) { }
    public bool KeyWatch(string key) => throw new InvalidOperationException("not in game");
    public void KeyUnwatch(string key) { }
    public bool? KeyHeld(string key) => throw new InvalidOperationException("not in game");
    public string LobbyJson() => "{\"available\": false}";
    public string? TellHost(string owner, string message, string data) => "not in game";
    public string? LobbyAct(string action, string arg) => "not in game";
    public string FriendsPickerJson() => "[]";
    public string LobbyInstallJson() => "null";

    public long AdvancedPatch(string owner, string target, PyObject? pre, PyObject? post) =>
        throw new InvalidOperationException("not in game");
}

public sealed class WrongThreadException : InvalidOperationException
{
    public WrongThreadException(string api) : base($"{api} must be called from the game's main thread") { }
}

public sealed class PluginTimeoutException : Exception
{
    public PluginTimeoutException(string owner, bool byCaller = false)
        : base(byCaller ? $"{owner} stopped: its caller ran past its time budget" : $"{owner} ran past its time budget")
    {
        Owner = owner;
        ByCaller = byCaller;
    }

    public string Owner { get; }

    /// <summary>True when a caller's budget ran out while the owner's code ran. Only the caller is charged.</summary>
    public bool ByCaller { get; }
}

public sealed class PluginErrorException : Exception
{
    public PluginErrorException(string owner, string traceback) : base($"{owner}: {FirstLine(traceback)}")
    {
        Owner = owner;
        PythonTraceback = traceback;
    }

    public string Owner { get; }
    public string PythonTraceback { get; }

    private static string FirstLine(string tb)
    {
        var lines = tb.TrimEnd().Split('\n');
        return lines[lines.Length - 1];
    }
}
