# Settings

ProLeak's own settings live in `ProLeak/config/proleak.yml` in the game folder. The Mods menu
changes the common ones (recording, the stream, disabled plugins); the rest are edited in the
file. Each plugin keeps its settings in its own file, `ProLeak/config/<id>.yml`, edited from the
plugin's **Settings** button.

```yaml
dev: false            # true: developer mode
chat_prefix: "!"      # prefix of chat commands
disabled: []          # plugin ids that stay unloaded
budgets:              # per-plugin time budgets
  kidev.twitch-names: {handler_ms: 50, load_ms: 2000}
record: false         # true: record every game to ProLeak/recordings
stream: false         # true: start the event stream with the game
```

A value of the wrong type falls back to that key's default, with a warning in the log, and the
rest of the file still applies. An unknown key is ignored with a warning.

## General

| Key | Default | Meaning |
|---|---|---|
| `record` | `true` | Record every game. See [Replay your games](replay-your-games.md). |
| `share_keep` | `[my_name]` | What a shared recording keeps: any of `my_name`, `my_id`, `ally_names`, `ally_ids`, `enemy_names` and `enemy_ids`. **Shared copies keep the names of** and **Shared copies keep the account ids of** under **Recordings** in `Mods > Advanced` set it. See [Sharing a recording](replay-your-games.md#sharing-a-recording). |
| `count_cave_sends` | `true` | The mercenaries and king upgrades sent to a lane show over its cave once for each kind, with how many on the icon. `false` shows an icon for each one, as the game does. **Group the sends over each cave** under **Special settings** in `Mods > Advanced` sets it; the change applies from the next game. |
| `replay_catch_up` | `fastest` | How fast a replay jump plays on from the keyframe it lands on to the point asked for. `normal` plays at the replay's speed; `smooth`, `balanced` and `fast` start at 8x and halve the rate while the game's frames run longer than 45, 70 or 110 ms; `fastest` stays at 8x whatever the frames. **Catching up after a jump** under **Replay settings** in `Mods > Advanced` sets it; the next jump uses it. |
| `replay_keep_units` | `true` | A replay jump keeps the model of each unit that is the same unit before and after it (same type and colour, alive and not hidden): it moves to its place, and only its buffs, abilities and flags change. `false` makes every unit again, which takes longer and shows each one vanish and come back. Set only in `proleak.yml`. |
| `replay_autotab` | `true` | In a replay's overview, every lane shows through each build phase (autotab). `-autotab` flips it until the next replay. **Every lane's fighters in build phases** under **Replay settings** in `Mods > Advanced` sets it. |
| `replay_autotab_icons` | `alone` | Where the fighters' icons show while autotab shows every lane: `over` the units, `alone` (the units and the effects they carry hidden), or on the `ground` under the units. **Fighter icons in build phases** under **Replay settings** sets it; it applies at once. |
| `replay_start_view` | `top_down` | The view a replay starts in and keeps through its first build phase, while the players connect: `overview`, `top_down` (the overview looking straight down) or `standard`. **View at the start** under **Replay settings** sets it. |
| `replay_start_hide_interface` | `true` | A replay starts with the interface hidden (the chat, the game's messages, the speed slider). **Hide the interface at the start** under **Replay settings** sets it. |
| `replay_start_timeline` | `true` | A replay starts with its timeline shown. **Show the timeline at the start** under **Replay settings** sets it. |
| `replay_build_view` | `top_down` | The view a watched game switches to as each build phase after the first starts: `keep` (the view stays), `overview`, or `top_down` (the overview looking straight down). A jump in a replay switches nothing on its way; once there, the replay shows the view it would have reached by playing there. `-autoview` stops these switches for the replay. **View when a build phase starts** under **Replay settings** sets it. |
| `replay_fight_view` | `overview` | The view a watched game switches to as each fight starts, as `replay_build_view`. **View when a fight starts** under **Replay settings** sets it. |
| `replay_lane_marks` | `result, time, survivors` | What a lane's mark on the ground shows as it leaks or clears in a watched game: `off`, or any of `result` (LEAK or the pro leak over the percent leaked, or CLEARED), `time` (how long into the fight it came) and `survivors` (on a clear, the share of the lane's fighters still standing), separated by commas. **Lane results on the ground** under **Replay settings** sets it. |
| `render_savings` | `true` | A split screen's panes (the overview's, or a plugin's) render without shadows or anti-aliasing, which draws about nine in ten fewer shadow casters. `false` renders them like the main view. **Optimize split screens** under **Special settings** in `Mods > Advanced` sets it. |
| `stream` | `false` | Start the event stream with the game. See [Stream events](stream-events.md). |
| `chat_prefix` | `"!"` | The prefix of chat commands: 1 to 3 characters, without spaces. |
| `disabled` | `[]` | Plugin ids that stay unloaded. **Disable** in the Mods menu adds to it. |

## Features

| Key | Default | Meaning |
|---|---|---|
| `stream_port` | `47600` | The stream's port on `127.0.0.1`, from 1024 to 65535. |
| `stream_origins` | `[]` | Browser pages allowed to connect to the stream. |
| `stream_token` | made at first start | The stream's token. `Mods > Advanced > New token` replaces it. |

## Developer mode

`dev: true` turns on developer mode, and so does **Enabled** under **Developer mode** in **Mods >
Advanced**, which saves the key. The block shows the rest of developer mode only while it is on:

- a plugin reloads when a file in its folder changes;
- the **Solo & Co-op** screen shows the cards that start [local games](local-games.md), and the
  `local_*` keys set them up;
- **Add a plugin** in **Mods > Advanced** adds a plugin from a folder on the computer;
- the **Logs** tab of **Mods** shows the last lines of the log;
- **Record debug games** captures every game in full detail (see
  [Debug games](developer.md#debug-games));
- `-cameras` in a replay's chat shows the 4v4 overview's [camera
  tool](replay-your-games.md#the-overview) for that game;
- the [developer options](developer.md) apply.
