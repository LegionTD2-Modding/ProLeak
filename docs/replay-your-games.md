---
icon: material/replay
---

# Replay your games

ProLeak can record official and local games for later playback as a spectator or from your own
perspective with your HUD. Each recording is a single file you can keep and share.

## Recording your games

Recording is enabled by default. To disable it, turn off **Record games** under **Recordings**
in `Mods > Advanced` (or set `record: false` in `ProLeak/config/proleak.yml`). Changes apply
from the next game so each recording covers a complete game.

While recording is enabled, ProLeak records all official games. It records local games using the
standard rules (the **Legion TD 2** card in [local games](local-games.md)) or a plugin mode with
recording enabled (`record=True` in [`modes.mode`](modes.md)). Other plugin modes are not
recorded.

If you disconnect and rejoin the same game, recording resumes in the same file.

Each game is saved to `ProLeak/recordings/<date>-<time>-<game id>.ltd2demo`. A "Game saved"
toast confirms completion or explains why the file could not be written.

## Watching a recording

`Mods > Recordings` lists recordings like the game's match history, newest first. Each row shows
the result, queue, last wave, date, and your value, workers, income, leaks, build and legion.
Page size depends on the available screen space. Search by date, result, queue, official or
local, board or game version. Navigate between pages, filter by result or type (won, lost,
official, local or incomplete), or **Import** a recording. Each game has three buttons:

:material-eye: **Watch**
:   Plays the recording as a spectator. It starts on the recorded player's lane during the first
    build phase, once all players have joined (or 30 seconds before the first fight if any are
    missing). The intro and preceding wait are skipped. The map stays in daylight throughout.

:material-share-variant: **Share**
:   Saves a copy to send to others: see [Sharing a recording](#sharing-a-recording).

:material-delete: **Delete**
:   Deletes the file after confirmation.

**Move old recordings**, under **Recordings** in `Mods > Advanced`, moves recordings that the
current game version cannot play into `ProLeak/recordings/.old` after confirmation. They
disappear from the list but remain on disk. Move a recording back into `ProLeak/recordings/` to
list it again.

Use **Import** to add a shared recording. Select the file in the file picker. ProLeak copies it
into `ProLeak/recordings/`, where it appears and plays like your own recordings. Invalid files
are skipped with an explanation, and duplicate files are not copied. For local games, import
also reports whether the file matches its [chain](#the-chain-of-a-local-game).

The game's match history (`Profile > Match History`) also shows **Watch** and **Share** buttons
below each recorded game.

During playback, use the pause button on the top bar and the speed slider below it. The keyboard
and top bar's wave controls provide additional controls. Each chat command confirms its action
in chat and shows how to undo it:

| Control | Chat command | Effect |
|---|---|---|
| Pause button | `-pause`, `-resume` | Pauses or resumes playback. |
| Speed slider | `-speed 2` | Sets playback speed: 1 in the middle, 2x, 4x and 8x to the right, and 1/2x, 1/4x and 1/8x to the left. |
| ++space++ | `-standard`, `-overview` | Cycles through the standard view, [overview](#the-overview), top-down overview (as with `-orthographic`) and back to the standard view. Replays start in the view selected by **View at the start** (top-down overview by default). Your choice lasts until the next replay. |
| ++tab++ | | Shows all players' lanes while held (see [The watching HUD](#the-watching-hud)). With autotab disabled, ++tab++ toggles them instead. |
| Right click on the wave number | `-timeline` | Toggles the timeline above the top bar's waves. Right-clicking the timeline also hides it. It appears at replay startup unless **Show the timeline at the start** is disabled. To move it, hold ++ctrl+shift++ (the game's HUD move shortcut). An outline appears and you can drag it anywhere except by its line. The waves become visible again. Hide and show the timeline to reset its position. |
| ++q++ | | Adds legion spells and power scores to the boards, and replaces resources with leak totals (see [The watching HUD](#the-watching-hud)). Press ++q++ again to restore the previous columns. |
| | `-numbers` | Shows the gold, healing and damage numbers over the units. `-numbers` again hides them. The choice lasts for the session. |
| | `-autotab` | Toggles autotab in the overview (see [The watching HUD](#the-watching-hud)), enabling it even if **Every lane's fighters in build phases** is off. The choice lasts until the next replay. |
| | `-autoview` | Toggles automatic view changes at build and fight phases (**View at the start**, **View when a build phase starts** and **View when a fight starts**). Reenabling it switches to the view configured for the current phase, unless that setting keeps the current view. The choice lasts until the next replay. |
| | `-cameras` | Toggles the 4v4 overview camera tool for the current game in [developer mode](settings.md#developer-mode) (see [The overview](#the-overview)). |
| | `-orthographic`, `-perspective` | `-orthographic` switches all cameras to a top-down view without perspective. Clicks, box selection and unit hovering still work. Run `-orthographic` again or use `-perspective` to restore the game's view. |
| Timeline | | Displays a timeline in the game's reroll window frame, with the current time on the left. Above the line are time labels spaced according to recording length (except where a wave icon appears) and each wave's icon above its build phase. Ticks mark the start of build and fight phases, and a yellow knob marks playback position. Below the line, shields mark build phases and crossed swords mark fights. Hover over the line to preview a destination. A pale cursor marks it, and the third row on the left shows its time, wave and phase (`W7 fight`), and offset from the current playback time (`+1:20`, `-0:45`). Click anywhere in the timeline band to jump there. The game's pointing cursor appears on hover. Clicking near a phase's start or its icons jumps to that start. Below the time are arrows to the previous and next wave's build phase, with the current wave (`W7`) between them, a loop button to repeat the fight, and a button to switch to the wave's other phase (crossed swords during build, shield during fight). The loop button is highlighted while active. Changing waves disables it. On the final wave, the loop restarts the fight before the end screen. Each sudden death has its own build and fight phases, numbered as in the game's header (22, 23 and so on, using wave 21's units). The arrows, loop and phase button treat each as a separate wave. |
| A wave on the top bar | | Jumps to that wave's build phase. Click again to jump to its fight, and again to return to its build phase. A spinner appears until the jump completes. |
| **Continue** | `-leave` | Leaves the replay. If a recording ends before the match end screen (a player left or recording stopped), ProLeak shows its own end screen without a victory or defeat result. Complete recordings show the game's original end screen. The playback bar belongs to the match interface and hides during menus, loading screens and the end screen, reappearing with the match. |

Jump forward or backward without leaving the replay. During loading, ProLeak prepares keyframes
at the start of each fight and one second into each build phase. The loading screen waits until
they are ready. Each jump loads the nearest keyframe at or before the requested time, then plays
silently at 8x until it reaches that time. Jump duration does not depend on direction or
distance. After the jump, the speed slider shows the resumed playback speed.

Units that match before and after the jump (same type and color, alive and visible in both
states) keep their models. They move to their new positions, with only buffs, abilities and
flags updated. Other units appear immediately without fading. Set `replay_keep_units: false` in
[`proleak.yml`](settings.md) to recreate all units instead.

**Catching up after a jump**, under **Replay settings** in `Mods > Advanced`, can reduce the 8x
catch-up speed during slow frames (such as crowded fights). Smooth, Balanced and Fast halve
speed during slow frames and double it when frames become fast again, between 1x and 8x. Normal
does not speed up playback. See [`replay_catch_up`](settings.md).

During a jump, game world sounds are muted and a loading spinner appears over a slightly
darkened screen. ProLeak rebuilds the tower order on the scoreboard and the fighter icons shown
by ++tab++ using the current units. Pause, play, speed, timeline and top bar wave controls
remain disabled until the jump completes and towers settle. If the game reads no data for three
seconds, ProLeak stops waiting, continues and logs the timeout.

For recordings from older game versions, forward jumps process all intermediate records
immediately, while backward jumps restart playback from the loading screen. Once a **Continue**
button appears (on the game's end screen or ProLeak's end screen for incomplete recordings),
only Continue remains available. When paused, a jump plays for at least one second beyond its
keyframe to let the game apply incoming data before pausing again. If playback was running, it
resumes at the same speed. Motion blur is disabled while paused or during a jump.

### The overview

The overview uses the game's stream client view. In 2v2 games, one camera shows all four lanes
from above. When all players on a side finish the wave, that half of the screen switches to the
king corridor with the king at the bottom (after three seconds if the last player leaked). Each
side switches independently. From wave 21, the switch depends only on the current fight's
results. The wide view returns at the next build phase. Transitions fade over 0.4 seconds, as on
the game stream, covering the affected half or the whole screen if both change. Motion blur is
disabled during transitions. Enabling the overview during a fight immediately shows the king of
any side that has already finished.

The official stream client supports only the 2v2 map. For 4v4 games, ProLeak splits the overview
into four panes: AB and CD lanes on the left, EF and GH on the right. Each pane shows its pair's
lanes or their shared middle if they build together. It switches to its side's king once both
players finish the wave. A transition to the shared middle fades over that pane. When both panes
on a side show the king, they merge into one half.

Each pane looks slightly beyond the end of its lanes toward the king, zoomed out by three mouse
wheel notches. The wheel zooms all four panes together. Each pane displays 80% of its camera's
width, stretched to fill the pane, hiding adjacent lanes and empty space beyond the map. A 4
pixel gap in the board title color separates the left and right panes below the top bar and HUD.
Sounds play at half the volume of the 2v2 overview. Clicks select units within the clicked pane,
and box selection is limited to the pane where it starts. Selected units' range circles appear
in all panes.

**2v2 overview**, under **Replay settings** in `Mods > Advanced`, can use two cameras instead
(`replay_2v2_overview: two_cameras`). Each half shows its team's two lanes, framed like a 4v4
pane, and switches to its king in the same way. The mouse wheel and camera tool behave as in
4v4. Changes apply immediately to the game you are watching.

In [developer mode](settings.md#developer-mode), `-cameras` opens the camera tool as a
**Cameras** tab on the left edge of the overview's lane panes (4v4 panes or 2v2 panes with two
cameras). The tool identifies the current view. Perspective and top-down overviews have
independent settings for 4v4 and 2v2. Minus and plus buttons adjust a setting by one step, and
the outer double buttons by ten. Changes appear immediately:

| Setting | Starts at | Changes |
|---|---|---|
| Width | 0.80 | fraction of each pane's width displayed, from 0.30 to 2.00 (above 1.00 shows beyond the camera's normal width) |
| Height | 1.00 | fraction of each pane's height displayed, from 0.30 to 2.00 (equal to Width preserves the image's proportions) |
| Lift | 0.00 | moves the image vertically within the pane, as a fraction of half its height |
| Distance | 1.00 | multiplies each camera's distance from its lanes |
| Zoom | 1.19 | mouse wheel zoom multiplier, from 0.60 to 1.60. Each step is one wheel notch (plus zooms out), and the row updates with the wheel |
| Toward king | 1.00 | distance beyond the end of the lanes toward the king, in map units |
| Move x, Move y, Move z | 0.00 | moves every camera along the map's width, its height and its length, in map units |
| Pitch, Yaw, Roll | 0 | rotates each camera around its own axes (pitch and roll) or the map's vertical axis (yaw), in degrees |

Stretch shows how much the image is widened relative to its original proportions. **Reset**
restores all settings for the view, including zoom. Each button press logs the view's settings
on one line (`cameras: perspective width 0.80 height 1.00 ...`) and saves both views' settings
in `ProLeak/config/cameras.json`, loaded at the next startup. Both views share the zoom setting,
which lasts only until the game closes and is not saved.

At the end of a game in the overview, each half shows its team's king and victory or defeat
banner. Victory music plays regardless of the recorded player's team. In the standard view, the
game ends as recorded, with the recorded player's result, corresponding music and camera focused
on the defeated king. Mouse and keyboard camera movement is disabled in the overview. The first
time you leave the overview in a game, the standard camera shows the middle of the map at
maximum zoom out. Later switches restore its previous position.

In the overview, players' emotes appear over the map as in the game stream, in the nearest pane.
The minimap and single-team scoreboard are hidden. Received sends and their mythium costs appear
above each lane's cave, on its side (the game stream places them below the lane). They are
larger than in the standard view, which already enlarges them compared with the official game.
Each mercenary or king upgrade type appears once, with a white count outlined in black at the
bottom right (**Group the sends over each cave** under **Special settings** in
`Mods > Advanced`, applies to all games). World sounds travel twice as far and play at 70%
volume, like the game stream, because the camera is higher. The official stream view hides the
entire HUD, but ProLeak keeps the remaining HUD for playback controls and boards. The overview
works in any spectator game. Plugins can enable it with
[`camera.overview`](api/camera.md#overview).

### The watching HUD

When spectating, ProLeak's boards replace the scoreboard and power scores in both the standard
view and the overview. In replays, they appear from the loading screen onward and the original
boards never appear. The standard view has one board across the bottom of the screen. Each
overview pane has a separate board at the bottom, with its own column headers and the players in
that pane.

In a replay, each column is sized from the start to fit its widest entry in the entire recording
(such as the longest name or largest gold amount). All boards use these widths, keeping their
positions stable. In live games, columns grow to fit the widest entry seen so far and never
shrink. Rows follow lane order from left to right. Text and icons use the same size on all
boards, including split views. Name, legion and fighter columns have no header. Other columns
use a short label or game icon, with the original game terminology in the tooltip.

In the standard perspective view, click a row to move the camera to the player's game camera
bookmark. During fights, this focuses on their fighters. During build phases, it focuses on the
center of their visible fighters or their lane if they have none. The team value and worker
display at the bottom left is hidden while spectating. The opening versus screen appears in the
standard view, but is skipped (including its sound) in the overview.

Each player row shows, from left to right:

- Send mode, player name in their color, starting rank icon (as shown on the loading screen,
  with rating on hover unless hidden), and a flame for a shutdown bounty, as on the game's power
  scores. A green tick means Auto Income, a red tick Auto Power, and the save ping icon means
  saving. Icons appear when the game reports the mode. The server sends only the player's own
  team's choices, so recordings show modes only for that team.
- Legion icon. Hover to list the player's legion spells: chosen spells first, then spells
  granted by special modes (Superhero after waves 6 and 16, Mini & Wumbo's four at the start)
  while a tower or fighter still carries them. Spells on the ground fighter icons appear twice
  as large during this hover.
- The latest eight fighters, followed by the number of older fighters not shown. Opening
  fighters have a white outline. Hover to show the player's roll and the number of each fighter
  on their lane in a box above the board (dimmed if none are present). Upgraded fighters appear
  immediately after their base fighter, with their own icon and count.
- Gold, mythium, workers (queued workers appear afterward, smaller and grey, such as `3 +2`),
  income and value. Value uses the game's recommended value colors: green when close, yellow for
  a small difference and red for a large difference.
- Remaining rerolls out of the total available.

++q++ adds a column after the fighters with the player's legion spells and the game's legion
spell icon as its header. Hover over the header to see every player's spell choices. Resources
are replaced with net worth, gold gained from leaks, leak and catch values, and total mythium
(labeled Total). A final column displays the power score with the game's power score icon, then
the waves in gold on which the player caused a leak of at least 40% or leaked at least 40%.

A replay omits columns that contain no data for any player, such as legion spells if none were
chosen, and rerolls unless all players' rerolls were recorded (only spectators receive other
players' rerolls). Columns populated later, such as chosen spells, appear empty from the start
at their full width. Live games show all columns, with rerolls visible while all players' values
are known. Replays also hide the Ready button's status line ("Waiting for ...").

Hover over a player row to see:

- Sends beside the board. The left strip shows the recipient's name and an arrow in their color,
  followed by outgoing mercenaries and king upgrades for the wave. The right strip shows
  incoming mercenaries, followed by an arrow and the sender's name in their color. Counts appear
  in white with a thick black outline at the bottom right of each icon. Queued icons are faded.
  Clicking either strip moves the cursor to the recipient's or sender's row, respectively.
- Fighter icons covering their grid squares on the lane. Legion spell icons appear at the
  fighter icon's top right with black borders. Hover over the player's legion to double their
  size and give the fighter and each spell a black and white border. During a replay's build
  phase, fighters on the opposing team are reconstructed from the coming wave's build in the
  recorded end screen.
- The player's loading screen name card, fully visible beyond the top of their lane and bordered
  in their color. The sender's and recipient's cards remain faint. All other cards are hidden.
- In the overview, a red enemy lane glow along the recipient's lane walls, with crossed swords
  in the player's color above both cave flags, as in the game's normal targeting display. White
  crossed swords appear on either side of the recipient's name card, and white chevrons beside
  the sender's card (only one side if the other would overlap a card). These symbols are always
  fully visible. The overview never shows the recorded player's default glow and swords. The
  standard view shows only those, as originally seen by the recorded player.
- In the overview, the map is shaded dark blue except for the player's lane, their recipient's
  lane and their sender's lane. Visible name cards, swords and chevrons render above this
  shading. The recipient's and sender's lanes are lightly tinted in their respective colors,
  below the red glow. The player's lane is outlined and tinted in their color, fading down and
  back up every 2.4 seconds while hovered. Units stay visible and health bars remain bright. A
  pane showing the player's king after their pair finishes the wave is not darkened. For
  partners building together, their lane is the shared middle.
- All game waves on the top bar instead of the usual five. Cleared waves have a green tick, and
  leaked waves show the leak percentage in red. Above each reached wave, its icon shows the
  mythium sent to the player.

++tab++ shows the same information for all players except lane glows, swords, chevrons and dark
shading (which would highlight every lane). All name cards appear fully visible with their
player's color border. Only the outgoing send strip appears beside each board, without a name or
arrow. Clicking it still moves the cursor to the recipient's row. ++tab++ also shows outgoing
mercenaries and king upgrades below each lane (faded if queued), hiding the game's bars above
fighters with ground icons. Partners building together count as one player: their combined sends
appear below the shared middle and received mercenaries beyond their name cards.

Hold ++ctrl++ to replace ground fighter icons (shown by ++tab++, autotab or hovering a player
name) with attack and armor types. The top-left half shows the attack type, and the bottom-right
half shows the armor type, separated diagonally from top right to bottom left. Each half
displays its effectiveness against the wave used by the game's unit tooltip (the next wave, or
current wave during a fight), using the same calculation. Attack shows bonus or reduced damage
against the wave's armor. Armor shows effectiveness against the wave's attack. Positive values
have a `+`, negative values a `-`, and neutral values show `0%`, all with a black halo. Each
percentage and its half of the icon border uses the colors below, interpolated between adjacent
stops:

| Percent | +25 | +20 | +15 | +5 | 0 | -10 | -15 | -20 | -25 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Colour | `#1A9850` | `#3DA66A` | `#69B582` | `#A1C9AA` | `#A0A0A0` | `#D98B82` | `#D66C60` | `#D34C3D` | `#D73027` |

Values beyond +25% or -25% use the corresponding endpoint color. Units that deal no damage have
a dark attack half and border. Mercenaries below the lanes keep their original icons.

With ++tab++ active, hovering a player row still highlights their lanes and shows their waves
and full send strips. Their name card appears fully visible with a border, and only the sender's
and recipient's cards remain faint. With ++tab++ inactive and no hovered player, all cards
appear faint and unbordered. Replays show sends from the start of the build phase (the other
team's sends are recorded only at wave spawn but displayed earlier). Hover over the top bar's
waves to show every wave.

The top bar retains five wave slots until the game ends. Near the last wave, unused slots on the
right remain empty to prevent the waves shifting toward the center. Each sudden death repeats
wave 21 and adds a wave 21 entry. Its tooltip uses the game's header numbering (22, 23 and so
on). Replays show all recorded sudden deaths from the start. Live games add them as they occur.
The active sudden death is the current wave.

In the overview, autotab shows the same lane information as ++tab++ throughout each build phase.
Lane overlays fade in over half a second at the start of the build phase and fade out when the
fight begins. The top bar retains five waves. Only ++tab++ or hovering a player name shows all
waves. While autotab is active, hovering a name also highlights the player's lanes (glow,
swords, chevrons) and waves. Hold ++tab++ to show every lane, and use `-autotab` to disable
autotab. **Fighter icons in build phases** controls how icons appear during autotab: over the
units (as with ++tab++), alone (hide units and effects, leaving only icons on the grid), or on
the ground below the units.

When a lane leaks, red LEAK text appears above the percentage in the middle of the lane, over
units and health bars, until the fight ends (before fighters return). A pro leak (17% or less,
as defined by the game coach) shows a white proleak emote above the percentage. A lane that
kills the entire wave without leaking shows CLEARED in green. Partners building together receive
one marker in their shared middle once both finish, with their average leak percentage.
**Lane results on the ground** under **Replay settings** controls the marker: show the result,
elapsed fight time, or for a clear, the percentage of fighters surviving (such as `75%  0:42`,
with the percentage styled like a leak). Uncheck all options to hide markers.

A name card appears on the ground beyond the top of each lane, under units and without its flag,
at the same distance from the lane as the sends below it. Partners building together have both
cards side by side beyond their shared middle. These markers are anchored to the map, so their
position and size remain stable when cameras move or zoom, in every view and pane.

While you watch a game, ProLeak hides several of the game's marks:

- the guild emblem under each lane
- the yellow upgrade arrow over the recorded player's towers that can be upgraded with their gold
- the orange arrow over towers eligible for the selected targeted legion spell
- the text above a lane's bottom flag when hovered

In replays, both teams' fighters leave their lanes together at the start of the build phase. The
recording normally hides the opposing team's fighters slightly earlier, when they leave the
recorded player's vision at the end of the fight. The replay removes the recorded player's fog
of war and hides teammates' build cursors and name labels.

When spectating, player map pings appear without sound, as in the game stream. Leak and
king-reached pings retain their sounds. Ability target pointers for selected fighters and
floating gold, healing and damage numbers are hidden (use `-numbers` in a replay to show the
numbers). The build grid remains visible during fights. Replays omit the recorded player's
trophies (such as reaching wave 21) and their research levels that the game would add to their
king upgrade bar on the top bar. The overview also hides the king-under-attack alarm (colored
screen fringes and corner smoke), which would obscure its panes.

The Hide interface button (chat icon above the menu buttons) toggles chat, chat sounds, game
messages above chat, damage tracker and wave guide buttons, and the replay speed slider. Hidden
chat clears its messages and stops receiving them, keeping it out of sight. Chat input and chat
command responses still work. Replays start with the interface hidden unless
**Hide the interface at the start** is disabled. Live spectator games hide it in the overview
until you first use the button. Your choice then persists until the next replay.

!!! info

    ProLeak plays recordings through its local server, so replay data is never reported to the
    official servers. Player names and avatars come from the recording.

### The whole board

During the original game, the server sent opposing fighters, mercenaries and king upgrades only
at the start of each wave. Replays reconstruct enemy towers at the start of each build phase,
with the positions and types used in that wave, along with incoming mercenaries and king
upgrades. Like your own towers, they hide while their fighters fight and reappear during the
next build phase. Towers sold before the next wave disappear from the build.

The scoreboard also includes data normally available only to spectators:

- Every player's opening, from their fighters of the first wave (wave 3 in Mini & Wumbo).
- Every player's fighters from the entire game, visible from the first build phase. Fighters
  appear as originally placed, so upgrades appear as their base fighters. This includes
  late-joining players and players who have not yet chosen their legion.
- The opposing team's value, workers, income, gold and mythium at each wave's start, displayed
  from its build phase, and total mythium (saved, sent and spent on king upgrades). These values
  come from the end screen and are unavailable if recording stops before it.
- The opposing team's leak gold (lost to leaks, gained from leaks and leaks covered) after each
  wave. ProLeak calculates it from the end screen's lane leaks and catches using the official
  rules. Lost and covered amounts are exact. Individual gains may differ by a few percent
  because the end screen omits mercenary stacks and shutdown bounties. The team total matches
  the recording.

### Playback limits

A recording contains the messages received from the server during the game. It does not contain:

- **When the other team built.** All enemy towers appear at the start of the build phase because
  the recording receives them only when the wave starts.
- **The other team's gold and mythium between two waves.** The end screen records these at each
  wave's start. The scoreboard keeps those values until the next build phase.
- **Rerolls left**, which only a spectator receives.
- **What was sent only to you**, such as your Mastermind roll windows.

### A recording from another game version

A recording plays as recorded on the game version that created it. On a different version,
**Watch** checks compatibility first:

- When ProLeak can read or convert every message, it offers **Watch anyway**. The game itself may
  behave differently on the new version, so the replay may not match the original game.
- Otherwise, ProLeak explains why the recording cannot play.

## Recording contents

- All messages sent by the game server or your client during the game, including chat.
- The game version, the map, the queue, the players' names and account ids, and their legions.
- The game result and your row on the end screen.
- The game's unit, effect and wave names, their icon names and the map layout, as of the version
  played. [Demo Viewer](#watching-a-recording-in-a-browser) uses them.
- For local games: the server state at the end of each wave and its hash chain.

ProLeak never writes your login or session ticket.

Incomplete recordings (for example, if the game crashed or closed) play up to the last complete
ten-second segment.

### The chain of a local game

A local game's recording contains the server state at the end of each wave in a fixed byte
layout: each player's gold, mythium, workers, income, value and researches, and each unit's
type, owner, life, mana and position. The footer contains a hash chain. It starts with 32 random
bytes (the salt). Each wave adds a link: the SHA-256 of the previous link, the current wave's
state and all client messages since the previous state. Editing a state or message after the
game invalidates that link and every following link.

Import and DemoInfo verify the chain. "Intact" means the file matches the recorded chain.
"Altered" identifies the first wave that fails verification. Recordings with dropped messages
(counted in the footer) and official games have no chain. **Share** rewrites player names inside
messages, so it generates a new chain using the same salt if the original chain is intact.
Copies of altered recordings have no chain.

## Sharing a recording

Recordings contain all player names and account IDs. **Share**, in `Mods > Recordings` or the
game's match history, opens a file picker to save a copy. A card confirms when the copy is
saved. It plays like the original, including player avatars.

Choose which information shared copies retain under **Recordings** in `Mods > Advanced`.
**Shared copies keep the names of** and **Shared copies keep the account ids of** each allow
You, Your teammates and Your opponents. By default, all account IDs are removed and only your
own name is retained. Removed names become `Player` followed by the slot number, such as
`Player 5`, throughout all messages and game text, including the end screen and announcements.
Removed account IDs are replaced with slot-specific placeholders.

!!! warning "What the copy still holds"

    Names typed in chat using another form, such as a nickname, remain unchanged. The card
    reports how many messages still contain a player name in text ProLeak could not rewrite.

### Watching a recording in a browser

[Demo Viewer](https://viewer.proleak.org/) plays a shared recording in a browser, without
the game or ProLeak. Drop the `.ltd2demo` file on the page, or select it with **choose a file**.
The page shows the map from above with every lane, and each player's gold, income, sends and
leaks. Use the timeline to go to any wave, and change the speed up to 8x. If the recording
includes the end screen, the page also shows each player's build, economy, sends and leaks at every
wave, graphs such as win chance and net worth, and the final table. For official games, it links to
the game's page on [Drachbot](https://drach.bot).

The file stays on your computer. The browser reads it locally and uploads nothing.

Demo Viewer needs game data that older versions of ProLeak did not record. To watch an older
recording, use **Share** and open the copy. **Share** adds the data from the version of the game
you have installed, so recent changes to names and icons may appear in an older game.

## For tool authors

### Reading a recording

[`tools/DemoInfo`](https://github.com/LegionTD2-Modding/ProLeak/tree/main/tools/DemoInfo)
reports recording metadata, the game result, whether its checksum and
[chain](#the-chain-of-a-local-game) are valid, and the byte count by message type.

```bash
dotnet run --project tools/DemoInfo -- \
    recordings/20261014-213005-abc123.ltd2demo
```

Exit codes are 0 for a complete file, 1 for an incomplete or damaged file, and 2 for an
unreadable file. With `--against 26.10a`, it also checks whether the recording can play on that
version using the message formats ProLeak recorded for it.

### The file format

All integers are little endian. A varint is an unsigned LEB128 number, and a signed varint is its
zigzag form.

```ebnf
file    := magic header chunk* index footer trailer
magic   := "LTD2DEMO" u16(version, 1)
header  := u32(length) JSON
chunk   := 'C' u32(compressed length) u32(length) i64(first tick)
           deflate(records)
record  := varint(kind) signed-varint(tick - previous tick) body
index   := 'I' varint(count)
           { i64(first tick) i64(offset of the chunk's 'C')
             varint(records) }*
footer  := 'F' u32(length) JSON
trailer := i64(offset of 'I') u32(CRC-32 of every byte before the trailer)
           "LTD2DEND"
```

A record's tick is the client's estimate of server time in milliseconds. The first record in a
chunk uses the chunk's first tick as its reference. Chunks end after ten seconds of game time or
256 KiB of records.

| Kind | Body |
|---|---|
| 0, a server message | `u8(tag) varint(subject) varint(length) bytes`: the message's payload as received |
| 1, a client message | the same, with the payload as the game encodes it |
| 2, a dev line | `varint(length) UTF-8 JSON`: the decoded message, written in dev mode only |
| 3, a wave's state | `varint(length) bytes`: a local game's server state as a wave ended (below) |
| 4 to 15 | `varint(length) bytes`, reserved: a reader skips them |

The header's keys are:

- `format`, `game_version`, `proleak_version`, `map`, `queue`
- `slot` (the local player's index in `slot_ids`), `slot_ids`, `local`, `dev`
- `builder_types` and `seed` (null for an official game)
- `game_files` (each game assembly's SHA-256)
- `mode` and `mode_version` (the local game mode as `plugin:name`, and its plugin version, empty
  otherwise)
- `tables` (the [game data](#the-game-data) of the version played, absent when ProLeak could not
  read it)

The footer's keys are:

- `result`, `waves`, `records`, `dropped`
- `messages`: every recorded message type by full name, with its format (tag, subject,
  fingerprint and fields in the order its reader reads them)
- `broken`: message types whose reads ended early during recording
- `card`: the recorded player's end screen row (`value`, `workers`, `income`, `leak_first`,
  `leak_second`, `wave_unit`, `legion_icon`, `spell_icon`, and `opening` and `build`, which list
  the first and last wave's unit types and their counts)
- `ranks`: each player's loading screen ratings (`slot`, `elo` for the exact account rating,
  `rating` for the displayed card rating, `peak_last_season` for the card border, and
  `show_ranks`). Missing values are null and are not displayed in replays.
- `chain` for a local game: `salt` and `links` (each wave's link in order, as lowercase hex)

Readers ignore unknown keys.

#### The game data

`tables` is the base64 form of a raw deflate stream that contains a JSON object in UTF-8. **Share**
adds it to copies of recordings without it, from the installed version of the game. Its keys are:

- `format` (1), `game_version` (the version the data comes from) and `map`
- `units`: each unit's `id`, `name`, `icon`, `class`, `legion` and `mythium` (its cost as a mercenary, or 0)
- `buffs`: each effect's `id`, `name`, `icon`, `tooltip` and `good`
- `spells`: each legion spell's `id`, `name`, `icon`, `tooltip`, `marks` (the numbers of the
  abilities it adds to a unit) and `buff` (the number of its effect, or -1)
- `researches`: each one's `id`, `name`, `icon` and `mythium` (its cost)
- `masterminds` and `legions`: each one's `id`, `name` and `icon`
- `waves`: each wave's `number`, `name`, `unit` and `amount`
- `regions`: each map region by name, as its lowest x and z, then its highest x and z

The position of an entry in `units`, `buffs` and `researches` is the number that game messages use
for it.

#### Wave states

A wave state (layout 1) starts with `u8(1) i32(wave) i32(players)`. For each player in slot
order, it contains
`i32(slot) i32(gold) i32(mythium) f32(workers) i32(income) i32(value) i32(researches)`, followed
by each research in ordinal ID order as `string(id) i32(stacks)`. Then it contains `i32(units)`,
followed by each standing unit in unit number order as
`i16(unit) string(type) i32(owner) f32(life) f32(mana) f32(x) f32(z)`. Strings use a varint byte
count followed by UTF-8. Floats retain their original bits.

Each link is the SHA-256 of
`bytes(previous link, the salt for wave 1) i32(state length) state i32(messages)`, followed by
each client record since the previous state in file order as
`i32(length) i64(tick) u8(tag) u16(subject) payload`. `length` includes the 11 bytes before the
payload.
