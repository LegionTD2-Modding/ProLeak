---
icon: material/server
---

# Local games

ProLeak includes a game server that runs inside the game on your computer. Play alone or in
teams against bots using the official rules, the sandbox, special modes or custom
[game modes](modes.md) from plugins. Local games are never reported to the official servers.

## Starting a game

1. In the main menu, open **Solo & Co-op**.
2. Select a card after the game's built-in cards. **ProLeak Local** uses the official game
   rules. Each other card is a plugin's [game mode](modes.md).
3. The ProLeak Local card opens the game setup. Choose a team size (**Solo**, **1v1**, **2v2**
   or **4v4**, see [Teams and bots](#teams-and-bots)). Enable **Cheats** for the
   [sandbox](#sandbox), select [experimental features](#experimental-features), or enable
   **Game modes** to select a
   [special mode, arcade modes](#special-modes), Gold Rush or Income and Chill. The "?" beside
   each row explains it. Press **Play**.
4. ProLeak prepares the game, and the loading screen opens with ProLeak's logo.

The setup window saves and restores your choices using `local_teams`, `local_sandbox`,
`local_experimental`, `local_special_mode`, `local_arcade_modes`, `local_gold_rush` and
`local_income_and_chill` in `ProLeak/config/proleak.yml`. Other `local_*` keys configure
additional options. ProLeak reads the file at startup, so manual edits require a restart.
Example: a 2v2 sandbox against bots:

```yaml
local_teams: 2v2  # (1)!
local_autopick: mastermind  # (2)!
local_bot_autopick: random  # (3)!
local_sandbox: true  # (4)!
```

1. You occupy slot 1, with ProLeak bots in the other three slots: see
   [Teams and bots](#teams-and-bots).
2. If you have not chosen a legion with 20 seconds left in wave 1's build phase, ProLeak selects
    Mastermind: see [Picking legions](#picking-legions).
3. Each bot picks a random legion other than Mastermind.
4. Enables the official sandbox's gold, supply and chat commands: see [Sandbox](#sandbox).

## Teams and bots

```yaml
local_teams: 2v2
```

`local_teams:` sets team sizes from `1v1` to `4v4`. `2v2` places you in slot 1 and bots named
ProLeak BOT in slots 2, 5 and 6. `1v1` adds one bot in slot 5. Without this setting, you play
alone. A [game mode](modes.md#lanes) configures its own lanes and ignores this setting. The lane
count determines the map (see [Map and Elo](#map-and-elo)).

Each bot builds toward the wave's recommended value, buys workers, sends mercenaries and heals
its king (see [Game modes](modes.md#lanes)). Waves, leaks, mercenaries and leak gold work as
they do online.

## Playing with friends

Friends play local games together over Steam, each on their own computer. The server runs on the
lobby leader's computer, and the others connect through Steam with no open port required.

### The lobby

Open **Mods > Multiplayer** and click **Open a lobby**. Opening or joining a ProLeak lobby takes
you out of your official party.

**Invite** lists your Steam friends who are online, ProLeak players first. Steam cannot tell
whether every friend has ProLeak, so friends marked **Needs ProLeak** can still be invited, but
only players running ProLeak join the lobby. A friend who accepts an invite while the game is
closed joins the lobby when the game starts, and the Mods menu opens on the Multiplayer tab.

A lobby holds up to 8 players. The leader chooses who can invite: **Everyone can invite** or
**Only I can invite**. The leader also chooses who can pause the game: **Everyone can pause**
(the default) or **Only I can pause**. When only the leader can pause, the other players' top bar
has no pause button.

The Multiplayer tab shows each player's avatar, name and state (In menu, In a game, In another
game, Installing), and marks the leader and you. A player on another ProLeak version is marked **Needs
ProLeak** with the lobby's version, and sees **Update ProLeak to play in this lobby** with the
update button. The tab updates as the lobby changes.

The leader can hand the lead to another player with **Make leader**, and send a player out of the
lobby with **Kick**. A kicked player can come back only with a new invite. Any player can leave with
**Leave the lobby**. If the leader leaves, another player
becomes the leader. A leader alone in the lobby closes it with **Close the lobby**.

### Slots and bots

The Multiplayer tab shows the lobby's 8 slots: **West team** (slots 1 to 4, the west lanes) and
**East team** (slots 5 to 8, the east lanes). New players wait under **No team**. Click **Join** on
an empty slot to take it, and **Move here** under **No team** to leave your slot. You can also drag
your card onto an empty slot or onto **No team**. Each player waits one second between their own
moves. If two players take the same slot at the same time, the one who joined the lobby first
keeps it.

The leader manages the slots:

- **Add bot** puts a ProLeak BOT in an empty slot, and **Remove bot** takes it out.
- **Lock** closes an empty slot, so that nobody takes it, and **Unlock** opens it again.
- Dragging a card moves any player to an empty slot or to **No team**, and any bot to an empty
  slot.

Slots, bots and locks change only between games.

The **Multiplayer** tab also holds the lobby chat. Type a message in the field under the players
and press Enter to send it to everyone in the lobby. The chat keeps the last 50 messages, and each
message holds up to 200 characters.

When the game starts, each mode decides how the slots become lanes. By default, players and
bots play in their team's lanes in slot order. Each player under **No team** joins the smaller
team, chosen at random when the teams are even. Both teams must end with the same number of
players and bots. A mode can set its own rules, such as one player only or up to 2 a team.

### The party bar

While you are in a ProLeak lobby, the game's party bar lists the lobby's players, the leader
first, under the label **ProLeak lobby**. Its right-click menu acts on the lobby: **Kick From
Party** removes a player (leader only) and **Leave Party** leaves the lobby. The **+** button opens
the invite list. Accepting an official party invite leaves the ProLeak lobby.

While another player is in your lobby, official play is disabled: the ranked, casual and classic
queues, custom games and their invites, the campaign, the tutorial, games against bots and **Play
Again**. They show "Leave your ProLeak lobby to play this". A matchmaking search that is still
running is canceled. ProLeak modes stay available.

### Starting a game

Only the leader starts games. The leader plays a mode from **Solo & Co-op**, and every player's
game joins it. For **ProLeak Local**, choose enough players a side in its window to seat the whole
lobby. A mode the lobby cannot play has a greyed card, and its tooltip gives the reason:

- The lobby has more or fewer players than the mode takes.
- The slots or bots do not fit the mode's rules, such as teams of different sizes.
- A player is not signed in to Legion TD 2 yet.
- Two players use the same Legion TD 2 account.
- A player is in another game, installing a plugin, or on another ProLeak version.
- Some players lack the mode's plugin, or hold another version of it.

If some players lack the plugin of an approved mode, the card shows **Ask to install**. Those
players see "Your lobby leader wants to play (mode). You need to install the mod (plugin)."
**Install** installs the approved version from the plugin registry. The button is **Update** for an
older copy and **Enable** for a disabled one. **Decline** leaves the lobby. If other players hold a
newer version than the leader, the card asks the leader to update instead. A developer copy of a
plugin cannot be replaced this way.

A player whose game makes no loading progress for 60 seconds is left out of the start, and can
join the game afterwards with **Rejoin the game**.

### During a game

- Each player's session ticket stays on their own computer. ProLeak authenticates their seat
  instead. The leader's server accepts only the lobby's players, each in their assigned seat.
- During the leader's game, your game connects only to the leader's server. When the game ends,
  it signs in to Legion TD 2 again as usual.
- Each player sees their own team's resources and their own messages, as on the official servers.
- During the build phase, each team sees only its own towers, builders and summons, and the
  effects in its own lanes. When a wave starts, each team sees the other team's towers until night
  falls. The kings, waves, flags and sent mercenaries are always visible to everyone. The
  `-maphack` command shows every unit to every player.
- The game runs on the leader's computer, so when the leader quits, the game ends for everyone.
  The leader's quit confirmation says so.
- Each player records the game on their own computer if recording is enabled and the game is the
  standard mode or a plugin mode that enables recording (see
  [Recording your games](replay-your-games.md#recording-your-games)).

If a player leaves during a game, the game pauses and tells the remaining players who left. It
resumes once every remaining player types `-continue`. The absent player's lane continues
without anyone building. By default, the game waits for every remaining player to choose.

A player who left can return to their own seat with **Rejoin the game** in the Multiplayer tab.
A friend who joins the lobby during a game has no seat in it, and plays from the next game.
The current game state loads, and the game resumes if it was waiting for them. Only the original
player's account can reclaim the seat. If the player closed the game, they rejoin the lobby when
the game starts again and can use the same button. **Leave the lobby** clears the saved lobby.

## Picking legions

Like an online game, a local game waits for you to choose a legion. `local_autopick:`
automatically selects a legion if you have not chosen with `local_autopick_seconds:` (20 by
default) remaining in wave 1's build phase:

| Value | Picks |
|---|---|
| `random` | any legion but the Mastermind |
| `forsaken` | that legion, by its builder's name |
| `mastermind`, `mastermind:random` | the Mastermind, with a random playstyle |
| `mastermind:greed` | the Mastermind, with that playstyle |
| `random:random` | any legion, the Mastermind included, with a random playstyle |
| `random:chaos` | any legion, with Chaos if the Mastermind comes up |

ProLeak also completes an open playstyle selection window using this setting. An invalid legion
or playstyle prevents the game from starting and displays the reason.

`local_bot_autopick:` accepts the same values for all bots during game setup. By default, each
bot picks Mastermind with one of its fourteen available playstyles at random.

## Map and Elo

| Key | Meaning |
|---|---|
| `local_map` | Map name, matching its ZIP in the game's `Maps` folder (`legiontd2` or `legiontd2_2v2`). Defaults to the 2v2 map for up to two lanes per side and the classic map for three or four. The 2v2 map supports two lanes per side. |
| `local_seasonal` | `true` shows the classic map's seasonal decorations (lights, snowmen, candy canes) if the game build enables them for the season and the video option is enabled. Otherwise, local games hide them. |
| `local_game_elo` | Game Elo, from 0 to 10000, for rules that depend on Elo (such as the Mastermind draw). Otherwise, those rules use their defaults. |

Local games read leak gold weights, the sandbox supply cap and the double workers setting from
the map's rules, so balance changes apply immediately. Log lines starting with `LOCAL rules:`
list values that differ from ProLeak's build, values that could not be read (for which ProLeak
uses its own defaults), and values that enable unsupported local game rules.

## Sandbox

`local_sandbox: true` enables the official sandbox rules: 10000 gold and mythium, a supply cap
of 100, one hour to build before wave 1, sales at full value (until you choose Mastermind), and
debug mode. It applies to the ProLeak Local card only: plugin game modes start as normal games,
and their players type `-debug` to enable the cheats. The official sandbox chat commands also
work:

| Command | Does |
|---|---|
| `greedisgood` | +10000 gold and mythium, supply cap 100 |
| `-gold N`, `-mythium N`, `-workers N`, `-income N` | sets that value |
| `-supply N` | sets the supply cap, up to 100 |
| `-builder N` | selects the legion at index N, at any time |
| `-wave N` | sets the wave to N at any time, with an hour on the timer |
| `-mana N` | sets the selected unit's mana to N percent of its maximum |
| `-nodouble` | turns double workers (from wave 15) on or off |
| `-start` | starts the wave in one second. After wave 1, each player first receives the mythium their workers would have gathered during the skipped build time |
| `-clear` | removes the wave's units once all have spawned |
| `-lockwave` | repeats the current wave until used again, with the same gold, mythium and mercenaries each time |
| `-sethp N`, `-setdamage N` | sets the selected unit's maximum and current health, or its base damage, to N |
| `-setaspd X` | sets the selected unit's attack rate multiplier to X |
| `-stacks N` | sets the selected fighter's stacks: a Hydra's, Sakura's or Nekomata's buffs, a Kingpin's mana, a Mud Man's or Golem's harden (1 active, -1 recovering) |
| `-playback X` | sets game speed to X (0 pauses, up to 100). Battles still increase speed in steps to their own rate |
| `-blitz` | turns Blitz on from the next wave's start or end (wave 1 included) |
| `-eg` | offers the Extra Gold choice again |
| `-bigbattle` | each player builds the same 36 fighters, with 99999 gold |
| `-mob` | twenty crabs of the west waves appear at random by your king |
| `-disablecoop N` | ends coop mode for the rest of the game (see [Recommended value](game-logic.md#recommended-value)) |

Purchases are free in the sandbox, official or local. Half a second after you buy fighters, upgrades,
workers, mercenaries or king upgrades, ProLeak sets your gold and mythium back to 10000 (`-gold`
and `-mythium`) without a chat message. Several purchases in a row are refunded together after the
last one. Amounts above 10000 stay unchanged. The mercenary send mode starts at Save, and you can
change it during the game. Mercenaries that Auto sends by itself are not refunded. To pay for your
purchases, disable **Free purchases in the Sandbox** under **Special settings** in
`Mods > Advanced`.

In debug mode, the waves on the top bar behave like replay controls. Hover to display every
wave. Left-click a wave to jump to it (`-wave N`), or click the current wave to start it
(`-start`). During a fight, clicking clears the lanes (`-clear`) and switches to the clicked
wave at the next build phase. The top bar shows the clicked wave immediately. Right-click to
lock or unlock a wave (`-lockwave`), indicated by a padlock on the current wave. Debug mode is
enabled in the sandbox, or by `-debug` in a custom game or a [game mode](modes.md#chat-commands)
that allows it. The official sandbox uses the same controls.

In debug mode, right-click a fighter on the bottom bar to list every fighter, with one row per
tier and one column per legion. Fighters already on the bar are grayed out. Fighters available
only to Mastermind are on the right. Hover over a fighter to display
its bottom bar tooltip, including the details shown with Ctrl. Click a fighter to put it in place
of the one you right-clicked. Right-click again, or click elsewhere, to close the list. You can
change the bar during the build phase only. ProLeak saves your build (`-save`) and loads it back
(`-load`) with the new bar, which restores your fighters, gold, mythium and wave.

In debug mode, five buttons replace the top bar's pause button: Start, Clear, Pause, Lock and
Help. Pause and Lock indicate whether the game is paused or the wave is locked. The commands
reach the server without appearing in chat. Below them, a speed slider sets game speed
(`-playback`) to 1/8, 1/4, 1/2, 1, 2, 4 or 8, followed by the Ready button. The original debug
links remain hidden in all games. To restore them, disable **ProLeak's debug controls** under
**Special settings** in `Mods > Advanced` ([settings](settings.md)).

## Steering inspector

`-inspector` toggles the game's steering inspector for the selected unit. It works in any local
game or mode without changing gameplay. It shows units visible to your side, or all units after
`-maphack`. Colored pins track the unit's server position (green), client position, waypoint and
destination. Ground lines connect it to its waypoint, goals and attack target, and two short
arrows indicate its facing. The Legend identifies the pins and lines by color. The Property
Inspector shows the unit's state (solid or ghost, chasing or walking), patience, target, nearby
units considered during its last steering calculation, and the steering terms: Seek (turn toward
the goal), Separation (avoid nearby units), Cohesion and Align (move toward the center and
average heading of nearby moving units), and Velocity (their sum). Press the backquote key to
cycle between the network monitor, no panels and the steering inspector's two panels.

## Shared middle lanes

On the classic map, each pair of neighboring lanes shares a middle area below their ends. Local
games allow all players to build there from the start.

- A fighter in the middle closes both partners' lanes, and a fighter in a lane closes the
  middle.
- When partners build in the middle, both waves move there, and the partners leak and clear
  together.

## Experimental features

```yaml
local_experimental: [random_spawns, shared_luck, no_enemy_team, every_lane]
```

**Experimental features** in the game setup changes rules that the official game keeps fixed.
Select any number of them. Plugin game modes ignore them.

| Name | Feature |
|---|---|
| `random_spawns` | [Random wave spawns](#random-wave-spawns) |
| `shared_luck` | [Shared luck](#shared-luck) |
| `no_enemy_team` | [No enemy team](#no-enemy-team) |
| `every_lane` | [Control every lane](#control-every-lane) |

ProLeak converts the former `local_random_spawns: true` setting to this list.

### Random wave spawns

Wave units normally spawn in rows of two, one on each side of the cave's center. With this option,
each row spawns at two random positions across the cave, so both units can be on the same side.
Bosses still spawn at the same time as usual, at a random position a little farther from the
walls. The two units of a row always keep a small distance from each other.

ProLeak draws the positions once per game. Every lane gets the same positions, and each row keeps
its positions on every wave, so wave 1 shows what to expect. Spawn times and order do not change,
and mercenaries spawn as usual.

### Shared luck

In each wave, all units of the same type get the same random results in the same order, on every
lane. If one player's Yozora dodges the first two attacks and takes the next four, every Yozora
does. This covers dodges, damage ranges, chance-based stuns and bonus damage, clones and the Rift
Trader's items, for fighters, wave units, mercenaries and kings.

Effects that depend on the surrounding units, such as an attack on a random unit nearby, still
differ from unit to unit.

Each game has one seed. ProLeak derives a seed for each wave from it, then one for each unit type.
The same build against the same wave and mercenaries therefore always fights the same way, random
targets included. It does not matter when the wave starts, which waves came before, what the other
lanes do or in which order you placed your fighters. In the [sandbox](#sandbox), use `-wave N` to
replay a wave with the same build.

To replay a wave in another game, set the seed of the first one:

```yaml
local_seed: 123456
```

Every local game then uses this seed, including games started from plugin game modes. Remove the
setting to get a new seed for each game. ProLeak writes the seed to its log when a local game
starts and saves it in the game's [recording](replay-your-games.md).

With this feature, waves start on a whole second of game time, so a build phase can last up to one
second longer.

### No enemy team

Only your team plays. In 2v2 and 4v4, ProLeak bots or [friends](#playing-with-friends) play your
teammates' lanes. Each player's mercenaries attack that player's own lane.

### Control every lane

You play your whole team alone. Build in any of its lanes. Each lane has its own wave and is
defended by the fighters standing in it.

- Your starting gold, mythium, workers, supply, income and mercenary stock are multiplied by the
  number of lanes, and so are the sandbox's grant and the Gold Rush payments. Worker and
  mercenary prices do not change.
- The recommended value is the total for your lanes. Your power score is the average of one lane,
  so it compares with the scores of the other players.
- Each wave, your mercenaries go to the enemy lanes one by one, in the order you hired them. In
  4v4, four Snails send one Snail to each enemy lane, and a fifth goes to the first lane again.
  Without an enemy team, they go to your own lanes the same way.
- On the 4v4 map, building in a middle closes its two lanes, as it does online.
- In a lobby, the player on the West team controls its lanes, and friends can play on the East team.
  If nobody picks a team, ProLeak chooses the West player at random.

Combine both features to practice two or four lanes without opponents, with or without the
[sandbox](#sandbox):

```yaml
local_teams: 2v2
local_experimental: [no_enemy_team, every_lane]
```

With **Solo** selected, neither feature changes the game. In 1v1, **Control every lane** has no
effect, and **No enemy team** is the same as **Solo**.

## Special modes

| Key | Mode |
|---|---|
| `local_special_mode: giga_mercs` | a classic special mode, by its name below |
| `local_arcade_modes: [all_visible, duel]` | the arcade modes, by their names below |
| `local_gold_rush: true` | Gold Rush, on either map |
| `local_income_and_chill: true` | Income and Chill |

The game announces Income and Chill and any special mode a few seconds after you select your
legion. Arcade modes display their banners at startup. A [game mode](modes.md#official-modes)
can enable the same modes from its `setup`.

| Special mode | |
|---|---|
| `super_fiesta` | Super Fiesta: a Fiesta player who leaks also gives each teammate half the Fiesta gold |
| `ordered_chaos` | Ordered Chaos: the Chaos playstyle (or Chaos mode) gives 6 income, and every Chaos player gets the same roll each wave |
| `double_lock_in` | Double Lock-In: a Lock-In locks in two fighters, and every bot plays Lock-In with two at random |
| `lizard_invasion` | Lizard Invasion: after the rewards of waves 4, 9, 14 and 19, each player's barracks hires a free Lizard for the next wave. Every player faces an extra Lizard on waves 5, 10, 15 and 20 (the game text mentions one Lizard without showing a count) |
| `blitz` | Blitz: build phases and battles speed up from the end of wave 1, using the official Blitz rates. Battles start at 1.8 on waves 1 to 3, decreasing by 0.1 every three waves to 1.4 on waves 13 to 15. Waves 16 to 20 start at 1.2 and wave 21 at 0.9, each increasing to 1.3. Build phase speed is 1.6 after waves 1 to 4, 1.5 after 5 to 8, 1.4 after 9 to 11, 1.3 after 12 to 14, 1.2 after 15 and 16, 1.1 after 17 and 18, and 1 from wave 19 onward. Both maps use these rates |
| `dual_build_duel` | Dual Build Duel (classic map): every player starts in the middle with the lane closed, and the lane stays closed. Bots build in the middle too, around their partner's towers |
| `giga_mercs` | Giga Mercs (below) |
| `leak_2_win` | Leak 2 Win: kings have twice their health. A player's leak heals their king by one fifth of its missing health, and a clear removes one tenth of its health |
| `superhero` | Superhero: two legion spells are drawn at the start and applied to all players' towers one second after the rewards of waves 6 and 16 |
| `mini_and_wumbo` | Mini and Wumbo: starts on wave 3 with 45 s of build time, six fighters worth 251 to 300 gold, Guardian Angel, Sorcerer, Wumbo and Pulverizer spells on the towers (placing one removes the others, and bots choose randomly), 300 gold, 15 income and 5 workers. Every player picks Mastermind after wave 3 spawns |
| `tower_defense` | Tower Defense: every player picks the Mastermind. Fighters stand still with 5 more range and cast range, wave units and mercenaries fight in melee, and every wave unit's bounty goes to its lane's player |
| `pve` | PvE: barracks and king upgrades stay closed. Before rewards, each player's mythium converts to income at one quarter of its value. The game automatically spends each team's gathered mythium on mercenaries and king upgrades on randomly selected waves. The entire map is visible |
| `vanilla` | Vanilla: announcement only |

| Arcade mode | |
|---|---|
| `x2` | X2: double the units per wave (including bosses), 50% more king health and damage, double the recommended value per wave, and hasted kings from wave 5's rewards to wave 9's |
| `duel` | Duel: banner only (lanes are determined by team sizes) |
| `chaos` | Chaos: every player gets the Chaos builder, 3 income and a new roll with one fighter per tier after each wave finishes spawning. Players cannot select a legion |
| `hybrid` | Hybrid (without Chaos and No T1s): every player gets the Hybrid builder and its six tier placeholders, 5 income, the Hybrid sale and 50 s to build wave 1 |
| `prophet` | Prophet: automatically selects each player's Mastermind roll. The town's research rerolls it for gold. Wave 1 has 50 s of build time |
| `all_visible` | All Visible: every player sees the whole map from the start |
| `fog` | Fog: battles remain hidden by fog. When a wave unit reaches its side's corridor, the entire map becomes visible to the other team until night |
| `team_mercenaries` | Team Mercenaries: lanes have no partners, and each player's mercenaries cycle through the opposing team's lanes |
| `no_saving` | No Saving: every player starts on Auto Income |
| `no_t1s` | No T1s: every player picks the Mastermind, and no tier one fighter is offered or rerolled |
| `extra_gold` | Extra Gold: each player chooses 50 gold, 10 mythium now and after each wave, or 20 income (50 gold for a bot, or for a player who has not chosen when wave 1 comes) |
| `mastermind` | Mastermind: every player picks the Mastermind |

??? info "Giga Mercs"

    Each mercenary hired merges into the first waiting mercenary of the same type, adding a
    stack. Every stack counts toward the bounty and send, and strengthens some mercenary
    abilities (such as the Brute's slow and the Kraken's stun).

??? info "Gold Rush"

    Each cleared wave gives every player gold equal to the wave number squared before income.
    King upgrades add 5 income, and mercenaries add income equal to one quarter of their mythium
    cost (one fifth for stronger mercenaries such as the Kraken). The game's tooltips show these
    income values throughout the game. The mythium gathering rate is 0.94 on the classic map and
    1 on the 2v2 map.

??? info "Income and Chill"

    Each wave spawn resets the send mode to Auto Income. Bots send for income throughout the
    game, switching to Auto Power from wave 21. In Gold Rush, a player who has at least 20
    mythium and auto send disabled when rewards are given misses that wave's gold.

## Beyond the game's rules

Two optional settings change the official rules. Both are disabled by default. Local Gold Rush
also supports the 2v2 map, while the official game supports it only on the classic map.

| Key | Does |
|---|---|
| `local_maphack_shows_king: true` | After `-maphack`, the enemy king remains visible during build phases. The official game hides it during every build phase even with maphack enabled. |
| `local_show_all_ready: true` | When the last player becomes ready, the counter shows all players ready before the wave starts. The official game leaves the count one player short. |

## Ending a game

- The surrender button (or `-ff` in chat) immediately surrenders the game, even before the first
  wave. The team's king dies, the camera turns to it and the game ends in defeat.
- `-abandon` immediately ends the game in defeat.

Both actions open the end screen. When you leave a local game, the client clears its game ID so
no game data reaches the official servers. The Last Game entry in your profile can still open
its end screen.

Local games can be recorded and watched again like any other: see [Replay your
games](replay-your-games.md).
