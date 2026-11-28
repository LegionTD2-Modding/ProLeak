---
icon: material/cog
---

# Settings

ProLeak keeps its settings in `ProLeak/config/proleak.yml`, in the game folder. The Mods menu
changes the common ones: recording, the event stream and which plugins are disabled. The others
are edited in the file, which ProLeak reads as the game starts, so a change applies after a
restart.

Each plugin keeps its own settings in `ProLeak/config/<id>.yml`, changed from the plugin's
**Settings** button in the Mods menu (see [Plugin settings](plugin-settings.md)).

A small `proleak.yml` looks like this:

```yaml
record: false  # (1)!
stream: false  # (2)!
disabled: [my.wave-toast] # (3)!
```

1. Record no game (every game is recorded unless set): see
   [Replay your games](replay-your-games.md).
2. Leave the [event stream](stream-events.md) off until the Mods menu starts it.
3. Keep the plugin `my.wave-toast` unloaded.

A value of the wrong type falls back to that key's default, with a warning in the log, and the
rest of the file still applies. An unknown key is ignored with a warning.

## General

| Key | Default | Meaning |
|---|---|---|
| `record` | `true` | Record every game. See [Replay your games](replay-your-games.md). |
| `share_keep` | `[my_name]` | What a shared recording keeps: any of `my_name`, `my_id`, `ally_names`, `ally_ids`, `enemy_names` and `enemy_ids`. **Shared copies keep the names of** and **Shared copies keep the account ids of** under **Recordings** in `Mods > Advanced` set it. See [Sharing a recording](replay-your-games.md#sharing-a-recording). |
| `count_cave_sends` | `true` | The mercenaries and king upgrades sent to a lane show over its cave once for each kind, with how many on the icon. `false` shows an icon for each one, as the game does. **Group the sends over each cave** under **Special settings** in `Mods > Advanced` sets it; the change applies from the next game. |
| `game_menu_opacity` | `75` | How much the background of the menu that Escape opens in a match, and of the menus opened from it (settings, Mods), hides the match, in percent. At `100` it is the main menu's animated wallpaper, as the game draws it. Below, it is plain black, the colour of the menus' diagonal lines, so the match shows through; at `0` only the lines cover it. The codex has the background of the menu it opens from (opened from the match, the match itself), and the light the game gives its unit preview stays off the match. **Game menu background** under **Special settings** in `Mods > Advanced` sets it; it applies the next time a menu opens. |
| `replay_catch_up` | `fastest` | How fast a replay jump plays on from the keyframe it lands on to the point asked for. `normal` plays at the replay's speed; `smooth`, `balanced` and `fast` start at 8x and halve the rate while the game's frames run longer than 45, 70 or 110 ms; `fastest` stays at 8x whatever the frames. **Catching up after a jump** under **Replay settings** in `Mods > Advanced` sets it; the next jump uses it. |
| `replay_keep_units` | `true` | A replay jump keeps the model of each unit that is the same unit before and after it (same type and colour, alive and not hidden): it moves to its place, and only its buffs, abilities and flags change. `false` makes every unit again, which takes longer and shows each one vanish and come back. Set only in `proleak.yml`. |
| `replay_autotab` | `true` | In a replay's overview, every lane shows through each build phase (autotab). `-autotab` flips it until the next replay. **Every lane's fighters in build phases** under **Replay settings** in `Mods > Advanced` sets it. |
| `replay_autotab_icons` | `alone` | Where the fighters' icons show while autotab shows every lane: `over` the units, `alone` (the units and the effects they carry hidden), or on the `ground` under the units. **Fighter icons in build phases** under **Replay settings** sets it; it applies at once. |
| `replay_start_view` | `top_down` | The view a replay starts in and keeps through its first build phase, while the players connect: `overview`, `top_down` (the overview looking straight down) or `standard`. **View at the start** under **Replay settings** sets it. |
| `replay_start_hide_interface` | `true` | A replay starts with the interface hidden (the chat, the game's messages, the speed slider). **Hide the interface at the start** under **Replay settings** sets it. |
| `replay_start_timeline` | `true` | A replay starts with its timeline shown. **Show the timeline at the start** under **Replay settings** sets it. |
| `replay_build_view` | `top_down` | The view a watched game switches to as each build phase after the first starts: `keep` (the view stays), `overview`, or `top_down` (the overview looking straight down). A jump in a replay switches nothing on its way; once there, the replay shows the view it would have reached by playing there. The switch fades across the screen over 0.4 seconds, as the overview's cuts do. `-autoview` stops these switches for the replay. **View when a build phase starts** under **Replay settings** sets it. |
| `replay_fight_view` | `overview` | The view a watched game switches to as each fight starts, as `replay_build_view`. **View when a fight starts** under **Replay settings** sets it. |
| `replay_2v2_overview` | `one_camera` | How the overview shows a 2v2 game: `one_camera` (all four lanes from high above, each side's half cutting to its king, as the game's stream view) or `two_cameras` (a pane per team on its two lanes, as the 4v4 overview shows each pair, which the mouse wheel zooms and the camera tool tunes). It applies at once. **2v2 overview** under **Replay settings** sets it. |
| `replay_lane_marks` | `result, time, survivors` | What a lane's mark on the ground shows as it leaks or clears in a watched game: `off`, or any of `result` (LEAK or the pro leak over the percent leaked, or CLEARED), `time` (how long into the fight it came) and `survivors` (on a clear, the share of the lane's fighters still standing), separated by commas. **Lane results on the ground** under **Replay settings** sets it. |
| `render_savings` | `true` | A split screen's panes (the overview's, or a plugin's) render without shadows or anti-aliasing, which draws about nine in ten fewer shadow casters. `false` renders them like the main view. **Optimize split screens** under **Special settings** in `Mods > Advanced` sets it. |
| `shift_key`, `ctrl_key`, `alt_key` | none | A key that acts as Shift, Ctrl or Alt: while it is held, the game reads the modifier as held, so a mouse button such as `Mouse3` (the fourth button) can stand in for it. A Unity key name; a modifier key cannot act as another. **Key acting as Shift**, **Key acting as Ctrl** and **Key acting as Alt** under **Special settings** in `Mods > Advanced` set them (right-click clears one); a change acts at once. |
| `stream` | `false` | Start the event stream with the game. See [Stream events](stream-events.md). |
| `chat_prefix` | `"!"` | The prefix of chat commands: 1 to 3 characters, without spaces. |
| `disabled` | `[]` | Plugin ids that stay unloaded. **Disable** in the Mods menu adds to it. |

## Event stream

| Key | Default | Meaning |
|---|---|---|
| `stream_port` | `47600` | The stream's port on `127.0.0.1`, from 1024 to 65535. |
| `stream_origins` | `[]` | Browser pages allowed to connect to the stream. |
| `stream_token` | made at first start | The stream's token. `Mods > Advanced > New token` replaces it. |
| `stream_events` | `true` | Share the game events. **Share events** under the stream in `Mods > Advanced` sets it. See [What it shares](stream-events.md#what-it-shares). |
| `stream_log` | `false` | Share ProLeak's and the plugins' log lines. **Share log lines** sets it. |
| `stream_world` | `true` | Share every player and every unit of the game shown. **Share the world** sets it. While a client is sent the world, the game asks the server for the whole map rather than the area the camera shows; see [The world](stream-events.md#the-world). |
| `stream_world_rate` | `5` | World updates a second, from 1 to 30. **World updates a second** sets it. |

## Plugin time limits

A plugin that takes too long in a handler or while loading is stopped, and unloaded when it
keeps doing so (see [Plugin basics](writing-plugins.md#time-budgets-and-faults)).
`plugin_handler_ms` sets every plugin's handler limit, from 10 to 500 ms (50 by default):
**Plugin time limit** under **Special settings** in `Mods > Advanced` sets it. A plugin's entry
in `budgets`, by its id, sets its own limits and takes precedence over `plugin_handler_ms`:

```yaml
budgets:
  my.wave-toast: {handler_ms: 100, load_ms: 5000}
```

| Field | Default | Limit on |
|---|---|---|
| `handler_ms` | `plugin_handler_ms` | Each event handler, UI callback and timer, in milliseconds. |
| `load_ms` | 2000 | Loading and unloading the plugin, in milliseconds. |

ProLeak's own code (the id `core`) has 1000 ms and 10000 ms unless set here.

!!! warning

    Raise a limit only for a plugin you trust: a handler that takes 100 ms stalls the game for
    100 ms each time it runs.

## Developer mode

`dev: true` turns on developer mode, and so does **Enabled** under **Developer mode** in **Mods >
Advanced**, which saves the key. While developer mode is on:

- a plugin reloads when a file in its folder changes;
- **Plugins**, under **Developer mode** in **Mods > Advanced**, holds **Add a plugin**, which adds
  a plugin from a folder on the computer, and lists how long each plugin's handlers, buttons and
  timers took on the game's main thread, on average each second and at the longest, since
  developer mode came on or **Measure again** was pressed. Outside developer mode nothing is
  measured;
- every log line is written (outside it, only errors are), and the **Logs** tab of **Mods** shows
  the last lines of the log;
- **Record debug games** captures every game in full detail (see
  [Debug games](developer.md#debug-games));
- `-cameras` in a replay's chat shows the 4v4 overview's [camera
  tool](replay-your-games.md#the-overview) for that game;
- the [developer options](developer.md) apply.

### Adding a plugin from a folder

**Add a plugin** asks for a folder that holds a `plugin.yml`, then copies the plugin into
`ProLeak/plugins/<id>` (the `id` of its `plugin.yml`) and loads it. Only the files a plugin
release may hold are copied; hidden files and folders (such as `.git`) stay behind. A folder
inside the game's folder, or one that holds it, is refused. Adding the same plugin again replaces
the copy; a plugin with the same id from the registry or copied in by hand is never replaced.

In **Mods** the plugin shows with the others, marked **Local** in its top right corner. Its
**Delete** button deletes the copy in `ProLeak/plugins/<id>` (**Disable** keeps it); the folder it
came from stays. A plugin with `update.github` in its `plugin.yml` shows **Update to** when its
repo's latest release is newer than the copy: the update downloads that release's source archive,
whose `plugin.yml` must have the release's version, and loads it again if it was enabled. It never
updates by itself.

Turning developer mode off disables these plugins and hides them from **Mods**; their files
stay. They stay disabled until enabled again in developer mode.
