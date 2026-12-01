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

Official games are always recorded while the setting is on. A local game is recorded when it
plays the game itself (the **Legion TD 2** card of [local games](local-games.md)), or a mode
whose plugin asks for it (`record=True` in [`modes.mode`](modes.md)); other modes' games are
not.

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

**Move old recordings**, under **Recordings** in `Mods > Advanced`, moves every recording
that can no longer be watched on this game version into `ProLeak/recordings/.old`, after asking.
They leave the list; their files stay in that folder, and moving one back into
`ProLeak/recordings/` lists it again.

**Import**, at the end of the line over the list, brings in a recording someone shared with you: it
asks for the file, as a browser asks which file to upload, and copies it into `ProLeak/recordings/`,
where it lists and plays like your own. A file that is not a ProLeak recording is left out, with the
reason; the same file twice is kept once. For a local game, the import also says whether the file
still matches its [chain](#the-chain-of-a-local-game).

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
| Right click on the wave number | `-timeline` | Shows the timeline over the top bar's row of waves, which it hides; a second right click on the wave number, or a right click on the timeline, hides it again. It shows from the start of a replay unless **Show the timeline at the start** is off. It stays where it is, except while ++ctrl+shift++ is held (the game's own key to move its HUD): then it is outlined as the game's own modules are, and dragging it anywhere but its line moves it, and the waves show again. Hidden and shown again, it is back over the waves. |
| ++q++ | | Adds the legion spell and the power score to the boards and puts their leak totals in place of their resources (see [The watching HUD](#the-watching-hud)); ++q++ again takes them back. |
| | `-numbers` | Shows the gold, healing and damage numbers over the units; `-numbers` again hides them. The choice lasts for the session. |
| | `-autotab` | Turns autotab off in the overview (see [The watching HUD](#the-watching-hud)), or on when **Every lane's fighters in build phases** is off; `-autotab` again turns it back. The choice lasts until the next replay. |
| | `-autoview` | Stops the view switching by itself at each build phase and fight (**View at the start**, **View when a build phase starts** and **View when a fight starts**); `-autoview` again turns it back on and switches to the view the phase playing asks for (none when it keeps the view). The choice lasts until the next replay. |
| | `-cameras` | In [developer mode](settings.md#developer-mode), shows the 4v4 overview's camera tool (see [The overview](#the-overview)) for this game; `-cameras` again hides it. |
| | `-orthographic`, `-perspective` | `-orthographic` makes every camera look straight down on the lanes, without perspective; clicks, box selections and the mouse over units go through that view. `-orthographic` again, or `-perspective`, goes back to the game's view. |
| Timeline | | One line in the game's reroll window frame: the time, then the time above the line at steps that suit the recording's length (unless a wave's icon stands there), a short tick across the line where each build phase and fight starts, under the line each wave's build phase (a shield) and fight (crossed swords), each wave's icon above its build phase, and where the replay is (a yellow knob on the line). With the mouse on the line, a pale cursor follows it where a click would go, and on the third row on the left the timeline reads that point: its time, its wave and phase (`W7 fight`), and how far it is from the replay's point (`+1:20`, `-0:45`). A click on the line or anywhere in its band goes there, and the game's pointing cursor shows while the mouse is on it; a click a few pixels from the start of a phase, or on its icons, goes to the start of that phase. On the left, under the time, a row of controls: arrows to the build phase of the previous and the next wave either side of the wave playing (`W7`), a loop that plays the wave's fight again each time it ends (lit while on; going to another wave ends it; the last fight plays again where the game ends, before its end screen), and a button to the wave's other phase: crossed swords to its fight during its build phase, a shield back to its build phase during its fight. Each sudden death has its own build phase and fight on the line, named as the game's header counts it (wave 22, 23 and on, though it plays wave 21's units); the arrows, the loop and the phase button take it as its own wave. |
| A wave on the top bar | | Goes to the build phase before that wave; from that build phase, to the wave's fight, and from the fight back to its build phase. A spinner shows until the replay is there. |
| **Continue** | `-leave` | Leaves the replay. A recording that runs out before its end screen (a player left, the recording stopped) shows it in the middle of the screen, as the game shows its own at the end of a match, without a victory or defeat; one that reaches its end screen shows the game's own. The playback bar is part of the match's interface: it is gone while the game shows its menu, its end screen or a loading screen, and back as it was with the match. |

Going to another point jumps there, forward or back, without leaving the replay. While the recording
loads, the replay plans a keyframe for the start of each fight and a second into each build phase,
once the build phase's start has settled (the loading screen lasts until they are planned): each
unit there as it was made, last synced and last changed in each of its kinds of state, and the
latest of each kind of game state (the wave, its timer, the scoreboard's sources, sends, ranks and
the rest). A jump goes to the keyframe at or before the point (a point in a build phase's first
second lands at its keyframe): it cuts the game's history back to the start of the game and sends
that keyframe, and what was sent just before it, which carries keyframes past it, goes out again as
recorded, without its effects and sounds. Once the game has read it all, the board is made again
from the game's own state there. A unit that is the same unit before and after the jump (same type
and colour, alive and not hidden on both sides) keeps its model: it moves to its place, and only its
buffs, abilities and flags change. Every other unit is made as the game makes a unit it has just
been sent (its model, its place, whether it is hidden, its buffs), and shown at once without its
fade. `replay_keep_units: false` in [`proleak.yml`](settings.md) makes every unit again instead. A
jump sends the same small state whichever way it goes and however far. From the keyframe, the replay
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
screen cuts to its king corridor, with the king at the bottom (three seconds later when the last of
them leaked); each side cuts on its own. From wave 21 a side cuts only on the results of the fight
under way. The next build phase brings back the wide view. Each cut fades from the picture before it
over 0.4 seconds, as on the game's stream: on the half that changes, or on the whole screen when
both sides change. The motion blur stays off during a cut. Turned on again in a fight (from the
standard view), the overview shows at once the king of each side that has already finished.

The game's stream client knows only the 2v2 map. In a 4v4 game the overview splits the screen in
four the same way: the AB and CD lanes on the left, EF and GH on the right. Each quarter shows its
pair's two lanes, or the middle it builds in when the pair builds together, and cuts to its side's
king once both of its players have finished the wave. A quarter moving to its pair's middle fades
over itself. When both quarters of a side show the king, they become one half. Each quarter looks a
little past the foot of its lanes, toward the king, from three notches of the mouse wheel out, and
the wheel brings all four closer or farther at once. Each quarter sees 80% of its camera's width
(80% of its horizontal angle in perspective, of the width it covers straight down), about the same
middle, stretched across the quarter: the lanes beside its own and the void past the map stay out,
and the camera keeps its place and its height of view. A gap of 4 pixels in the boards' title colour
parts the left quarters from the right ones. The cameras leave it between the quarters, so the top
bar, its phase pictures and everything else the game draws over its cameras covers it. The game's
sounds play half as loud as in the 2v2 overview. A click picks a unit in whichever quarter it is in,
and a box selection picks within the quarter it starts in. A selected unit's range circles show in
every quarter.

**2v2 overview** under **Replay settings** in `Mods > Advanced` can show a 2v2 game with two cameras
instead (`replay_2v2_overview: two_cameras`): the left half shows the left team's two lanes and the
right half the right team's, each framed as a 4v4 quarter frames its pair, cutting to its team's
king in the same way. The mouse wheel and the camera tool turn these two panes as they turn the 4v4
quarters. The change applies at once, in the game being watched.

In [developer mode](settings.md#developer-mode), `-cameras` shows the camera tool for the game
watched: a **Cameras** tab on the left edge of the overview's lane panes (the 4v4 quarters, or the
2v2 panes with two cameras), which opens it. It names the view whose settings it turns: the overview
and the overview looking straight down keep settings of their own, apart for 4v4 and for 2v2. Its
minus and plus buttons turn a setting one step, its outer double ones ten, and the panes follow at
once:

| Setting | Starts at | Turns |
|---|---|---|
| Width | 0.80 | the share of each quarter's width seen, from 0.30 to 2.00 (past 1.00, more than the camera sees) |
| Height | 1.00 | the share of each quarter's height seen, from 0.30 to 2.00 (equal to Width, the picture keeps its own proportions) |
| Lift | 0.00 | moves the picture up (or down) in its quarter, as a share of half its height |
| Distance | 1.00 | multiplies how far each camera stands from its lanes |
| Zoom | 1.19 | the mouse wheel's zoom, which multiplies the distance too, from 0.60 to 1.60; a step is a notch of the wheel (plus: farther), and the row follows the wheel |
| Toward king | 1.00 | how far past the foot of its lanes, toward the king, each quarter looks, in map units |
| Move x, Move y, Move z | 0.00 | moves every camera along the map's width, its height and its length, in map units |
| Pitch, Yaw, Roll | 0 | turns every camera about its own sides (pitch, roll) and the map's up (yaw), in degrees |

Under the settings, Stretch reads how much wider than its own proportions the picture shows, and
**Reset** puts every setting of the view back, the zoom too. Each press writes the view's settings
on one line to ProLeak's log (`cameras: perspective width 0.80 height 1.00 ...`) and keeps both
views' settings in `ProLeak/config/cameras.json`, read again at the next start. Both views share the
zoom, which lasts until the game is closed and stays out of the file.

When the game is decided in the overview, each half shows its side's king with the victory or defeat
banner, and the victory music plays whichever side the recorded player was on. Decided in the
standard view, the game ends as recorded: the recorded player's result, its music, and the camera on
the king that falls. While the overview shows, the camera does not follow the mouse or the keys. The
first time the overview gives the camera back in a game, the standard view looks at the middle of
the map from as high as the zoom goes; after that, leaving the overview puts the camera back where
it was.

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

### The watching HUD

In a game watched as a spectator, in the standard view or the overview, ProLeak's boards replace the
game's scoreboard and power scores (in a replay, from its loading screen on: the game's never
shows). The standard view has one board across the bottom of the screen. In the overview each pane
has its own at its foot, listing the players whose lanes the pane shows, under its own column
titles. In a replay each column is as wide from the start as its widest entry of the whole recording
(the longest name, the largest gold any player reaches), on every board, so a board keeps its place
as the game goes. In a game watched live, a column is as wide as its widest entry so far and never
narrows. Read top to bottom, a board lists the players as their lanes stand from left to right.
Every board shows its text and icons at one size, split screen or not. The name, legion and fighters
columns have no title; each other column title is one short word or the game's icon, with the game's
own words under the mouse. A click on a line takes the camera, in the standard view (never looking
straight down), where the game's camera bookmark for that player points: their fighters fighting in
a fight; in the build phase, the middle of their fighters as their lane shows them, or their lane
without any. The game's block of the team's value and workers (bottom left) hides while a game is
watched. The versus screen of the players' cards at the start shows in the standard view; the
overview leaves it out, with its sound.

A player's line holds, from left to right:

- how they send, then their name in the player's own colour, the icon of their rank at the game's
  start as the loading screen showed it, with their rating under the mouse (unless they hide it),
  then a flame when the player is worth a shutdown bounty, as the game's power scores show it. How
  they send is a green tick when they send for income, a red one when they send for power, the
  save ping's icon when they save, nothing when the game has not said. The server tells a player
  only their own team's choices, so a recording shows them for the recorded player's team;
- their legion's icon; the mouse on it shows every legion spell they have: those they chose, then
  those a special mode gave them (Superhero after waves 6 and 16, Mini & Wumbo's four at the
  start) while one of their towers or fighters carries them. Their fighters on the ground show
  the spells placed on them twice as large meanwhile;
- their latest eight fighters, then how many older ones the line leaves out, the opening ones
  outlined in white; the mouse on them shows, in a box over the board, each fighter of their roll
  with how many stand on their lane (faint with none), each upgrade on the lane right after the
  fighter it comes from, with its own icon as it shows now and its count;
- their gold, mythium, workers (then the workers queued, smaller and grey: `3 +2`), income and
  value, the value coloured as the game colours the recommended value (green near it, yellow a
  little off, red far off);
- their rerolls left out of all they get.

++q++ adds, after the fighters, every legion spell they have (the column titled with the game's
legion spell icon; the mouse on the title shows the spells every player chose from), puts in place
of the resources the net worth, gold gained from leaks, leak and catch values, and total mythium
(titled Total), and adds, last, their power score (the column titled with the game's power score
icon) as the game's power scores show it: the score, then in gold the waves on which they caused a
leak of 40% or more and those on which they leaked 40% or more.

A replay leaves out a column the recording never fills for any player: the legion spell when
nobody chose one, the rerolls unless the recording holds every player's (only a spectator is sent
the others'). A column filled later, such as the spell once chosen, is there from the start, empty
until then and already wide enough. A game watched live shows every column, the rerolls while
every player's are known.

A replay also leaves out the Ready button's line ("Waiting for ...").

The mouse on a line shows, for that player:

- beside the board on the left, drawn as its lines are, the name of the player they send to and
  an arrow, both in that player's colour, then the mercenaries they send and the king upgrades
  they buy for the wave; beside it on the right, the mercenaries the player sending to them sends,
  then an arrow and that player's name, in their colour. Each count stands on its icon's bottom
  right corner in white with a thick black outline, the icon faded while queued. A click on the
  left strip takes the mouse to the line of the player they send to; one on the right strip, to
  the line of the player sending to them;
- their fighters' icons on the ground of their lane, each covering its square, with the icons of
  the legion spells placed on it at its top right corner, each framed in black (while the mouse
  is on the player's legion, twice as large, a quarter of them past the icon's top and right, and
  the fighter and each spell framed black, then white inside); in a replay's build phase, a player
  of the team the recording never saw shows the fighters they set out for the coming wave, from the
  recording's end screen;
- the name card the loading screen showed of them, past the top of their lane, whole and bordered
  in their colour; the cards of the player they send to and of the player sending to them stay
  faint, and every other card goes;
- in the overview, the game's enemy lane glow along the walls of the lane they send to, and the
  crossed swords in their colour over the two flags at its cave, as the game marks the lane a player
  sends to, with the game's crossed swords in white either side of that lane's name card; and white
  chevrons either side of the name card of the player sending to them (on one side only where the
  other would lie over a card shown). The swords and chevrons show whole, whatever their card's
  look. The recorded player's own glow and swords never show in the overview; the standard view
  shows only those, as the recorded player saw them;
- in the overview, the whole map at night, shaded dark blue over the ground and what stands on it,
  but for the player's own lane, the one they send to and the one sending to them, and the name
  cards shown with their swords and chevrons, which lie over the night with the dark ground around
  them. The lane they send to and the one sending to them take a light tint of their players'
  colours, under the red glow; the player's own lane is framed and tinted in their colour, and
  slowly fades down and back up every 2.4 seconds while the mouse stays. Every unit stays visible,
  and the life bars keep their light. A pane showing the player's king in place of their lane
  (their pair has finished the wave) stays out of the night. For a pair building together, their
  lane is the middle they share;
- every wave of the game on the top bar in place of the usual five, a green tick on each wave they
  cleared, the percent in red on each they leaked, and at the top of each wave reached the
  mythium sent to them, all inside the wave's icon.

++tab++ does the same for every player at once, without the lane glow, swords, chevrons and night
(they would mark every lane), with each name card whole and bordered in its player's colour, and
only the mercenaries and king upgrades each player sends beside the board, on the left (no name, no
arrow; a click still takes the mouse to the line of the player they go to). It also lays under each
lane the mercenaries its player sends and the king upgrades they bought for the wave, faded while
queued, and hides the game's bars over each fighter whose icon lies on the ground. A pair building
together counts as one player: one row under the middle they build in holds what both send, and a
row past their name cards holds the mercenaries both receive.

++ctrl++ held shows each fighter on the ground (with ++tab++, autotab or a name under the mouse)
as its types in place of its icon: its attack type over the top-left half and its armor type over
the bottom-right half, split from the top-right corner to the bottom-left. Over each half is how
that type fares against the wave the game's unit tooltip compares it with (the next wave, the one
under way in a fight), as the tooltip reckons it: the attack's bonus or loss of damage against the
wave's armor, and the armor's against the wave's attack. The percent carries a `+` when it helps
the unit and a `-` when it hurts, `0%` when even, with a black halo around it. It and that half of
the icon's frame take their colour from these stops, mixed between the two around a percent:

| Percent | +25 | +20 | +15 | +5 | 0 | -10 | -15 | -20 | -25 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Colour | `#1A9850` | `#3DA66A` | `#69B582` | `#A1C9AA` | `#A0A0A0` | `#D98B82` | `#D66C60` | `#D34C3D` | `#D73027` |

Past +25% or -25% the end colour stays. A unit that deals no damage leaves its attack half and that
half of its frame dark. The mercenaries under the lanes keep their icons.

With ++tab++ on, the mouse on a line still marks that player's lanes and shows their waves on the
top bar, shows their line's sides whole, and shows their name card whole and bordered and only the
two cards tied to theirs, faint. With ++tab++ off and no name under the mouse, every name card
shows faint and plain. In a replay the sends show from the start of the build phase (the recording
learns of the other team's only at the wave's start, and playback shows them early). The mouse on
the top bar's waves also shows every wave.

The top bar keeps its five places to the end of the game: near the last wave the places on the
right stay empty, so the waves never move to the middle. Each sudden death plays wave 21 again and
adds a wave 21 to the bar, whose tooltip names it as the game's header counts it: wave 22, 23 and
on. A replay shows every sudden death of the recording from the start; a game watched live adds
each as it comes. The sudden death playing is the current wave.

In the overview, autotab does what ++tab++ does through each build phase: every lane fades in over
half a second as the build phase starts and fades out as the fight starts. The top bar keeps its
five waves: only ++tab++ or the mouse on a name shows them all. While autotab shows the lanes, the
mouse on a name also marks that player's lanes (glow, swords, chevrons) and their waves. With
autotab on, ++tab++ shows every lane while held; `-autotab` turns autotab off. While autotab shows
the lanes, the fighters' icons show as **Fighter icons in build phases** sets: over the units (as
++tab++ shows them), alone (the units and the effects they carry hidden, only the icons on the
grid), or on the ground under the units.

When a lane leaks, the middle of the lane reads LEAK in red over the percent, over the units and
their life bars, until the fight ends (before the fighters go back to their lanes); a pro leak (17%
or less, as the game's coach calls it) shows the proleak emote over the percent in white instead,
and a lane that kills the whole wave before any of it leaks reads CLEARED in green. A pair building
together gets one mark in the middle they share, once both have finished the wave, with the
average of their two percents. **Lane results
on the ground** under **Replay settings** picks what the mark shows: the result (as above), the
time into the fight it came, and on a clear the share of the lane's fighters still standing (such
as `75%  0:42`, the percent as a leak's is); with nothing ticked there is no mark. A name card lies
on the floor past the top of the lane, under the units, without the flag, as far from the lane as
the sends under its foot; a pair building together shows both cards side by side past the middle
they build in. The guild emblem
the game stands under each lane is hidden while a game is watched, and so is the yellow arrow it
raises over the recorded player's towers that gold can upgrade, the orange arrow a targeted legion
spell raises over each tower its player may pick, and the line the game floats over the flag at a
lane's foot when the mouse rests on it. These marks lie on the map itself: they keep their place and
size as the camera moves or zooms, in every view and every pane of the overview. In a replay both
teams' fighters leave their lanes together as the build phase begins (the recording hides the other
team's a moment earlier, as the fight's end takes them from the recorded player's sight), and
nothing of the recorded player's fog of war shows. A replay also leaves out the teammates' build
cursors (where each aims, with their name over it). In any game watched as a spectator, the pings
players place on the map show without their sound, as on the game's stream (the pings for a leak or
for the king reached keep their sound), no pointers float over the units a selected fighter's
ability would take, and no gold, healing or damage numbers float over the units (in a replay,
`-numbers` shows them). The build grid stays on through the fights. A replay leaves out the recorded
player's trophies (such as reached wave 21) and their own research levels, which the game would add
to their king's upgrade bar on the top bar. The overview also leaves out the game's alarm when a
king is under attack (the colour fringes and corner smoke it lays over the whole screen), which
would cloud its panes. The Hide interface button (the chat icon over the menu buttons) hides the
chat (it empties and takes no message, so it stays out of sight, but its input works and a chat
command's answer still shows in it), its sounds, the game's messages above it, the damage tracker
and wave guide buttons and a replay's speed slider, and brings them back. A replay starts with the
interface hidden unless **Hide the interface at the start** is off; a game watched live hides it
while the overview shows, until the button is first used. From then on it stays as left until the
next replay.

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

### The chain of a local game

A local game's recording holds the server's state at the end of each wave: each player's gold,
mythium, workers, income, value and researches, and each unit's type, owner, life, mana and
position, in a fixed byte layout. The footer holds a chain over it. It starts from 32 random
bytes (the salt), and each wave adds a link: the SHA-256 of the previous link, that wave's state
and every message your client sent since the previous state. A state or a message edited after
the game no longer matches its link, nor any link after it.

Import and DemoInfo check the chain. "Intact" means the file is as it was written; "altered"
names the first wave that no longer matches. Anyone can compute a chain, so it catches damage and
careless edits, and a careful forger can write a new one. A file that lost a message while
recording (its footer counts it as dropped) carries no chain. An official game has none either.
**Share** replaces names inside messages, so a shared copy gets its chain again, on the same salt,
when the original's still held; the copy of an altered file carries none.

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

A wave's state (layout 1) is `u8(1) i32(wave) i32(players)`, then for each player in slot order
`i32(slot) i32(gold) i32(mythium) f32(workers) i32(income) i32(value) i32(researches)` and for
each research in ordinal order of its id `string(id) i32(stacks)`, then `i32(units)` and for each
standing unit in order of its number `i16(unit) string(type) i32(owner) f32(life) f32(mana) f32(x)
f32(z)`. A string is a varint byte count and UTF-8; floats keep their bits.

A link is the SHA-256 of `bytes(previous link, the salt for wave 1) i32(state length) state
i32(messages)` and, for each client record since the previous state in file order, `i32(length)
i64(tick) u8(tag) u16(subject) payload`, where `length` counts the 11 bytes before the payload.