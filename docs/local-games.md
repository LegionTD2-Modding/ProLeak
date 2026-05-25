---
icon: material/server
---

# Local games

ProLeak comes with its own game server, which runs inside the game on your computer. A local
game plays the official rules against bots, alone or in teams, with the sandbox, the special
modes and the [game modes](modes.md) plugins add. The official servers never learn of a local
game.

!!! note "Developer mode"

    Local games are part of developer mode for now: set `dev: true` in
    `ProLeak/config/proleak.yml` (see [Settings](settings.md#developer-mode)).

## Starting a game

1. In the main menu, open **Solo & Co-op**.
2. Pick a card after the game's own: **Legion TD 2** plays the game as the official server does;
   each other card is a [game mode](modes.md) from a plugin.
3. The game is prepared, and the loading screen opens with ProLeak's logo.

The `local_*` keys of `ProLeak/config/proleak.yml` set up local games. ProLeak reads the file as
the game starts, so a change applies after a restart. A 2v2 sandbox against bots:

```yaml
dev: true
local_teams: 2v2  # (1)!
local_autopick: mastermind  # (2)!
local_bot_autopick: random  # (3)!
local_sandbox: true  # (4)!
```

1. You in slot 1, three ProLeak bots in the other seats: see [Teams and bots](#teams-and-bots).
2. If you have not picked when 20 seconds of wave 1's build phase remain, you get the
    Mastermind: see [Picking legions](#picking-legions).
3. Each bot plays any legion but the Mastermind.
4. The official sandbox's gold, supply and chat commands: see [Sandbox](#sandbox).

## Teams and bots

```yaml
local_teams: 2v2
```

`local_teams:` seats players on both sides: `2v2` puts you in slot 1 and bots named ProLeak BOT in
slots 2, 5 and 6. Unset, you play alone. A [game mode](modes.md#lanes) seats its own lanes and
ignores it. The lanes pick the map (see [Map and Elo](#map-and-elo)).

Each bot builds toward the wave's recommended value, buys workers, sends mercenaries and heals
its king (see [Game modes](modes.md#lanes)). Waves, leaks, mercenaries and leak gold work as
they do online.

## Playing with friends

The **Multiplayer** tab of the Mods menu shows greyed out ("Coming soon"): playing with friends is
paused. When it returns, friends play a local game together, each on their own computer, with the
host's ProLeak running the game. In developer mode, the Multiplayer tab opens a friends-only Steam
lobby; **Invite** opens the Steam overlay's invite dialog. A friend who accepts joins the lobby, and
their Mods menu opens on its Multiplayer tab. Both tabs follow the lobby as it changes, and the
host's lists each friend as ready once their ProLeak (the same version as the host's) has joined
too.

Then the host plays a mode from Solo & Co-op as usual. Friends take the mode's other player lanes,
then the host team's bot lanes, in the order they joined; a game with fewer such lanes than
friends does not start, and says how many fit. Each friend's game connects when the host's starts.

- Each friend needs the mode's plugin, at the host's version.
- The host's server stays on the host's computer: friends reach it through Steam, never through an
  open port.
- A friend's session ticket stays on their computer. Their ProLeak signs their seat in instead,
  and the host takes only the friends it invited, each in their own seat.
- Each player sees their own team's resources and their own messages, as on the official servers.
- Each player records the game on their own computer, as the host's would be: the plain game, or a
  mode that asks to be recorded, while their recording is on (see [Recording your
  games](replay-your-games.md#recording-your-games)).

A friend who leaves during the game pauses it. Every player still in sees who left; the game goes
on once each of them types `-continue`, and the lane of the friend who left plays on without
anyone building. Waiting is the default: nothing happens until everyone has chosen.

A friend who left comes back with **Rejoin the game** in their Multiplayer tab, to their own seat:
the game as it stands loads, and a game still waiting for them goes on. Only that friend's account
takes the seat back. A friend who closed the game joins the lobby again as their game starts, so
the button is there for them too; **Leave the lobby** forgets it.

## Picking legions

A local game waits for you to pick a legion, like an online one. `local_autopick:` picks for a
player who has not chosen once `local_autopick_seconds:` (20 by default) remain of wave 1's
build phase:

| Value | Picks |
|---|---|
| `random` | any legion but the Mastermind |
| `forsaken` | that legion, by its builder's name |
| `mastermind`, `mastermind:random` | the Mastermind, with a random playstyle |
| `mastermind:greed` | the Mastermind, with that playstyle |
| `random:random` | any legion, the Mastermind included, with a random playstyle |
| `random:chaos` | any legion, with Chaos if the Mastermind comes up |

A playstyle window left open is finished the same way. A value naming no legion or playstyle
keeps the game from starting, with the reason.

`local_bot_autopick:` takes the same values for every bot, as the game is set up. Unset, each
bot is the Mastermind with one of a bot's fourteen playstyles at random.

## Map and Elo

| Key | Meaning |
|---|---|
| `local_map` | The map, as its zip in the game's `Maps` folder is named (`legiontd2` or `legiontd2_2v2`). Unset, the 2v2 map for two lanes a side or fewer and the classic map for three or four. The 2v2 map seats two a side. |
| `local_seasonal` | `true` shows the classic map's seasonal decorations (lights, snowmen, candy canes) as the game does: in a game build that switches them on for the season, with the video option for seasonal decorations on. Unset, local games hide them. |
| `local_game_elo` | The game Elo, 0 to 10000, for the few rules that depend on it (such as the Mastermind draw). Unset, those rules use their default. |

A local game reads the leak gold weights, the sandbox supply cap and the double workers switch
from the map's own rules, so a game update that retunes them plays at once. The log names each
value that differs from the one ProLeak was built with, each value it could not read (that one
keeps ProLeak's), and each value that turns on a rule local games do not play, all on lines
starting `LOCAL rules:`.

## Sandbox

`local_sandbox: true` plays the game as the official sandbox: 10000 gold and mythium, a supply
cap of 100, an hour to build before the first wave, sales at full value and the debug bar. Its
chat commands work as they do there:

| Command | Does |
|---|---|
| `greedisgood` | +10000 gold and mythium, supply cap 100 |
| `-gold N`, `-mythium N`, `-workers N`, `-income N` | sets that value |
| `-supply N` | sets the supply cap, up to 100 |
| `-builder N` | picks the legion of index N, again at any time |
| `-wave N` | sets the wave to N at any time, with an hour on the timer |
| `-mana N` | sets the selected unit's mana to N percent of its most |
| `-nodouble` | turns double workers (from wave 15) on or off |
| `-start` | starts the wave in a second |
| `-clear` | removes the wave's units once all have spawned |
| `-lockwave` | repeats the current wave until used again, with the same gold, mythium and mercenaries each time |

## Shared middle lanes

On the classic map each pair of neighbouring lanes shares a middle below their ends, and a local
game lets every player build there from the start.

- A fighter in the middle closes both partners' lanes, and a fighter in a lane closes the
  middle.
- When a pair builds in the middle, both waves walk down to it, and the pair leaks and clears
  as one.

## Special modes

| Key | Mode |
|---|---|
| `local_special_mode: giga_mercs` | a classic special mode, by its name below |
| `local_arcade_modes: [all_visible, duel]` | the arcade modes, by their names below |
| `local_gold_rush: true` | Gold Rush (any map but the 2v2 one) |
| `local_income_and_chill: true` | Income and Chill |

The mode and any special mode are announced a few seconds after the legion is picked.

??? info "Giga Mercs"

    Each mercenary a player hires merges into the first one of its type still waiting, which
    grows a stack. Each stack counts for the bounty and the send, and makes some mercenaries'
    abilities stronger (the Brute's slow, the Kraken's stun and a few others).

??? info "Gold Rush"

    Mythium gathers at 0.94, each cleared wave pays every player its number squared in gold
    before the income, a king upgrade adds 5 income, and a mercenary adds a quarter of its
    mythium cost (a fifth for the stronger ones, such as the Kraken). The client shows these
    incomes in its tooltips for the length of the game.

??? info "Income and Chill"

    Each wave's spawn sets the send choice back to Auto Income, and the bots send for income all
    game (with Auto Power from wave 21). In a Gold Rush, a player who keeps 20 mythium or more
    with the auto send off at a wave's rewards misses that wave's gold.

## Beyond the game's rules

Two keys change what the game itself does. Both are off unless set.

| Key | Does |
|---|---|
| `local_maphack_shows_king: true` | After `-maphack`, the enemy king stays in view through the build phases. The game hides it during every build phase, maphack or not. |
| `local_show_all_ready: true` | When the last player is ready, the count shows everyone ready before the wave starts. The game leaves the count one player short. |

## Ending a game

- The surrender button (or `-ff` in chat) surrenders once: the team's king falls (before wave 1
  too), the camera turns to it and the game ends lost.
- `-abandon` ends it lost at once.

Either way the end screen follows. When the client leaves a local game it forgets the game's id,
so nothing about the game reaches the official servers; the Last Game line of your profile still
opens its end screen.

Local games can be recorded and watched again like any other: see [Replay your
games](replay-your-games.md).
