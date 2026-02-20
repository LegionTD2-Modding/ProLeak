# Replay your games

ProLeak can save every game you play, official or local, and play it back later in the game:
as a spectator, or from your own seat with your HUD. A recording is a single file you can keep
and share.

## Recording your games

In the game, Mods > Recordings > **Start recording games**. In `ProLeak/config/proleak.yml`:

```yaml
record: true   # record every game to ProLeak/recordings
```

ProLeak records every game unless **Record games** is off: under **Recordings** in
`Mods > Advanced`, or `record: false` in `ProLeak/config/proleak.yml`. A change applies from the
next game, so a recording always starts at the start of its game.

Each game becomes `ProLeak/recordings/<date>-<time>-<game id>.ltd2demo`. A toast ("Game saved")
says when the file is complete, or why it could not be written.

## Watching a recording

Mods > Recordings lists the newest recordings under Record games, in the style of the game's
match history: the result, the queue, the last wave and the date, then the recorded player's
value, workers, income, leak ratio, build, opening and legion. A recording made before ProLeak
kept that line shows the result, queue, wave and date only. Under each game sit **Watch**,
**Watch as player** and, on the right, **Delete** (which asks first).

The game's own match history (`Profile > Match History`) also gets **Watch** and **Share** buttons
on a line of their own under each game that has a recording.

A long game is read in the background first; it starts once read. Recordings play whether
Record games is on or off. ProLeak plays
the recording through its local server: the game loads as it did then, and the server sends
what it sent then, at the same pace.

- **Watch** shows the game as a spectator, with the spectator's scoreboard and camera, starting
  on the recorded player's lane. What the server sent the recorded player alone (the playstyle and
  roll windows, their buildable squares) is left out. From the end screen, the other team's legion
  and picks show at each wave, and the win chance after each wave shows as a spectator's does.
- **Watch as player** shows it from the recorded player's seat, with that player's HUD.

Each watch runs under its own game id, never the recorded game's, and the client forgets it on
leaving, so watching a recording reports nothing to the official servers.

While it plays, a bar beside the top bar controls it: **Pause** and **Play**, and **Slower** and
**Faster** (0.5x to 8x, the speed between them). Once the recording has run
out, **Quit** shows beside them: a recording that reached the end screen ends on it, and one left
before the game was over says so. Lines typed in chat work too (`-speed 2`, `-pause`, `-resume`,
`-leave`), and Mods > Recordings has the same controls, Leave among them.

### A recording from another game version

A recording plays as it is on the game version that recorded it. On another version,
**Watch** first checks the recording:

- When every message the recording holds reads the same on the running game, or can be
  converted to its format, ProLeak says the recording can be replayed but cannot be assumed to
  match the original game, names the messages it converts, and offers **Watch anyway**.
  Converting keeps each field's bytes, drops fields the game no longer has, and gives a new
  plain field (a number, a flag, a text) its empty value.
- Otherwise it says why the recording cannot be replayed: a message the game no longer has, a
  field whose type changed, a message whose format has branches or loops and changed, a new
  field with no empty value, or a message the game read short when it was recorded.

The client's own logic (sounds, visuals, the HUD) may also differ between versions, which is why
a converted recording is never called the same game. If the game fails to read a message during
playback, playback pauses and Mods > Recordings says which message and when.

A recording holds what the recorded player's game was sent. What the other team built was not
sent during the game, so playback fills it in from the end screen, which lists every player's
fighters, value, workers and income for each wave: at each wave's start the other team's
fighters stand where they stood for that wave. When each was placed during the build phase is
not known. A recording cut short before the end screen has no such list, and the other team's
fighters stay out of view. There is no seeking back yet; leave and watch again to start over.

## What a recording holds

- Every message the game server sent during the game and every message your client sent,
  chat included.
- The game version, the map, the queue, the players' names and account ids, and their legions.
- How the game ended, and your line of the end screen.
- For a local game: the server's state as each wave ended, and the chain over it.

Your login and session ticket are never written.

Recordings hold players' names and account ids: share a file only with people you would
show the game to.

A file whose game or ProLeak stopped while it was written is cut: everything up to its last
complete ten seconds can still be read. A file whose end does not match what it holds (its
index points elsewhere, or data follows its end) is reported the same way, with the reason.

### Reading a recording

[`tools/DemoInfo`](https://github.com/LegionTD2-Modding/ProLeak/tree/main/tools/DemoInfo)
describes a file: its game, how it ended, whether its checksum and its
[chain](#the-chain-of-a-local-game) hold, and its bytes by message.

    dotnet run --project tools/DemoInfo -- recordings/20261014-213005-abc123.ltd2demo

It exits with 0 for a whole file, 1 for a cut or damaged one and 2 for a file it cannot read.
With `--against 26.10a` it also says whether the recording plays on that game version, from the
message formats ProLeak recorded for it.

### The file format

All integers are little endian; a varint is an unsigned LEB128 number and a
signed varint is its zigzag form.

```
file    := magic header chunk* index footer trailer
magic   := "LTD2DEMO" u16(version, 1)
header  := u32(length) JSON
chunk   := 'C' u32(compressed length) u32(length) i64(first tick) deflate(records)
record  := varint(kind) signed-varint(tick - previous tick) body
index   := 'I' varint(count) { i64(first tick) i64(offset of the chunk's 'C') varint(records) }*
footer  := 'F' u32(length) JSON
trailer := i64(offset of 'I') u32(CRC-32 of every byte before the trailer) "LTD2DEND"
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
