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
2. Pick a card after the game's own: **ProLeak Local** plays the game as the official server does;
   each other card is a [game mode](modes.md) from a plugin.
3. The ProLeak Local card opens its setup window. Pick the players (**Solo**, **1v1**, **2v2** or
   **4v4**, see [Teams and bots](#teams-and-bots)), turn **Cheats** on for the [sandbox](#sandbox),
   and turn **Game modes** on to pick a [special mode, arcade modes](#special-modes), Gold Rush or
   Income and Chill. The "?" beside each row describes it. Press **Play**.
4. The game is prepared, and the loading screen opens with ProLeak's logo.

The setup window writes its choice to the `local_teams`, `local_sandbox`, `local_special_mode`,
`local_arcade_modes`, `local_gold_rush` and `local_income_and_chill` keys of
`ProLeak/config/proleak.yml`, and opens on it the next time. The other `local_*` keys of that file
set up the rest. ProLeak reads the file as the game starts, so a change made there applies after a
restart. A 2v2 sandbox against bots:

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

`local_teams:` seats players on both sides, `1v1` to `4v4`: `2v2` puts you in slot 1 and bots named
ProLeak BOT in slots 2, 5 and 6, and `1v1` puts one bot in slot 5. Unset, you play alone. A
[game mode](modes.md#lanes) seats its own lanes and ignores it. The lanes pick the map (see
[Map and Elo](#map-and-elo)).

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
cap of 100, an hour to build before the first wave, sales at full value (until the player picks
the Mastermind) and the debug bar. Its chat commands work as they do there:

| Command | Does |
|---|---|
| `greedisgood` | +10000 gold and mythium, supply cap 100 |
| `-gold N`, `-mythium N`, `-workers N`, `-income N` | sets that value |
| `-supply N` | sets the supply cap, up to 100 |
| `-builder N` | picks the legion of index N, again at any time |
| `-wave N` | sets the wave to N at any time, with an hour on the timer |
| `-mana N` | sets the selected unit's mana to N percent of its most |
| `-nodouble` | turns double workers (from wave 15) on or off |
| `-start` | starts the wave in a second; past wave 1 each player first gets the mythium their workers would have gathered in the build time skipped |
| `-clear` | removes the wave's units once all have spawned |
| `-lockwave` | repeats the current wave until used again, with the same gold, mythium and mercenaries each time |
| `-sethp N`, `-setdamage N` | sets the selected unit's max life and life, or its base damage, to N |
| `-setaspd X` | sets the selected unit's attack rate multiplier to X |
| `-stacks N` | sets the selected fighter's stacks: a Hydra's, Sakura's or Nekomata's buffs, a Kingpin's mana, a Mud Man's or Golem's harden (1 active, -1 recovering) |
| `-playback X` | sets the game's speed to X (0 stands it still, up to 100); a battle still speeds up in steps to its own rate |
| `-blitz` | turns Blitz on from the next wave's start or end (wave 1 included) |
| `-eg` | offers the Extra Gold choice again |
| `-bigbattle` | each player builds the same 36 fighters, with 99999 gold |
| `-mob` | twenty crabs of the west waves appear at random by the player's king |
| `-disablecoop N` | ends coop mode for the rest of the game (see [Recommended value](game-logic.md#recommended-value)) |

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
| `local_gold_rush: true` | Gold Rush, on either map |
| `local_income_and_chill: true` | Income and Chill |

Income and Chill and any special mode are announced a few seconds after the legion is picked;
each arcade mode shows its banner as the game starts. A [game mode](modes.md#official-modes)
sets the same modes from its `setup`.

| Special mode | |
|---|---|
| `super_fiesta` | Super Fiesta: a Fiesta player who leaks also gives each teammate half the Fiesta gold |
| `ordered_chaos` | Ordered Chaos: the Chaos playstyle (or Chaos mode) gives 6 income, and every Chaos player gets the same roll each wave |
| `double_lock_in` | Double Lock-In: a Lock-In locks in two fighters, and every bot plays Lock-In with two at random |
| `lizard_invasion` | Lizard Invasion: after the rewards of waves 4, 9, 14 and 19 each player's barracks hires a free Lizard for the next wave, so every player is attacked by an extra Lizard on waves 5, 10, 15 and 20 (the game gives no count; its text names one Lizard) |
| `blitz` | Blitz: from the end of wave 1 the game plays faster, build phases and battles alike, at the rates official Blitz games played. A battle starts at 1.8 on waves 1 to 3 and loses 0.1 every three waves to 1.4 on waves 13 to 15; waves 16 to 20 start at 1.2 and wave 21 at 0.9, each rising to 1.3. A build phase plays at 1.6 after waves 1 to 4, 1.5 after waves 5 to 8, 1.4 after 9 to 11, 1.3 after 12 to 14, 1.2 after 15 and 16, 1.1 after 17 and 18, and 1 from wave 19 on. Both maps play these rates |
| `dual_build_duel` | Dual Build Duel (classic map): every player starts in the middle with the lane closed, and the lane stays closed; bots build in the middle too, around their partner's towers |
| `giga_mercs` | Giga Mercs (below) |
| `leak_2_win` | Leak 2 Win: kings have twice their life; a player's leak heals their king by a fifth of its missing life, a clear takes a tenth of its life |
| `superhero` | Superhero: two legion spells drawn at the start come to every player's towers a second after the rewards of waves 6 and 16 |
| `mini_and_wumbo` | Mini and Wumbo: the game starts on wave 3 with 45 s to build, six fighters worth 251 to 300 gold, the Guardian Angel, Sorcerer, Wumbo and Pulverizer spells on the towers (putting one on a tower takes the others away; a bot puts one at random), 300 gold, 15 income and 5 workers; once wave 3 has spawned every player picks the Mastermind |
| `tower_defense` | Tower Defense: every player picks the Mastermind; fighters stand still with 5 more range and cast range, wave units and mercenaries fight in melee, and every wave unit's bounty goes to its lane's player |
| `pve` | PvE: the barracks and king upgrades stay closed; each player's mythium becomes a quarter of it in income before the rewards, and each team's gathered mythium is sent for it (mercenaries and king upgrades) on waves drawn at random; the whole map is in view |
| `vanilla` | Vanilla: its notice only |

| Arcade mode | |
|---|---|
| `x2` | X2: twice each wave's units (bosses too), kings with half again their life and damage, each wave's recommended value doubled, and the kings hasted from wave 5's rewards to wave 9's |
| `duel` | Duel: its banner only (the lanes are those of the game's teams) |
| `chaos` | Chaos: every player gets the Chaos builder, 3 income and a new roll of one fighter a tier as each wave finishes spawning; legions cannot be picked |
| `hybrid` | Hybrid (without Chaos and No T1s): every player gets the Hybrid builder and its six tier placeholders, 5 income, the Hybrid sale and 50 s to build wave 1 |
| `prophet` | Prophet: every player's Mastermind roll is picked for them, the town's research rolls again for gold, and wave 1 has 50 s to build |
| `all_visible` | All Visible: every player sees the whole map from the start |
| `fog` | Fog: the battle stays in the fog; a wave unit that reaches its side's corridor shows the other team the whole map until the night |
| `team_mercenaries` | Team Mercenaries: no lane has a partner, and each player's mercenaries go round the other team's lanes |
| `no_saving` | No Saving: every player starts on Auto Income |
| `no_t1s` | No T1s: every player picks the Mastermind, and no tier one fighter is offered or rerolled |
| `extra_gold` | Extra Gold: each player chooses 50 gold, 10 mythium now and after each wave, or 20 income (50 gold for a bot, or for a player who has not chosen when wave 1 comes) |
| `mastermind` | Mastermind: every player picks the Mastermind |

??? info "Giga Mercs"

    Each mercenary a player hires merges into the first one of its type still waiting, which
    grows a stack. Each stack counts for the bounty and the send, and makes some mercenaries'
    abilities stronger (the Brute's slow, the Kraken's stun and a few others).

??? info "Gold Rush"

    Each cleared wave pays every player its number squared in gold before the income, a king
    upgrade adds 5 income, and a mercenary adds a quarter of its mythium cost (a fifth for the
    stronger ones, such as the Kraken). The client shows these incomes in its tooltips for the
    length of the game. Mythium gathers at 0.94 on the classic map; the 2v2 map keeps its rate
    of 1.

??? info "Income and Chill"

    Each wave's spawn sets the send choice back to Auto Income, and the bots send for income all
    game (with Auto Power from wave 21). In a Gold Rush, a player who keeps 20 mythium or more
    with the auto send off at a wave's rewards misses that wave's gold.

## Beyond the game's rules

Two keys change what the game itself does. Both are off unless set. Gold Rush also plays on the
2v2 map; the game plays it on the classic map only.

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
