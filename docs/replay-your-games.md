---
icon: material/replay
---

# Replay your games

ProLeak can save every game you play, official or local, and play it back later in the game, as
a spectator or from your own seat with your HUD. A recording is one file you can keep and share.

## Recording your games

ProLeak records every game unless you turn off **Record games**, under **Recordings** in
`Mods > Advanced` (or set `record: false` in `ProLeak/config/proleak.yml`). A change applies from
the next game, so a recording always covers a whole game.

While the setting is on, ProLeak records every official game. It records a local game when it
plays the game itself (the **Legion TD 2** card of [local games](local-games.md)), or a mode whose
plugin asks for it (`record=True` in [`modes.mode`](modes.md)). It does not record other modes'
games.

If your connection drops and you rejoin the same game, the recording goes on in the same file.

Each game becomes `ProLeak/recordings/<date>-<time>-<game id>.ltd2demo`. A "Game saved" toast
tells you when the file is complete, or why ProLeak could not write it.

## Watching a recording

`Mods > Recordings` lists your recordings like the game's match history, newest first. Each row
shows the result, the queue, the last wave and the date, then your value, workers, income, leaks,
build and legion. A page holds as many games as fit the screen. Above the list, you can search
(by date, result, queue, official or local, board and game version), change page, filter (won,
lost, official, local or cut short games) and **Import** a file. Each game has three buttons:

:material-eye: **Watch**
:   Shows the game as a spectator. It starts on the recorded player's lane in the first build
    phase, once every player has joined (or 30 seconds before the first fight if some are still
    missing). The intro and the wait before it pass at once. The map stays in daylight throughout.

:material-share-variant: **Share**
:   Saves a copy to send to others: see [Sharing a recording](#sharing-a-recording).

:material-delete: **Delete**
:   Deletes the file, after asking.

**Move old recordings**, under **Recordings** in `Mods > Advanced`, moves every recording that
your game version can no longer play into `ProLeak/recordings/.old`, after asking. They leave the
list, and their files stay in that folder. Move one back into `ProLeak/recordings/` to list it
again.

**Import** brings in a recording someone shared with you. Pick the file as you would to upload it
in a browser. ProLeak copies it into `ProLeak/recordings/`, where it lists and plays like your
own. ProLeak skips a file that is not a ProLeak recording and says why, and keeps only one copy of
the same file. For a local game, the import also says whether the file still matches its
[chain](#the-chain-of-a-local-game).

The game's own match history (`Profile > Match History`) also gets **Watch** and **Share**
buttons, on their own line under each game that has a recording.

During playback, the top bar's pause button pauses and plays, and the speed slider sits right
under it. The keyboard and the top bar's waves control the rest. Each chat command answers in the
chat with what it did and the command that undoes it:

| Control | Chat command | Effect |
|---|---|---|
| Pause button | `-pause`, `-resume` | Stops and starts the replay. |
| Speed slider | `-speed 2` | Sets the speed: normal speed (1) in the middle, 2, 4 and 8 times faster to the right, half, a quarter and an eighth to the left. |
| ++space++ | `-standard`, `-overview` | Steps through the views: the standard view, the [overview](#the-overview), the overview looking straight down (as `-orthographic`), then the standard view again. A replay starts in the view that **View at the start** sets (the overview looking straight down by default). Your choice lasts until the next replay. |
| ++tab++ | | Shows every player's lane while you hold it (see [The watching HUD](#the-watching-hud)). With autotab off, ++tab++ shows them and ++tab++ again hides them. |
| Right click on the wave number | `-timeline` | Shows the timeline over the top bar's row of waves. Right-click the wave number again, or right-click the timeline, to hide it. It shows from the start of a replay unless **Show the timeline at the start** is off. To move it, hold ++ctrl+shift++ (the game's own key to move its HUD). It then gets an outline like the game's own modules, you can drag it anywhere except its line, and the waves show again. Hide it and show it again to put it back over the waves. |
| ++q++ | | Adds the legion spell and the power score to the boards, and shows their leak totals in place of their resources (see [The watching HUD](#the-watching-hud)). ++q++ again takes them back. |
| | `-numbers` | Shows the gold, healing and damage numbers over the units. `-numbers` again hides them. The choice lasts for the session. |
| | `-autotab` | Turns autotab off in the overview (see [The watching HUD](#the-watching-hud)), or on when **Every lane's fighters in build phases** is off. `-autotab` again switches it back. The choice lasts until the next replay. |
| | `-autoview` | Stops the view from switching by itself at each build phase and fight (**View at the start**, **View when a build phase starts** and **View when a fight starts**). `-autoview` again turns the switches back on and moves to the view the current phase asks for (none when that setting keeps the view). The choice lasts until the next replay. |
| | `-cameras` | In [developer mode](settings.md#developer-mode), shows the 4v4 overview's camera tool (see [The overview](#the-overview)) for this game. `-cameras` again hides it. |
| | `-orthographic`, `-perspective` | `-orthographic` makes every camera look straight down on the lanes, without perspective. Clicks, box selections and the mouse over units work in that view. `-orthographic` again, or `-perspective`, goes back to the game's view. |
| Timeline | | One line in the game's reroll window frame, with the current time on the left. Above the line: the time at steps that suit the recording's length (unless a wave's icon stands there), and each wave's icon over its build phase. On the line: a short tick where each build phase and fight starts, and a yellow knob where the replay is. Under the line: each wave's build phase (a shield) and fight (crossed swords). With the mouse on the line, a pale cursor shows where a click would go, and the third row on the left reads that point: its time, its wave and phase (`W7 fight`), and how far it is from the replay (`+1:20`, `-0:45`). Click the line, or anywhere in its band, to go there. The game's pointing cursor shows while the mouse is on it. A click a few pixels from the start of a phase, or on its icons, goes to the start of that phase. Under the time on the left is a row of controls: arrows to the build phase of the previous and next wave (with the wave playing, `W7`, between them), a loop that plays the wave's fight again each time it ends, and a button to the wave's other phase (crossed swords to its fight during its build phase, a shield back to its build phase during its fight). The loop is lit while on, and going to another wave ends it. On the last wave, the fight plays again where the game ends, before its end screen. Each sudden death has its own build phase and fight on the line, named as the game's header counts it (wave 22, 23 and so on, though it plays wave 21's units). The arrows, the loop and the phase button treat it as its own wave. |
| A wave on the top bar | | Goes to the build phase before that wave. From that build phase, it goes to the wave's fight, and from the fight back to its build phase. A spinner shows until the replay gets there. |
| **Continue** | `-leave` | Leaves the replay. When a recording runs out before its end screen (a player left, the recording stopped), the replay shows an end screen of its own in the middle of the screen, as the game does at the end of a match, without a victory or defeat. A recording that reaches its end screen shows the game's own. The playback bar is part of the match's interface. It goes away while the game shows its menu, its end screen or a loading screen, and comes back with the match. |

Going to another point jumps there, forward or back, without leaving the replay. While the
recording loads, the replay prepares a starting point (a keyframe) at the start of each fight and
one second into each build phase. The loading screen lasts until they are ready. A jump goes to
the keyframe at or before the point you asked for, then plays on to that point at 8x, without
sound. A jump takes the same time whichever way it goes and however far. Afterwards, the speed
slider shows the speed the replay goes on at.

A unit that is the same before and after the jump (same type and colour, alive and not hidden on
both sides) keeps its model. It moves to its new place, and only its buffs, abilities and flags
change. Every other unit appears at once, without its fade. `replay_keep_units: false` in
[`proleak.yml`](settings.md) makes every unit again instead.

**Catching up after a jump**, under **Replay settings** in `Mods > Advanced`, can slow the 8x
catch-up while the game's frames run long (a crowded fight). Smooth, Balanced and Fast halve the
speed while frames are long and double it again while they are short, between 1x and 8x, so the
screen stays smooth. Normal does not speed up at all. See [`replay_catch_up`](settings.md).

While a jump loads, the game plays no sound in the world, and its loading spinner shows over a
slightly darkened screen. The replay then sorts the towers on the scoreboard (and the fighter icons
++tab++ lays on the lanes) again from the units standing there. Until the replay is at the point and
its towers have settled, it takes no other control: pause, play, speed, the timeline and the waves
on the top bar all wait. If the game reads nothing for three seconds, the replay stops waiting and
goes on (the log says so).

For a recording made on an older game version, going forward plays every record in between at
once, and going back starts the recording again from the loading screen. Once a **Continue** button
shows (the game's end screen, or the replay's own where the recording stops), the replay goes
nowhere else: only Continue is left. A paused replay plays on past its keyframe for at least one
second, so the game applies what it receives as its clock passes, then pauses again. A playing
replay plays on at the same speed. While a replay is paused, and while a jump loads, the game's
motion blur stays off.

### The overview

The overview is the view of the game's own stream client. In a 2v2 game, one camera shows all four
lanes from high above. Once every player of a side has finished the wave, that side's half of the
screen cuts to its king corridor, with the king at the bottom (three seconds later when the last of
them leaked). Each side cuts on its own. From wave 21, a side cuts only on the results of the
current fight. The next build phase brings back the wide view. Each cut fades over 0.4 seconds, as
on the game's stream, on the half that changes (or the whole screen when both sides change). The
motion blur stays off during a cut. If you turn the overview on during a fight (from the standard
view), it shows at once the king of each side that has already finished.

The game's stream client knows only the 2v2 map. In a 4v4 game, the overview splits the screen in
four the same way: the AB and CD lanes on the left, EF and GH on the right. Each quarter shows its
pair's two lanes, or the middle it builds in when the pair builds together. It cuts to its side's
king once both of its players have finished the wave. A quarter moving to its pair's middle fades
over itself. When both quarters of a side show the king, they become one half.

Each quarter looks a little past the foot of its lanes, toward the king, from three notches of the
mouse wheel out. The wheel moves all four closer or farther at once. Each quarter shows 80% of its
camera's width, stretched across the quarter, so the lanes beside its own and the void past the
map stay out. A gap of 4 pixels in the boards' title colour separates the left quarters from the
right ones, under the top bar and the rest of the game's HUD. The game's sounds play half as loud
as in the 2v2 overview. A click picks a unit in whichever quarter it is in, and a box selection
picks within the quarter it starts in. A selected unit's range circles show in every quarter.

**2v2 overview**, under **Replay settings** in `Mods > Advanced`, can show a 2v2 game with two
cameras instead (`replay_2v2_overview: two_cameras`). The left half shows the left team's two
lanes and the right half the right team's. Each half is framed like a 4v4 quarter and cuts to its
team's king the same way. The mouse wheel and the camera tool work on these two panes as on the
4v4 quarters. The change applies at once, in the game you are watching.

In [developer mode](settings.md#developer-mode), `-cameras` shows the camera tool for the game you
are watching: a **Cameras** tab on the left edge of the overview's lane panes (the 4v4 quarters, or
the 2v2 panes with two cameras). The tool names the view it changes. The overview and the overview
looking straight down each keep their own settings, separately for 4v4 and 2v2. The minus and plus
buttons change a setting by one step, the outer double buttons by ten, and the panes follow at
once:

| Setting | Starts at | Changes |
|---|---|---|
| Width | 0.80 | the share of each quarter's width shown, from 0.30 to 2.00 (past 1.00, more than the camera sees) |
| Height | 1.00 | the share of each quarter's height shown, from 0.30 to 2.00 (equal to Width, the picture keeps its own proportions) |
| Lift | 0.00 | moves the picture up (or down) in its quarter, as a share of half its height |
| Distance | 1.00 | multiplies how far each camera stands from its lanes |
| Zoom | 1.19 | the mouse wheel's zoom, which multiplies the distance too, from 0.60 to 1.60. A step is a notch of the wheel (plus: farther), and the row follows the wheel |
| Toward king | 1.00 | how far past the foot of its lanes, toward the king, each quarter looks, in map units |
| Move x, Move y, Move z | 0.00 | moves every camera along the map's width, its height and its length, in map units |
| Pitch, Yaw, Roll | 0 | turns every camera about its own sides (pitch, roll) and the map's up (yaw), in degrees |

Under the settings, Stretch shows how much wider than its own proportions the picture is.
**Reset** puts every setting of the view back, the zoom too. Each press writes the view's settings
on one line to ProLeak's log (`cameras: perspective width 0.80 height 1.00 ...`) and saves both
views' settings in `ProLeak/config/cameras.json`, which ProLeak reads again at the next start.
Both views share the zoom, which lasts until you close the game and stays out of the file.

When the game ends in the overview, each half shows its side's king with the victory or defeat
banner, and the victory music plays whichever side the recorded player was on. When it ends in the
standard view, the game ends as recorded: the recorded player's result, its music, and the camera
on the king that falls. While the overview shows, the camera does not follow the mouse or the
keys. The first time you leave the overview in a game, the standard view looks at the middle of
the map from as high as the zoom goes. After that, leaving the overview puts the camera back where
it was.

While the overview shows, the players' emotes float over the map as on the game's stream, each in
the pane nearest to it. The minimap and the one-team scoreboard go away. The sends a lane
receives, with their mythium, float over its cave on the lane's side (the game's stream view puts
them under the lane). They show larger than in the standard view, where they are already larger
than the game draws them. Each kind of mercenary or king upgrade shows once, with how many over its
bottom right corner, in white with a thick black outline (**Group the sends over each cave** under
**Special settings** in `Mods > Advanced`, for every game). Sounds from the map carry twice as far
and play at 70% of their volume, as on the game's stream, since the camera stands higher. The game
hides its whole HUD in its stream view, but ProLeak keeps the rest of it for the playback bar and
the boards. The overview works in any game you watch as a spectator, and a plugin can switch to it
with [`camera.overview`](api/camera.md#overview).

### The watching HUD

When you watch a game as a spectator, in the standard view or the overview, ProLeak's boards
replace the game's scoreboard and power scores. In a replay, they show from the loading screen on,
and the game's own never show. The standard view has one board across the bottom of the screen. In
the overview, each pane has its own board at its foot, with its own column titles, for the players
whose lanes the pane shows.

In a replay, each column is as wide from the start as its widest entry in the whole recording (the
longest name, the largest gold any player reaches), on every board. A board then keeps its place
as the game goes on. In a game watched live, a column is as wide as its widest entry so far and
never narrows. From top to bottom, a board lists the players in the order of their lanes from left
to right. Every board shows its text and icons at the same size, split screen or not. The name,
legion and fighters columns have no title. Each other column has one short word or the game's icon
as its title, with the game's own words under the mouse.

Click a line to move the camera, in the standard view (never looking straight down), to where the
game's camera bookmark for that player points. In a fight, that is their fighters. In the build
phase, it is the middle of their fighters as their lane shows them, or their lane if they have
none. The game's block of the team's value and workers (bottom left) hides while you watch a game.
The versus screen with the players' cards at the start shows in the standard view. The overview
leaves it out, with its sound.

A player's line holds, from left to right:

- How they send, then their name in their own colour, the icon of their rank at the game's start
  (as the loading screen showed it, with their rating under the mouse unless they hide it), then a
  flame when they are worth a shutdown bounty, as the game's power scores show it. A green tick
  means they send for income, a red one that they send for power, and the save ping's icon that
  they save. Nothing shows when the game has not said. The server tells a player only their own
  team's choices, so a recording shows them for the recorded player's team only.
- Their legion's icon. With the mouse on it, it lists every legion spell they have: those they
  chose, then those a special mode gave them (Superhero after waves 6 and 16, Mini & Wumbo's four
  at the start) while one of their towers or fighters carries them. Meanwhile, their fighters on
  the ground show the spells placed on them twice as large.
- Their latest eight fighters, then how many older ones the line leaves out. The opening fighters
  have a white outline. With the mouse on them, a box over the board shows each fighter of their
  roll with how many stand on their lane (faint when none do). Each upgrade on the lane comes right
  after the fighter it comes from, with its own icon and count.
- Their gold, mythium, workers (then the queued workers, smaller and grey: `3 +2`), income and
  value. The value takes the colours the game gives the recommended value: green near it, yellow a
  little off, red far off.
- Their rerolls left, out of all they get.

++q++ adds, after the fighters, every legion spell they have, in a column titled with the game's
legion spell icon (the mouse on the title shows the spells every player chose from). It shows the
net worth, the gold gained from leaks, the leak and catch values and the total mythium (titled
Total) in place of the resources. Last, it adds their power score, in a column titled with the
game's power score icon, as the game's power scores show it: the score, then in gold the waves on
which they caused a leak of 40% or more and those on which they leaked 40% or more.

A replay leaves out a column the recording never fills for any player: the legion spell when
nobody chose one, and the rerolls unless the recording holds every player's (only a spectator gets
the others'). A column filled later, such as the spell once chosen, is there from the start, empty
until then and already wide enough. A game watched live shows every column, with the rerolls while
every player's are known. A replay also leaves out the Ready button's line ("Waiting for ...").

With the mouse on a line, you see for that player:

- Their sends, beside the board. On the left: the name of the player they send to and an arrow, in
  that player's colour, then the mercenaries they send and the king upgrades they buy for the wave.
  On the right: the mercenaries sent to them, then an arrow and the sender's name, in the sender's
  colour. Each count sits on its icon's bottom right corner, in white with a thick black outline,
  and a queued icon is faded. Click the left strip to move the mouse to the line of the player they
  send to, or the right strip to the line of the player who sends to them.
- Their fighters' icons on the ground of their lane, each covering its square. The icons of the
  legion spells placed on a fighter sit at its top right corner, framed in black. While the mouse
  is on the player's legion, these show twice as large, and the fighter and each spell get a black
  then white frame. In a replay's build phase, a player of the team the recording never saw shows
  the fighters they set out for the coming wave, taken from the recording's end screen.
- Their name card from the loading screen, past the top of their lane, whole and bordered in their
  colour. The cards of the player they send to and of the player who sends to them stay faint, and
  every other card goes away.
- In the overview, the game's red enemy lane glow along the walls of the lane they send to, and
  crossed swords in their colour over the two flags at its cave, as the game marks the lane a
  player sends to. The game's white crossed swords show on either side of that lane's name card,
  and white chevrons on either side of the card of the player who sends to them (on one side only
  where the other would cover a card). The swords and chevrons always show whole. The overview
  never shows the recorded player's own glow and swords. The standard view shows only those, as
  the recorded player saw them.
- In the overview, the whole map at night, shaded dark blue, except the player's own lane, the one
  they send to and the one that sends to them. The name cards that show, with their swords and
  chevrons, lie over the night. The lane they send to and the one that sends to them take a light
  tint of their players' colours, under the red glow. The player's own lane is framed and tinted in
  their colour, and fades slowly down and back up every 2.4 seconds while the mouse stays. Every
  unit stays visible, and the life bars keep their light. A pane that shows the player's king in
  place of their lane (their pair has finished the wave) stays out of the night. For a pair
  building together, their lane is the middle they share.
- Every wave of the game on the top bar, instead of the usual five. Each wave they cleared has a
  green tick, and each wave they leaked shows the percent in red. At the top of each wave reached,
  the wave's icon shows the mythium sent to them.

++tab++ does the same for every player at once, except the lane glow, swords, chevrons and night
(they would mark every lane). Every name card shows whole and bordered in its player's colour.
Beside the board, only the left strip shows, with the mercenaries and king upgrades each player
sends (no name, no arrow). A click on it still moves the mouse to the line of the player they go
to. ++tab++ also lays under each lane the mercenaries its player sends and the king upgrades they
bought for the wave (faded while queued), and hides the game's bars over each fighter whose icon
lies on the ground. A pair building together counts as one player. One row under the middle they
build in holds what both send, and a row past their name cards holds the mercenaries both receive.

Hold ++ctrl++ to show each fighter on the ground (with ++tab++, autotab or a name under the mouse)
as its attack and armor types instead of its icon. The attack type fills the top-left half and the
armor type the bottom-right half, split from the top-right corner to the bottom-left. Each half
shows how that type fares against the wave the game's unit tooltip compares it with (the next wave,
or the current one in a fight), as the tooltip works it out. For the attack, that is its bonus or
loss of damage against the wave's armor. For the armor, it is its bonus or loss against the wave's
attack. The percent has a `+` when it helps the unit, a `-` when it hurts and `0%` when even, with a
black halo. The percent and that half of the icon's frame take their colour from these stops,
blended between the two nearest:

| Percent | +25 | +20 | +15 | +5 | 0 | -10 | -15 | -20 | -25 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Colour | `#1A9850` | `#3DA66A` | `#69B582` | `#A1C9AA` | `#A0A0A0` | `#D98B82` | `#D66C60` | `#D34C3D` | `#D73027` |

Past +25% or -25%, the end colour stays. A unit that deals no damage leaves its attack half and that
half of its frame dark. The mercenaries under the lanes keep their icons.

With ++tab++ on, the mouse on a line still marks that player's lanes, shows their waves on the top
bar and shows their line's strips whole. Their name card shows whole and bordered, and only the two
cards tied to theirs show, faint. With ++tab++ off and no name under the mouse, every name card
shows faint and plain. In a replay, the sends show from the start of the build phase (the recording
learns of the other team's sends only at the wave's start, and playback shows them early). The
mouse on the top bar's waves also shows every wave.

The top bar keeps its five places to the end of the game. Near the last wave, the places on the
right stay empty, so the waves never move to the middle. Each sudden death plays wave 21 again and
adds a wave 21 to the bar. Its tooltip names it as the game's header counts it: wave 22, 23 and so
on. A replay shows every sudden death of the recording from the start, and a game watched live adds
each one as it comes. The sudden death playing is the current wave.

In the overview, autotab does what ++tab++ does, through each build phase. Every lane fades in over
half a second as the build phase starts and fades out as the fight starts. The top bar keeps its
five waves, and only ++tab++ or the mouse on a name shows them all. While autotab shows the lanes,
the mouse on a name also marks that player's lanes (glow, swords, chevrons) and their waves. With
autotab on, ++tab++ shows every lane while you hold it, and `-autotab` turns autotab off. While
autotab shows the lanes, **Fighter icons in build phases** decides how the fighters' icons show:
over the units (as ++tab++ shows them), alone (the units and their effects hidden, only the icons
on the grid), or on the ground under the units.

When a lane leaks, the middle of the lane reads LEAK in red over the percent, above the units and
their life bars, until the fight ends (before the fighters go back to their lanes). A pro leak (17%
or less, as the game's coach calls it) shows the proleak emote over the percent, in white. A lane
that kills the whole wave before any of it leaks reads CLEARED in green. A pair building together
gets one mark in the middle they share, once both have finished the wave, with the average of their
two percents. **Lane results on the ground** under **Replay settings** picks what the mark shows:
the result (as above), how far into the fight it came, and on a clear the share of the lane's
fighters still standing (such as `75%  0:42`, the percent shown as a leak's is). With nothing
ticked, there is no mark.

A name card lies on the floor past the top of the lane, under the units and without the flag, as
far from the lane as the sends under it. A pair building together shows both cards side by side
past the middle they build in. These marks lie on the map itself, so they keep their place and size
as the camera moves or zooms, in every view and every pane of the overview.

While you watch a game, ProLeak hides several of the game's marks:

- the guild emblem under each lane
- the yellow arrow over the recorded player's towers that gold can upgrade
- the orange arrow a targeted legion spell raises over each tower its player may pick
- the line the game floats over the flag at a lane's foot when the mouse rests on it

In a replay, both teams' fighters leave their lanes together as the build phase begins (the
recording hides the other team's a moment earlier, as the fight's end takes them out of the
recorded player's sight). Nothing of the recorded player's fog of war shows. A replay also leaves
out the teammates' build cursors (where each one aims, with their name over it).

In any game you watch as a spectator, the pings players place on the map show without their sound,
as on the game's stream. The pings for a leak or for a king reached keep their sound. No pointers
float over the units a selected fighter's ability would target, and no gold, healing or damage
numbers float over the units (in a replay, `-numbers` shows them). The build grid stays on through
the fights. A replay leaves out the recorded player's trophies (such as reaching wave 21) and their
own research levels, which the game would add to their king's upgrade bar on the top bar. The
overview also leaves out the game's alarm when a king is under attack (the colour fringes and
corner smoke over the whole screen), which would cloud its panes.

The Hide interface button (the chat icon over the menu buttons) hides and brings back the chat, its
sounds, the game's messages above it, the damage tracker and wave guide buttons, and a replay's
speed slider. A hidden chat empties and takes no message, so it stays out of sight. Its input still
works, and a chat command's answer still shows in it. A replay starts with the interface hidden
unless **Hide the interface at the start** is off. A game watched live hides it while the overview
shows, until you first use the button. From then on, it stays as you left it until the next
replay.

!!! info

    ProLeak plays a recording through its own local server, so watching one reports nothing to
    the official servers. The players' names and avatars come from the recording itself.

### The whole board

During the game, the server sent you the other team's fighters, mercenaries and king upgrades only
when each wave started. Playback shows the other team's towers from the start of each build phase,
where and as what they fight that wave, along with the wave's mercenaries and king upgrades. Like
your own towers, each one hides while its fighter fights and shows again at the next build phase. A
tower sold before the next wave disappears from it.

The scoreboard also gets what only a spectator receives:

- Every player's opening, from their fighters of the first wave (wave 3 in Mini & Wumbo).
- Every player's fighters of the whole game, from the first build phase. Each fighter shows as it
  was placed, so an upgrade shows as the fighter it came from. A player who joins late or has not
  yet picked their legion shows them too.
- The other team's value, workers, income, gold and mythium as they stood when each wave started,
  from the start of that wave's build phase, and their total mythium (kept, sent and spent on king
  upgrades). These come from the end screen, so a recording cut short before it does not have them.
- The other team's leak gold (lost to leaks, gained from leaks, leaks covered) as it stood after
  each wave. ProLeak works it out with the game's rules from the end screen's list of every lane's
  leaks and catches. Lost and covered are exact. Each player's gain can be a few percent off,
  because the end screen does not keep a mercenary's stacks or shutdown bounties. The team's gain
  adds up to what the recording says.

### What playback cannot show

A recording holds what the server sent you during the game. It does not hold:

- **When the other team built.** Their towers show whole from the start of the build phase,
  because the recording only learns of them when the wave starts.
- **The other team's gold and mythium between two waves.** The end screen keeps them once per
  wave, as the wave started. The scoreboard shows those values until the next build phase.
- **Rerolls left**, which only a spectator receives.
- **What was sent to you alone**, such as your Mastermind roll windows.

### A recording from another game version

A recording plays as it is on the game version that recorded it. On another version, **Watch**
checks the recording first:

- When ProLeak can read or convert every message, it offers **Watch anyway**. The game itself may
  behave differently on the new version, so the replay may not match the original game.
- Otherwise, it says why the recording cannot play.

## What a recording holds

- Every message the game server sent during the game and every message your client sent, chat
  included.
- The game version, the map, the queue, the players' names and account ids, and their legions.
- How the game ended, and your line of the end screen.
- For a local game: the server's state as each wave ended, and the chain over it.

ProLeak never writes your login or session ticket.

A file cut short (the game crashed or closed while recording) plays up to its last ten complete
seconds.

### The chain of a local game

A local game's recording holds the server's state at the end of each wave: each player's gold,
mythium, workers, income, value and researches, and each unit's type, owner, life, mana and
position, in a fixed byte layout. The footer holds a chain over it. The chain starts from 32 random
bytes (the salt), and each wave adds a link: the SHA-256 of the previous link, that wave's state
and every message your client sent since the previous state. A state or a message edited after the
game no longer matches its link, or any link after it.

Import and DemoInfo check the chain. "Intact" means the file is as it was written. "Altered" names
the first wave that no longer matches. A file that lost a message while recording (its footer
counts it as dropped) has no chain, and neither does an official game. **Share** replaces names
inside messages, so a shared copy gets a new chain on the same salt when the original's chain
holds. The copy of an altered file has no chain.

## Sharing a recording

A recording keeps every name and account id. **Share**, in `Mods > Recordings` or in the game's
match history, asks where to save a copy, as a browser asks where to save a download. A card tells
you when the copy is written. The copy plays like the original, with each player's avatar.

You choose what the copy keeps in `Mods > Advanced`, under **Recordings**. **Shared copies keep the
names of** and **Shared copies keep the account ids of** each take any of You, Your teammates and
Your opponents. By default, every account id goes and only your own name stays. Each name that goes
becomes `Player` and its slot, such as `Player 5`, in every message and text of the game, the end
screen and the announcements included. Each account id that goes becomes a stand-in for its slot.

!!! warning "What the copy still holds"

    A name a player typed into the chat in another form, such as a nickname, stays as typed. The
    card says how many messages still name a player inside a text ProLeak could not rewrite.

## For tool authors

### Reading a recording

[`tools/DemoInfo`](https://github.com/LegionTD2-Modding/ProLeak/tree/main/tools/DemoInfo)
describes a file: its game, how it ended, whether its checksum and its
[chain](#the-chain-of-a-local-game) hold, and its bytes by message.

```bash
dotnet run --project tools/DemoInfo -- \
    recordings/20261014-213005-abc123.ltd2demo
```

It exits with 0 for a whole file, 1 for a cut or damaged one and 2 for a file it cannot read. With
`--against 26.10a`, it also says whether the recording plays on that game version, from the message
formats ProLeak recorded for it.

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

A record's tick is the client's estimate of the server clock in milliseconds. The first record of
a chunk counts from the chunk's first tick. A chunk ends after ten seconds of game or 256 KiB of
records.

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
- `mode` and `mode_version` (the game mode a local game played, as `plugin:name`, and that
  plugin's version, empty otherwise)

The footer's keys are:

- `result`, `waves`, `records`, `dropped`
- `messages`: each message type the recording holds, by full name, with its format (tag, subject,
  fingerprint and the fields its reader reads in order)
- `broken`: message types the game read short while recording
- `card`: the recorded player's end-screen line (`value`, `workers`, `income`, `leak_first`,
  `leak_second`, `wave_unit`, `legion_icon`, `spell_icon`, and `opening` and `build`, the units of
  the first and the last wave, each a list of unit types with their count)
- `ranks`: each player's ratings as the loading screen had them (`slot`, `elo` for the account's
  exact rating, `rating` for the one its card showed, `peak_last_season`, which picks the card's
  border, and `show_ranks`). A value the recording did not learn is null, and a replay then shows
  nothing for it.
- `chain` for a local game: `salt` and `links` (each wave's link in order, as lowercase hex)

A reader ignores keys it does not know.

A wave's state (layout 1) is `u8(1) i32(wave) i32(players)`, then for each player in slot order
`i32(slot) i32(gold) i32(mythium) f32(workers) i32(income) i32(value) i32(researches)` and for each
research in ordinal order of its id `string(id) i32(stacks)`, then `i32(units)` and for each
standing unit in order of its number `i16(unit) string(type) i32(owner) f32(life) f32(mana) f32(x)
f32(z)`. A string is a varint byte count and UTF-8. Floats keep their bits.

A link is the SHA-256 of `bytes(previous link, the salt for wave 1) i32(state length) state
i32(messages)` and, for each client record since the previous state in file order, `i32(length)
i64(tick) u8(tag) u16(subject) payload`, where `length` counts the 11 bytes before the payload.
