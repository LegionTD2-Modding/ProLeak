---
icon: material/cog
---

# Settings

ProLeak stores its settings in `ProLeak/config/proleak.yml` inside the game folder. Use the Mods
menu for common settings, such as recording, the event stream and disabled plugins. Edit the
file for other settings. ProLeak reads it at startup, so manual edits require a restart.

Each plugin stores its settings in `ProLeak/config/<id>.yml`. Use the plugin's **Settings**
button in the Mods menu to change them (see [Plugin settings](plugin-settings.md)).

An example `proleak.yml`:

```yaml
record: false  # (1)!
stream: false  # (2)!
disabled: [my.wave-toast] # (3)!
```

1. Disable game recording (enabled by default). See [Replay your games](replay-your-games.md).
2. Keep the [event stream](stream-events.md) disabled until enabled from the Mods menu.
3. Disable the `my.wave-toast` plugin.

If a value has the wrong type, ProLeak logs a warning and uses the default for that key. Unknown
keys are ignored with a warning. Other settings still apply.

## General

| Key | Default | Meaning |
|---|---|---|
| `record` | `true` | Record every game. See [Replay your games](replay-your-games.md). |
| `share_keep` | `[my_name]` | Information retained in shared recordings: any of `my_name`, `my_id`, `ally_names`, `ally_ids`, `enemy_names` and `enemy_ids`. Change it with **Shared copies keep the names of** and **Shared copies keep the account ids of** under **Recordings** in `Mods > Advanced`. See [Sharing a recording](replay-your-games.md#sharing-a-recording). |
| `count_cave_sends` | `true` | Group received mercenaries and king upgrades above each lane's cave into one icon per type, with a count. `false` shows one icon per item, like the official game. Change it with **Group the sends over each cave** under **Special settings** in `Mods > Advanced`. Applies from the next game. |
| `debug_controls` | `true` | In debug mode (Sandbox or `-debug` in a custom game), ProLeak adds its buttons and speed slider at the pause button. Hover over the top bar's waves to expand them, and click to jump to, start or lock a wave. Right-click a fighter on the bottom bar to replace it. `false` restores the game's debug links. Replays and plugin modes always use ProLeak controls. Change it with **ProLeak's debug controls** under **Special settings** in `Mods > Advanced`. |
| `sandbox_refunds` | `true` | In the [sandbox](local-games.md#sandbox), your gold and mythium return to 10000 after each purchase, and the mercenary send mode starts at Save. Change it with **Free purchases in the Sandbox** under **Special settings** in `Mods > Advanced`. Applies immediately, except the send mode, which applies from the next game. |
| `detailed_tooltips` | `false` | Swaps the effect of Ctrl on the tooltips of fighters, upgrades and mercenaries. When `true`, tooltips show their details by default, and holding Ctrl shows the short text. Change it with **Detailed tooltips by default** under **Special settings** in `Mods > Advanced`. Applies immediately. |
| `wave_signals` | `true` | Click a wave on the top bar to signal it to your team, and mark the wave with the most votes for each signal type. See [Team signals](top-bar.md#team-signals). Change it with **Team signals on the top bar's waves** under **Special settings** in `Mods > Advanced`. Applies immediately. |
| `wave_timer_types` | `true` | Display the next wave's attack and defense types beside the top bar's timer. Change it with **Wave types beside the timer** under **Special settings**. Applies immediately. |
| `wave_type_chart` | `true` | Show a damage chart in the top bar's wave tooltips instead of the type names. `false` restores the game's tooltips. See [Wave types](top-bar.md#wave-types). Change it with **Damage chart in the wave tooltips** under **Special settings**. Applies immediately. |
| `wave_hover_fighter` | `true` | Hover over a wave on the top bar to see the recommended fighter for that wave. See [Recommended fighter](top-bar.md#recommended-fighter). Change it with **Recommended fighter for the wave under the mouse** under **Special settings**. Applies immediately. |
| `game_menu_opacity` | `75` | Escape menu background opacity as a percentage, also used by menus opened from it (settings, Mods). At `100`, the background is the game's animated main menu wallpaper. Below `100`, it is black (matching the diagonal menu lines), with the match visible through it. At `0`, only the lines cover the match. The codex inherits the background of the menu it opened from (or the match itself), and unit preview lighting does not affect the match. Change it with **Game menu background** under **Special settings** in `Mods > Advanced`. Applies the next time a menu opens. |
| `replay_catch_up` | `fastest` | Playback speed between a jump's keyframe and destination. `normal` uses the replay's speed. `smooth`, `balanced` and `fast` start at 8x and halve the speed when frame times exceed 45, 70 or 110 ms respectively. `fastest` always uses 8x. Change it with **Catching up after a jump** under **Replay settings** in `Mods > Advanced`. Applies to the next jump. |
| `replay_keep_units` | `true` | Keep unit models that match before and after a replay jump (same type and color, alive and visible in both states). Update positions, buffs, abilities and flags. `false` recreates every unit, which takes longer and visibly replaces them. Configurable only in `proleak.yml`. |
| `replay_autotab` | `true` | Show every lane's fighters throughout build phases in the replay overview (autotab). `-autotab` toggles it until the next replay. Change it with **Every lane's fighters in build phases** under **Replay settings** in `Mods > Advanced`. |
| `replay_autotab_icons` | `alone` | Fighter icon placement during autotab: `over` the units, `alone` (hide units and effects), or on the `ground` below the units. Change it with **Fighter icons in build phases** under **Replay settings**. Applies immediately. |
| `replay_start_view` | `top_down` | Initial replay view, retained during player connection and the first build phase: `overview`, `top_down` (top-down overview) or `standard`. Change it with **View at the start** under **Replay settings**. |
| `replay_start_hide_interface` | `true` | Start replays with the interface hidden (chat, game messages, speed slider). Change it with **Hide the interface at the start** under **Replay settings**. |
| `replay_start_timeline` | `true` | Show the timeline when a replay starts. Change it with **Show the timeline at the start** under **Replay settings**. |
| `replay_build_view` | `top_down` | View selected at the start of each build phase after the first: `keep` (retain current view), `overview` or `top_down` (top-down overview). A replay jump skips intermediate view changes, then uses the view normal playback would have reached. Transitions fade across the screen over 0.4 seconds, like overview cuts. `-autoview` disables automatic switches for the replay. Change it with **View when a build phase starts** under **Replay settings**. |
| `replay_fight_view` | `overview` | View selected at the start of each fight. Works like `replay_build_view`. Change it with **View when a fight starts** under **Replay settings**. |
| `replay_2v2_overview` | `one_camera` | 2v2 overview layout: `one_camera` (all four lanes from above, each side switching to its king as in the game stream) or `two_cameras` (one pane per team showing its two lanes, like a 4v4 pair). Use the mouse wheel to zoom and the camera tool to adjust the panes. Applies immediately. Change it with **2v2 overview** under **Replay settings**. |
| `replay_lane_marks` | `result, time, survivors` | Ground marker when a lane leaks or clears while spectating: `off`, or any combination of `result` (LEAK or the pro leak emote above the percentage leaked, or CLEARED), `time` (elapsed fight time) and `survivors` (percentage of surviving fighters on a clear), separated by commas. Change it with **Lane results on the ground** under **Replay settings**. |
| `render_savings` | `true` | Render split screen panes (overview or plugin) without shadows or anti-aliasing, reducing shadow casters by about 90%. `false` renders them like the main view. Change it with **Optimize split screens** under **Special settings** in `Mods > Advanced`. |
| `shift_key`, `ctrl_key`, `alt_key` | none | An alternative key for Shift, Ctrl or Alt. Holding it activates the corresponding modifier, so a mouse button such as `Mouse3` (the fourth button) can act as a modifier. Use a Unity key name. Modifier keys cannot replace other modifiers. Change them with **Key acting as Shift**, **Key acting as Ctrl** and **Key acting as Alt** under **Special settings** in `Mods > Advanced` (right-click to clear). Applies immediately. |
| `stream` | `false` | Start the event stream with the game. See [Stream events](stream-events.md). |
| `chat_prefix` | `"!"` | The prefix of chat commands: 1 to 3 characters, without spaces. |
| `disabled` | `[]` | IDs of disabled plugins. **Disable** in the Mods menu adds a plugin to the list. |

## Event stream

| Key | Default | Meaning |
|---|---|---|
| `stream_port` | `47600` | The stream's port on `127.0.0.1`, from 1024 to 65535. |
| `stream_origins` | `[]` | Browser pages allowed to connect to the stream. |
| `stream_token` | generated on first start | The stream's token. `Mods > Advanced > New token` replaces it. |
| `stream_events` | `true` | Share the game events. **Share events** under the stream in `Mods > Advanced` sets it. See [Shared data](stream-events.md#shared-data). |
| `stream_log` | `false` | Share ProLeak's and the plugins' log lines. **Share log lines** sets it. |
| `stream_world` | `true` | Share every player and unit in the current game. Change it with **Share the world**. While a client receives world data, the game requests the entire map from the server instead of only the camera's visible area. See [The world](stream-events.md#the-world). |
| `stream_world_rate` | `5` | World updates a second, from 1 to 30. **World updates a second** sets it. |

## Plugin time limits

ProLeak logs a warning when a plugin's handler is slow, and unloads the plugin if its slow
handlers take half of the last 10 s. It stops handlers that run for 2 s (see
[Plugin basics](writing-plugins.md#time-budgets-and-faults)). `plugin_handler_ms` sets when a
handler counts as slow for all plugins, from 10 to 500 ms (50 by default). Change it with
**Slow plugin limit** under **Special settings** in `Mods > Advanced`. A plugin's `budgets`
entry, keyed by its ID, overrides `plugin_handler_ms` with its own limits:

```yaml
budgets:
  my.wave-toast: {handler_ms: 100, load_ms: 20000}
```

| Field | Default | Limit on |
|---|---|---|
| `handler_ms` | `plugin_handler_ms` | Each event handler, UI callback and timer, and a mode's server code in one server tick, in milliseconds. |
| `load_ms` | 10000 | Loading and unloading the plugin, in milliseconds. |

ProLeak's own code (ID `core`) defaults to 1000 ms and 10000 ms unless overridden here.

!!! warning

    Raise a limit only for a plugin you trust: a handler that takes 100 ms stalls the game for
    100 ms each time it runs. A `handler_ms` above 2000 also raises the time after which the
    plugin's handlers are stopped.

## Developer mode

`dev: true` enables developer mode. **Enabled** under **Developer mode** in **Mods > Advanced**
also enables it and saves the setting. While enabled:

- A plugin reloads when a file in its folder changes.
- **Plugins**, under **Developer mode** in **Mods > Advanced**, provides **Add a plugin** to
  load a plugin from a local folder. It also shows timing statistics for each plugin's handlers,
  buttons and timers on the main thread: average per second and maximum duration. Measurements
  start when developer mode is enabled or when you press **Measure again**. No measurements are
  taken outside developer mode.
- ProLeak writes all log lines (only errors outside developer mode). The **Logs** tab of
  **Mods** shows the most recent lines.
- **Record debug games** captures every game in full detail (see
  [Debug games](developer.md#debug-games)).
- `-cameras` in a replay's chat shows the 4v4 overview's [camera
  tool](replay-your-games.md#the-overview) for that game.
- The [developer options](developer.md) apply.

### Adding a plugin from a folder

**Add a plugin** opens a folder picker. Select a folder containing `plugin.yml`. ProLeak copies
the plugin to `ProLeak/plugins/<id>` (using the `id` in its `plugin.yml`) and loads it. It
copies only files allowed in a plugin release, excluding hidden files and folders such as
`.git`. It rejects folders inside or containing the game folder. Adding the same plugin again
replaces its local copy. It never replaces a registry plugin or a manually copied plugin with
the same ID.

In **Mods**, the plugin appears with a **Local** label at its top right. **Delete** removes the
copy in `ProLeak/plugins/<id>`, while **Disable** keeps it. The original source folder is unchanged.
Plugins with `update.github` in `plugin.yml` show **Update to** when the repository has a newer
release. The update downloads that release's source archive, requires a matching version in
`plugin.yml`, and reloads the plugin if enabled. Local plugins never update automatically.

Disabling developer mode disables these plugins and hides them from **Mods**, without deleting
their files. They remain disabled until you manually enable them again in developer mode.
