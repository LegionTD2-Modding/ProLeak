---
icon: material/replay
---

# Replay your games

ProLeak can save every game you play, official or local, and play it back later in the game:
as a spectator, or from your own seat with your HUD. A recording is a single file you can keep
and share.

## Recording your games

ProLeak records every game unless **Record games** is off: under **Recordings** in
`Mods > Advanced`, or `record: false` in `ProLeak/config/proleak.yml`. A change applies from the
next game, so a recording always starts at the start of its game.

If the connection drops and you rejoin the same game, the recording goes on in the same file.

Each game becomes `ProLeak/recordings/<date>-<time>-<game id>.ltd2demo`. A toast ("Game saved")
says when the file is complete, or why it could not be written.

## Watching a recording

`Mods > Recordings` lists your recordings like the game's match history, newest first: the
result, the queue, the last wave and the date, then your value, workers, income, leaks, build and
legion. A page holds as many as fit the screen without scrolling. The line over the list holds
the search (the date, the result, the queue, official or local, the board and the game version),
the page links, a filter (won, lost, official, local or cut short games) and **Import**. Each game
has three buttons:

:material-eye: **Watch**
:   Shows the game as a spectator, starting on the recorded player's lane in the first build
    phase once every player has joined, or 30 seconds before its fight if some are still missing
    by then. The intro and the wait before pass at once. The map stays in daylight throughout.

:material-share-variant: **Share**
:   Saves a copy to send to others: see [Sharing a recording](#sharing-a-recording).

:material-delete: **Delete**
:   Removes the file, after asking.

The game's own match history (`Profile > Match History`) also gets **Watch** and **Share** buttons
on a line of their own under each game that has a recording.

During playback the top bar's pause button pauses and plays, with the speed slider right under
it. The keyboard and the top bar's waves control the rest. Each chat command answers in the chat
with what it did and the command that undoes it:

| Control | Chat command | Effect |
|---|---|---|
| Pause button | `-pause`, `-resume` | Stops and starts the replay. |
| Speed slider | `-speed 2` | Sets the speed: normal speed (1) in the middle, 2, 4 and 8 times faster to the right, half, a quarter and an eighth to the left. |
| ++space++ | `-standard`, `-overview` | Steps through the views: the standard view, the [overview](#the-overview), the overview looking straight down (as `-orthographic`), then the standard view again. A replay starts in the view **View at the start** sets (the overview looking straight down unless changed); the choice lasts until the next replay. |
| ++tab++ | | Shows every player's lane (see [The watching HUD](#the-watching-hud)) while held; with autotab off, ++tab++ shows them and ++tab++ again hides them. |
| Right click on the wave number | `-timeline` | Shows the timeline over the top bar's row of waves, which it hides; again, or a right click on the timeline, hides it. It shows from the start of a replay unless **Show the timeline at the start** is off. It stays where it is, except while ++ctrl+shift++ is held (the game's own key to move its HUD): then it is outlined as the game's own modules are, and dragging it anywhere but its line moves it, and the waves show again. Hidden and shown again, it is back over the waves. |
| ++q++ | | Adds the legion spell and the power score to the boards and puts their leak totals in place of their resources (see [The watching HUD](#the-watching-hud)); ++q++ again takes them back. |
| | `-numbers` | Shows the gold, healing and damage numbers over the units; `-numbers` again hides them. The choice lasts for the session. |
| | `-autotab` | Turns autotab off in the overview (see [The watching HUD](#the-watching-hud)), or on when **Every lane's fighters in build phases** is off; `-autotab` again turns it back. The choice lasts until the next replay. |
| | `-autoview` | Stops the view switching by itself at each build phase and fight (**View at the start**, **View when a build phase starts** and **View when a fight starts**); `-autoview` again turns it back on and switches to the view the phase playing asks for (none when it keeps the view). The choice lasts until the next replay. |
| | `-cameras` | In [developer mode](settings.md#developer-mode), shows the 4v4 overview's camera tool (see [The overview](#the-overview)) for this game; `-cameras` again hides it. |
| | `-orthographic`, `-perspective` | `-orthographic` makes every camera look straight down on the lanes, without perspective; clicks, box selections and the mouse over units go through that view. `-orthographic` again, or `-perspective`, goes back to the game's view. |
| Timeline | | One line in the game's reroll window frame: the time, then the time above the line at steps that suit the recording's length (unless a wave's icon stands there), a short tick across the line where each build phase and fight starts, under the line each wave's build phase (a shield) and fight (crossed swords), each wave's icon above its build phase, and where the replay is (a yellow knob on the line). With the mouse on the line, a pale cursor follows it where a click would go, and on the third row on the left the timeline reads that point: its time, its wave and phase (`W7 fight`), and how far it is from the replay's point (`+1:20`, `-0:45`). A click on the line or anywhere in its band goes there, and the game's pointing cursor shows while the mouse is on it; a click a few pixels from the start of a phase, or on its icons, goes to the start of that phase. On the left, under the time, a row of controls: arrows to the build phase of the previous and the next wave either side of the wave playing (`W7`), a loop that plays the wave's fight again each time it ends (lit while on; going to another wave ends it; the last fight plays again where the game ends, before its end screen), and a button to the wave's other phase: crossed swords to its fight during its build phase, a shield back to its build phase during its fight. |
| A wave on the top bar | | Goes to the build phase before that wave; from that build phase, to the wave's fight, and from the fight back to its build phase. A spinner shows until the replay is there. |
| **Continue** | `-leave` | Leaves the replay. A recording that runs out before its end screen (a player left, the recording stopped) shows it in the middle of the screen, as the game shows its own at the end of a match, without a victory or defeat; one that reaches its end screen shows the game's own. The playback bar is part of the match's interface: it is gone while the game shows its menu, its end screen or a loading screen, and back as it was with the match. |

Going to another point jumps there, forward or back, without leaving the replay. While the recording
loads, the replay plans a keyframe for the start of each wave's build phase and fight (the loading
screen lasts until they are planned): each unit there as it was made, last synced and last changed
in each of its kinds of state, and the latest of each kind of game state (the wave, its timer, the
scoreboard's sources, sends, ranks and the rest). A jump goes to the keyframe at or before the
point: it cuts the game's history back to the start of the game and sends that keyframe, and what
was sent just before it, which carries keyframes past it, goes out again as recorded, without its
effects and sounds. Once the game has read it all, the board is made again from the game's own state
there. A unit that is the same unit before and after the jump (same type and colour, alive and not
hidden on both sides) keeps its model: it moves to its place, and only its buffs, abilities and
flags change. Every other unit is made as the game makes a unit it has just been sent (its model,
its place, whether it is hidden, its buffs), and shown at once without its fade.
`replay_keep_units: false` in [`proleak.yml`](settings.md) makes every unit again instead. A jump
sends the same small state whichever way it goes and however far. From the keyframe, the replay
plays on, without a sound, up to the point at 8x; the speed slider shows the speed the replay goes
on at afterwards. **Catching up after a jump** under **Replay settings** in `Mods > Advanced` can
slow it while the game's frames run long (a crowded fight): Smooth, Balanced and Fast halve the rate
while they do and double it again while they run short, between 1x and 8x, so the screen stays
smooth; Normal speed does not speed up at all; see [`replay_catch_up`](settings.md). While a jump
loads, the game plays no sound in the world (no unit, buff or effect sound, which every unit made
again would set off), makes each unit's model once, and shows every unit that appears without its
fade. The replay spreads what it sends and the units it makes again over several frames, so the
spinner keeps turning. The towers on the scoreboard (and the fighter icons ++tab++ lays on the
lanes) are then filed again from the units standing there, every quarter of a second, until two in a
row agree (no sooner than half a second, at most five seconds). Until the replay is at the point and
its towers have settled, the game's loading spinner shows over a slightly darkened screen, and the
replay takes no other control: pause, play, speed, the timeline, the waves on the top bar and the
controls all wait. A game that reads nothing more for three seconds is waited for no longer, and the
replay goes on (the log says so). For a recording made on an older game version, going ahead plays
every record between at once instead, and going back starts the recording again from the loading
screen. Once a Continue shows (the game's end screen, or the replay's own where the recording
stops), the replay goes nowhere else: the controls are gone and only Continue is left. A paused
replay plays on past its keyframe for at least one second, so the game applies the state it is sent
only as its clock passes (such as a tower hidden half a second after its fighter leaves), then
pauses again at its own speed. A playing one plays on, at the same speed. While a replay is paused,
while a jump loads and for a few frames after, the game's motion blur stays off.

### The overview

The overview is the view of the game's own stream client. In a 2v2 game one camera shows all four
lanes from high above. Once every player of a side has finished the wave, that side's half of the
screen cuts to its king corridor, with the king at the bottom (three seconds later when the last
of them leaked); each side cuts on its own. From wave 21 a side cuts only on the results of the
fight under way. The next build phase brings back the wide view.

The game's stream client knows only the 2v2 map. In a 4v4 game the overview splits the screen in
four the same way: the AB and CD lanes on the left, EF and GH on the right. Each quarter shows its
pair's two lanes, or only the lane it builds on when the pair builds together, and cuts to its
side's king once both of its players have finished the wave. When both quarters of a side show the
king, they become one half. Turned on again in a fight (from the standard view), the overview shows
at once the king of each pair that has already finished. Each quarter looks a little past the foot
of its lanes, toward the king, from three notches of the mouse wheel out, and the wheel brings all
four closer or farther at once. Each quarter sees 80% of its camera's width (80% of its horizontal
angle in perspective, of the width it covers straight down), about the same middle, stretched across
the quarter: the lanes beside its own and the void past the map stay out, and the camera keeps its
place and its height of view. A gap of 4 pixels in the boards' title colour parts the left quarters
from the right ones. The cameras leave it between the quarters, so the top bar, its phase pictures
and everything else the game draws over its cameras covers it. The game's sounds play half as loud
as in the 2v2 overview. A click picks a unit in whichever quarter it is in, and a box selection
picks within the quarter it starts in. A selected unit's range circles show in every quarter.

When the game is decided in the overview, each half shows its side's king with the victory or defeat
banner, and the victory music plays whichever side the recorded player was on. Decided in the
standard view, the game ends as recorded: the recorded player's result, its music, and the camera on
the king that falls. While the overview shows, the camera does not follow the mouse or the keys;
leaving it puts the camera back where it was.

The HUD changes for watching:

- The scoreboard splits: each pane has its own under it, listing the players whose lanes the
  pane shows (a whole team in 2v2, a pair in 4v4, a team again once its quarters become one). A
  click on it, or ++q++, shows the next view: fighters and resources, then leak and mythium
  totals, then the last waves' leaks.
- The mouse on a player's name, in that scoreboard or in the power scores, shows their fighters
  over their lane, and under it whether they save (SAVE) or send automatically (AUTO in green for
  income, in red for power) and the mercenaries they will send. A pane showing a king shows none.
- The power scores sit in the middle of the screen; the minimap and the one-team scoreboard go.
  The menu buttons on the right stay.
- The sends a lane receives show larger over its cave, as on the game's stream.

While the overview shows, the players' emotes float over the map as on the game's stream, each drawn
in the one pane nearest to it, and the minimap and the one-team scoreboard go. The sends a lane
receives, with their mythium, float over its cave on the lane's side, larger than in the standard
view (where they are already larger than the game draws them), where the game's stream view would
put them under the lane. Each kind of mercenary or king upgrade shows once, with how many over its
bottom right corner in white with a thick black outline (**Group the sends over each cave** under
**Special settings** in `Mods > Advanced`, in every game). Sounds from the map carry twice as far
and play at 70% of their volume, as on the game's stream, since the camera stands higher. The game
hides its whole HUD in its stream view; ProLeak keeps the rest of it, for the playback bar and the
boards. The overview works in any game watched as a spectator, and a plugin can switch it with
[`camera.overview`](api/camera.md#overview).

!!! info

    ProLeak plays a recording through its own local server, so watching one reports nothing to
    the official servers. The players' names and avatars come from the recording itself.

### The whole board

During the game the server sent you the other team's fighters only once each wave started, and
the wave's mercenaries and king upgrades only then. Playback shows the other team's towers from
the start of each build phase, where and as what they fight that wave, and the wave's
mercenaries and king upgrades at the same moment. Like your own towers, each one hides while its
fighter fights and shows again at the next build phase; a tower sold before the next wave is gone
from it.

The scoreboard also gets what only a spectator is sent:

- Every player's opening, from their fighters of the first wave (wave 3 in Mini & Wumbo).
- Every player's fighters of the whole game, from the first build phase: each fighter they
  placed, an upgrade shown as the fighter it was placed as. A player who joins late or has yet
  to pick their legion shows them too.
- The other team's value, workers, income, gold and mythium as they stood when each wave
  started, from the start of that wave's build phase, and their total mythium (what they kept,
  sent and spent on king upgrades). These come from the end screen, so a recording cut short
  before it leaves them out.
- The other team's leak gold (lost to leaks, gained from leaks, leaks covered) as it stood after
  each wave, worked out by the game's rules from what the end screen lists of every lane's
  leaks and catches. Lost and covered are exact; each player's gain can be a few percent off
  (the end screen does not keep a mercenary's stacks or shutdown bounties), and the team's gain
  adds up to what the recording says it was.

### What playback cannot show

A recording holds what the server sent you during the game. Missing from it:

- **When the other team built.** Their towers show whole from the start of the build phase,
  since the recording only learns of them when the wave starts.
- **The other team's gold and mythium between two waves.** The end screen keeps them once per
  wave, as the wave started; the scoreboard holds those values until the next build phase.
- **Rerolls left**, which only a spectator is sent.
- **What was sent to you alone**, such as your Mastermind roll windows.

### A recording from another game version

A recording plays as it is on the game version that recorded it. On another version,
**Watch** first checks the recording:

- When ProLeak can read or convert every message, it offers **Watch anyway**. The game itself
  may behave differently on the new version, so the replay may not match the original game.
- Otherwise it says why the recording cannot be replayed.

## What a recording holds

- Every message the game server sent during the game and every message your client sent,
  chat included.
- The game version, the map, the queue, the players' names and account ids, and their legions.
- How the game ended, and your line of the end screen.
- For a local game: the server's state as each wave ended, and the chain over it.

Your login and session ticket are never written.

A file cut short (the game crashed or closed while recording) can still be played up to its
last ten complete seconds.

## Sharing a recording

A recording keeps everything: every name and account id. **Share**, in `Mods > Recordings` or in
the game's match history, asks where to save a copy, as a browser asks where a download goes, and
a card says when the copy is written. The copy plays like the original, with each player's
avatar.

What the copy keeps is set in `Mods > Advanced`, **Recordings**: **Shared copies keep the names
of** and **Shared copies keep the account ids of** each tick any of You, Your teammates and Your
opponents. By default every account id goes and only your own name stays. Each name that
goes becomes `Player` and its slot, such as `Player 5`, in every message and text of the game,
the end screen and the announcements included; each account id that goes becomes a stand-in of
its slot.

!!! warning "What the copy still holds"

    A name a player typed into the chat in another form, such as a nickname, stays as it was
    typed. The card says how many messages still name a player inside a text ProLeak could not
    rewrite.

## For tool authors

### Reading a recording

[`tools/DemoInfo`](https://github.com/LegionTD2-Modding/ProLeak/tree/main/tools/DemoInfo)
describes a file: its game, how it ended, whether its checksum and its
[chain](#the-chain-of-a-local-game) hold, and its bytes by message.

```bash
dotnet run --project tools/DemoInfo -- \
    recordings/20261014-213005-abc123.ltd2demo
```

It exits with 0 for a whole file, 1 for a cut or damaged one and 2 for a file it cannot read.
With `--against 26.10a` it also says whether the recording plays on that game version, from the
message formats ProLeak recorded for it.

### The file format

All integers are little endian; a varint is an unsigned LEB128 number and a
signed varint is its zigzag form.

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

A record's tick is the client's estimate of the server clock in milliseconds; the first
record of a chunk counts from the chunk's first tick. A chunk ends after ten seconds of game
or 256 KiB of records.

| Kind | Body |
|---|---|
| 0, a server message | `u8(tag) varint(subject) varint(length) bytes`: the message's payload as received |
| 1, a client message | the same, with the payload as the game encodes it |
| 2, a dev line | `varint(length) UTF-8 JSON`: the decoded message, written in dev mode only |
| 3, a wave's state | `varint(length) bytes`: a local game's server state as a wave ended (below) |
| 4 to 15 | `varint(length) bytes`, reserved: a reader skips them |

The header's keys are `format`, `game_version`, `proleak_version`, `map`, `queue`, `slot` (the
local player's index in `slot_ids`), `slot_ids`, `local`, `dev`, `builder_types` and `seed` (null
for an official game), `game_files` (each game assembly's SHA-256), and `mode` and `mode_version`
(the game mode a local game played, as `plugin:name`, and that plugin's version; empty otherwise).
The footer's are `result`, `waves`, `records`, `dropped`, `messages` (each message type the
recording holds, by full name, with its format: tag, subject, fingerprint and the fields its reader
reads in order), `broken` (message types the game read short while recording), `card` (the recorded
player's end-screen line: `value`, `workers`, `income`, `leak_first`, `leak_second`, `wave_unit`,
`legion_icon`, `spell_icon`, and `opening` and `build`: the units of the first and the last wave,
each a list of unit types with their count) and `ranks` (each player's ratings as the loading
screen had them: `slot`, `elo` (the account's exact rating), `rating` (the one its card showed),
`peak_last_season` (which picks the card's border), `show_ranks`; a value the recording did not
learn is null, and a replay then shows nothing for it), and `chain` for a local game (`salt` and
`links`, each wave's link in order, as lowercase hex). A reader ignores keys it does not know.
