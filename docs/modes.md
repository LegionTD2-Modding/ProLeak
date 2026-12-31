---
icon: material/gamepad-variant
---

# Game modes

A game mode defines custom rules for ProLeak's local server. It configures lane occupants,
disables game systems, replaces individual rules (policies), reacts to server events and
controls the game through a server-side `game` object. Unchanged rules behave as in the official
game.

Modes run on the [local server](local-games.md) only.

## A first mode

```python
from proleak import modes


@modes.mode(
    "half", title="Half damage", subtitle="Every hit does half its damage."
)
def setup(game):
    """Runs on the server once, before the player joins."""
    game.lanes[1].human()  # (1)!
    game.lanes[2].bot(modes.bots.basic())
    game.lanes[5].idle()
    game.lanes[6].idle()
    game.mercenaries.enabled = False  # (2)!
    game.waves.build_seconds = lambda wave, seconds: 20  # (3)!


@modes.on("unit.damaged", pre=True)  # (4)!
def halve(ev):
    ev.damage *= 0.5


@modes.on("wave.ended")
def bonus(ev):
    for player in ev.game.players:
        player.gold += 10
```

1. Assign each lane to a player, bot or nobody. See [Lanes](#lanes).
2. Disable an entire game system. See [Systems](#systems).
3. Replace an individual rule with a function. See [Policies](#policies).
4. Handle an event raised by the server. See [Server events](#server-events).

![A mode's card without an image of its own](../ui/mode-card.svg){ align=right width=150 }

The **Solo & Co-op** screen lists plugin modes as cards after the built-in game modes. Configure
each card through `modes.mode`:

| Argument | | The card shows |
|---|---|---|
| `title` | required | its name |
| `subtitle` | required | text below the name. Long subtitles are truncated when many cards appear |
| `image` | | a PNG or JPG up to 2 MB in the plugin folder, such as `"art/card.png"`, with the game's 300 by 422 proportions. Defaults to the `card` in the plugin's [plugin.yml](writing-plugins.md#pluginyml), or ProLeak's helmet if none is set |
| `tooltip` | | text displayed below the subtitle on hover, like the game's PvE card |
| `hue` | | hover glow color in degrees on the color wheel (0 red, 120 green, 240 blue), purple (275) by default |
| `info` | with `info_popup` | a link below the card, like the game's Ranked FAQ |
| `info_popup` | with `info` | popup text opened by the link. Blank lines separate paragraphs. A paragraph with every line starting with `- ` becomes a list |

```python
RULES = "Every wave pays double.\n\n- 15 s build phases\n- No mercenaries"


@modes.mode(
    "tower_rush",
    title="Tower rush",
    subtitle="Twice the gold, half the time.",
    tooltip="Build phases last 15 seconds.",
    hue=20,
    info="Rules",
    info_popup=RULES,
)
def setup(game):
    ...
```

`modes.mode` also accepts `map`, either `"legiontd2"` (classic) or `"legiontd2_2v2"`. By
default, it uses `local_map` if set, or selects a map based on the lanes. Other arguments are
`players` (the intended players per side), `assets` (assets used only by the mode: see
[Game assets](assets.md#registering-the-games-assets)) and `record=True` to record games in this
mode while the player has [recording enabled](replay-your-games.md#recording-your-games).

With more than six cards (including the game's built-in cards), the cards shrink into even rows
of up to six, with space for links below each row. More than two rows become scrollable.
`modes.play("half")` starts the mode from plugin code and raises `ModeError` with the reason if
it cannot start.

## Client scope and server scope

A mode plugin runs code in two places of the same game process:

- **Client scope** is the rest of the plugin: `proleak.on`, `ui`, `camera`, `actions` and other
  modules, subject to the [permissions](plugin-permissions.md) of a local server. It controls
  what the local player sees and sends.
- **Server scope** is the code ProLeak calls for the mode: the `setup` callback passed to
  `modes.mode`, handlers registered with `modes.on`, and policies and timers they configure. It
  changes gameplay itself.

```mermaid
flowchart LR
  subgraph process[The game process]
    subgraph client[Client scope]
      C["proleak.on, ui, camera, actions"]
    end
    subgraph server[Server scope: the local server]
      S["setup, modes.on handlers, policies, timers"]
    end
    C -- "messages, as any client sends" --> S
    S -- "messages, as any server sends" --> C
  end
```

Only the active mode's server scope can access the server. Calls from client scope, another
plugin or when no mode is running raise `NotAllowedHere`. Server handlers receive server-side
units and players, not the client's `world` objects.

The two scopes communicate through named messages. `modes.tell(name, data)` sends a message from
the client to the server, and `game.tell(slot, name, data)` sends one from the server to a
player slot. Any value supported by `json.dumps` is accepted and decoded as `ev.data` in the
handler. `modes.heard(name)` registers a server handler (`ev.sender` is the sending player), and
`modes.told(name)` registers a client handler:

```python
from proleak import modes, ui


@modes.heard("shield")
def shield(ev):
    ev.sender.gold -= ev.data["cost"]
    ev.game.tell(ev.sender.slot, "shielded", {"seconds": 10})


@modes.told("shielded")
def shielded(ev):
    ui.toast(f"Shielded for {ev.data['seconds']} s")
```

`modes.playing(name)` is True while the local server runs the plugin's mode `name`, from setup
until the game ends. It is False in any other game, including other modes, standard local games
and official games.

## Lanes

Without [`seat=`](#seating-the-lobby), configure `game.lanes[slot]` in `setup` (slots 1 to 8,
with 1 to 4 on the west team) using one of these methods:

| Call | The lane |
|---|---|
| `human()` | a player's seat. Each `human()` lane needs a player |
| `open(modes.bots.basic())` | a seat a player can take. The bot plays it when no player does. If no lane is `human()`, a player alone takes the first `open()` lane |
| `bot(modes.bots.basic())` | ProLeak's bot (see below) |
| `idle()` | has waves but no builder. The idle player never readies, so wave 1 waits for the timer |
| `idle(held_by=1)` | a lane that the player or bot in slot 1 defends beside their own. The game shows no player on it, its gold and leaks count for the holder, and wave 1 does not wait for it. Open it to the holder with [build areas](#build-areas) |
| `closed()` | removes the lane |

Lanes not configured in `setup` are closed. `local_teams` applies only to standard local games.
Only teams with players have kings. Lanes cannot change after the game starts.

### Seating the lobby

Use `seat=` to place the [ProLeak lobby](local-games.md#playing-with-friends) on lanes. ProLeak
calls the function with a `modes.Lobby` each time the lobby changes, and once more as the game
starts. It returns a dict of lane (1 to 8) to player or bot, or `modes.refuse(reason)`. A refused
mode has a greyed card, with the reason in its tooltip. Lanes left out are closed, and each player
must have exactly one lane. ProLeak sets these lanes before `setup` runs. `setup` can read them
with `game.lanes[slot].kind`. The only change it can make is `idle()` on a lane that was left out:
that lane's waves come and nobody builds in it.

| `modes.Lobby` | Contains |
|---|---|
| `west`, `east` | the West and East teams. `places` lists the 4 slots in order (`modes.LobbyPlayer`, `modes.Bot`, or `None` for an empty or locked slot), with `players`, `bots` and `count` |
| `others` | the players with no team, in the order they joined |
| `players`, `bots`, `total` | every player, every bot, and their number together |
| `solo` | `True` when the player plays alone, without a lobby |
| `random` | a `random.Random` for choices such as who joins which team |

A `modes.LobbyPlayer` has `name`, `leader` and `me` (the player whose computer runs the server).
A player alone is the only entry of `others`. Card checks draw from a fixed seed, so a refusal
must not depend on `random`.

`modes.seat_default(lobby)` returns what the lobby asks for: each team's players and bots on its
lanes in slot order (West from lane 1, East from lane 5), and each player with no team on the
smaller team, chosen at random on a tie. A player alone takes lane 1. It refuses teams of
different sizes, which the game's own sends cannot pair. Start from it and adjust the result:

```python
def seat(lobby):
    seated = modes.seat_default(lobby)
    if isinstance(seated, modes.Refusal):
        return seated
    if any(lane not in (1, 2, 5, 6) for lane in seated):
        return modes.refuse("Duo is for up to 2 players and bots a team.")
    if lobby.solo:
        for lane in (2, 5, 6):
            seated.setdefault(lane, modes.bots.basic())
    return seated


@modes.mode("duo", title="Duo", subtitle="Two a side.", map="legiontd2_2v2",
            seat=seat)
def setup(game):
    game.mercenaries.enabled = False
```

### Fixed lanes

A mode without `seat=` sets its lanes in `setup`. Its `human()` and `open()` lanes decide how
many lobby players it takes: at least one per `human()` lane, and at most one per `human()` or
`open()` lane. Players keep the team of their slot (West for slots 1 to 4, East for 5 to 8), and
the others take the remaining seats at random. To read the seats, ProLeak runs `setup` once on a
game that never starts, and keeps the result until the plugin reloads. `setup` must set the same
lanes on every run and do nothing but set the game up.

```python
@modes.mode("crew", title="Crew", subtitle="Four friends, four bots.")
def setup(game):
    game.lanes[1].human()
    for slot in (2, 3, 4):
        game.lanes[slot].open()
    for slot in (5, 6, 7, 8):
        game.lanes[slot].bot(modes.bots.basic())
```

If a mode does not require a player to build, it can select their legion at game startup with
`player.pick_legion(builder)` (a builder unit type such as `element_builder_unit_id`). The
selection appears as the player's own `-builder` command in team chat and closes the legion
selection window.

`player.hire(unit_type)` hires a mercenary at the player's barracks for free, without granting
income, like the weekly challenge's received mercenaries. It joins the next wave as the player's
own send, traveling down their own lane in a solo game.

ProLeak's basic bot plays Mastermind with a random playstyle. During each build phase, it builds
toward the recommended value, upgrades fighters, buys workers, sends mercenaries for income and
buys King Regen after a wave damages its king. `modes.bots.basic(king_heal=0.2)` makes it heal
only after a wave removes more than one fifth of the king's health (by default, after any
damage).

`modes.bots.flexible()` seats a flexible bot. It plays as the basic bot, but every placement and
upgrade passes the same checks as a player's (locks, line cooldowns, the `cost` and `can_build`
policies, build areas). When waves run continuously, it plans every second, starting at the first
wave. The `bots` policies instruct it, and `game.bot(slot).areas` sets the build areas it fills:

```python
game.bot(2).areas = [(0, 0.7), (1, 0.3)]
game.bots.target_value = lambda player, wave, default: default + 50 * wave
game.bots.sends = lambda player, offers: offers[:1]
```

Each area is an index into the lane's build areas with its share of the bot's value. Each placement
goes to the area furthest below its share. Basic bots ignore the `bots` policies.

### Build areas

`game.lanes[slot].build_area(area, pull=None, leash=None)` makes the lane's player build in
another part of the map instead of their lane. Call it in `setup`, with or without `seat=`, or
while the game runs. `area` is a [`Region`][proleak.modes.Region] or its corners
`(left, bottom, right, top)` on the lane's squares: left and right a whole number of map units
from the lane's left edge, and bottom and top a whole number from its bottom edge. On both maps,
x is whole and z ends in .5, as in `(18, 51.5, 27, 62.5)`. The game draws its build grid on
these squares. Pass None to give the player their lane back.

- The player's lane is closed to building and the area's squares become buildable on their
  screen. The game's build grid is drawn over the area. Squares on a wall stay closed. A
  Shepherd's sheep moves only inside the area.
- Bots of that lane build in the area, starting from the edge nearer `pull`.
- When a fighter built in the area acquires a target, every fighter built in the same area (both
  partners' when two lanes share it) heads for `pull`, and so do their pets. By default, `pull`
  is the middle of the area's top edge, where the waves come from on both maps.
- Pulled fighters can target any unit of their lane's wave, wherever it is, as fighters in a
  lane can. With `leash`, fighters built in the area and their pets only target units within
  that many map units of it, so they wait at `pull` for the rest of the wave.
- When the game starts, the player's camera moves to the area.
- While the game runs, the previous area's squares close and the new area's squares open.
  Towers already built stay where they are and keep the pull point and leash of the area they
  were built in. Calling `build_area` again with the same squares changes only `pull` and
  `leash`.

`game.lanes[slot].build_areas(areas)` sets several build areas for the lane's player. Each
[`modes.Area(rect, pull=None, leash=None, shared_with=())`][proleak.modes.Area] follows the rules
above with its own pull point and leash. An area with `shared_with` is also open to the players
of those lanes, at all times. On the classic map, an area over a pair's middle removes the rule
that closes one partner's lane when the other builds there. Bots fill the first area. To keep the
player's lane, list the lane's own region as one of the areas. `build_area(area)` is the same as
`build_areas([modes.Area(area)])`.

`game.lanes[slot].leaks_at(region)` makes the lane's wave count as leaked once a unit enters
`region` instead of the end of the walk the map sets (the corridor top on the 2v2 map). The
region must lie on the wave's walk. Leaked units pay the usual leak shares when they die, and
`wave.leaked` is raised by the first unit entering the region. Call it in `setup` or while the
game runs, and pass None to restore the map's region.

When the gates are disabled on the 2v2 map, leaked wave units get their own search range back
when they enter the corridor, as on the classic map.

```python
@modes.mode("last-stand", title="Last stand", subtitle="Build at the king.",
            map="legiontd2_2v2")
def setup(game):
    game.gates.enabled = False
    for slot in (1, 2, 5, 6):
        side = "L" if slot <= 4 else "R"
        game.lanes[slot].open()
        game.lanes[slot].build_area(game.region(side + "Catch"), leash=4)
        game.lanes[slot].leaks_at(side + "King")
```

`game.region(name)` also works in `setup`.

## Mode options

Options let the player set up a mode before the game. Pass them to `@modes.mode(..., options=[...])`
with `modes.option`. The mode's card then opens a settings window with one row for each option, in
the style of the ProLeak Local window, and **Play** starts the game with the values chosen.

```python
def map_of(o):
    return "legiontd2" if o["map"] == "4v4" else "legiontd2_2v2"


@modes.mode(
    "swarm", title="Swarm", subtitle="Waves on a clock.", seat=seat,
    map=map_of,
    options=[
        modes.option("map", "2v2", choices=["2v2", "4v4"], label="Map"),
        modes.option(
            "economy", "1", choices={"1": "x1", "2": "x2"},
            label="Economy", help="Multiplies the gold per kill.",
        ),
        modes.option(
            "wave_seconds", 30, min=5, max=300, step=5, unit="s",
            group="Waves", label="Time between waves",
        ),
        modes.option(
            "lanes_each", 1, min=1, max=4, label="Lanes per player",
            max_if={"map": {"2v2": 2}},
        ),
        modes.option(
            "barrier", 500, min=1, label="Barrier health",
            active_if={"map": "2v2"},
        ),
    ],
)
def setup(game):
    seconds = game.options["wave_seconds"]
```

`modes.option(key, default, ...)` accepts the same `type`, `label`, `subtitle`, `help`, `min`,
`max` and `choices` as [`settings.add`](plugin-settings.md#declaring-a-setting), and options use the
same checks. Options are `bool`, `int`, `float` or `"choice"`. A choice of up to four values shows
as buttons, and a longer one as a drop-down. A number shows between minus and plus buttons, and the
player can also type it. **Reset** restores every default.

These arguments control how a row looks:

- `choices` also accepts a dictionary that maps each value to the text on its button. Without a
  text, the window shows the value with a capital letter and spaces for underscores. A `label` left
  out is built from the key in the same way.
- `unit` is shown after a number, such as `"s"` or `"%"`.
- `step` is how much the minus and plus buttons change a number (1 by default).
- `group` adds a heading above the row. The rows after it belong to the same group until the next
  heading.

Two arguments keep incompatible values out of the window, so every choice a player can make starts
a game:

- `active_if` lists values of other options that must all hold for the row to be shown. A hidden
  row keeps its value.
- `max_if` lowers the maximum of a number for some values of another option. In the example, the 2v2
  map allows 2 lanes per player. Selecting that map lowers a larger number to 2.

The values reach the mode as a dictionary keyed by option: `lobby.options` in the seat function
and `game.options` in `setup` and server-scope handlers. `map` can be a function that accepts these
values and returns the map's name. `modes.play(name)` starts the mode with the values saved last.

ProLeak saves the values chosen in `ProLeak/config/<plugin id>.mode.<mode name>.yml` and opens the
window on them the next time. Saved values that no longer fit their option are replaced by the
default, with a warning in the log. The mode runs on the lobby leader's server, so only the
leader's values count.

## Official modes

Modes can also use built-in game modes. In `setup`, set `game.special_mode` to one classic
special mode and `game.arcade_modes` to a list of arcade modes, using the names in
[Local games](local-games.md#special-modes). These settings cannot change once the game starts.
Invalid names raise `ValueError`.

`game.challenge` accepts a weekly challenge in the game's JSON format (`towerBuild` as written
by `-save`, the target `leakPercent`, the player's `displayName` and `rating`, and
`mercenariesReceived`). The player in slot 1 then plays the official Challenge rules: predefined
towers, ten minutes on the challenge wave, wave clearing 2 s after any leak, attempts scored
against the challenge and the build reset after each attempt. Barracks, king upgrades, town and
rerolls are disabled and greyed out on the HUD. `-loadbest` displays the game's best attempt.
`-skip` (the **Reset wave** button) ends the current attempt without a score. Scores remain
within the game that produced them.

```python
@modes.mode(
    "open_book", title="Open book", subtitle="All seen, Masterminds only."
)
def setup(game):
    game.lanes[1].human()
    game.lanes[5].bot(modes.bots.basic())
    game.arcade_modes = ["all_visible", "mastermind"]
```

## Systems

Each system has an `enabled` switch (`game.<system>.enabled`), enabled by default. Change it at
any time from server scope.

| System | When disabled |
|---|---|
| `economy` | no income, no bounty, no mythium gathered |
| `building` | placing and upgrading fighters is blocked |
| `waves` | no waves spawn, and each build phase ends as if its wave were cleared |
| `movement` | units stand where they are |
| `combat` | nobody attacks |
| `mercenaries` | hiring is refused |
| `spells` | no legion spell is offered |
| `notices` | no banners, pings or music |
| `bots` | bots do nothing |
| `gates` | no corridor gates spawn (2v2 map), so waves move directly to the king |

Disabling `building` or `mercenaries` also greys out the build bar or barracks on every player's
HUD. The server rejects the corresponding actions. A policy handles each action individually and
does not change the HUD.

## Locks

A lock disables a control for a specific player. The server rejects the action, and the player's
HUD greys out the control with the reason. `player.lock(control, reason)` applies a lock, and
`player.unlock(control)` removes it. `player.locks` lists all locked controls and their reasons,
including mode locks, disabled systems, Embargo, PvE and the weekly challenge. Unlocking removes
only the mode's own lock.

| Control | Disables |
|---|---|
| `mercenaries` | the barracks |
| `king_upgrades` | the King's upgrades |
| `town` | workers and every research |
| `rerolls` | the rerolls |
| `selling` | selling and undoing an upgrade |
| `building` | placing and upgrading fighters (the HUD shows the game's own text) |

```python
@modes.on("wave.started")
def no_refunds(ev):
    for player in ev.game.players:
        player.lock("selling", "No refunds during a wave")


@modes.on("wave.ended")
def refunds(ev):
    for player in ev.game.players:
        player.unlock("selling")
```

The HUD updates at the end of the server tick. When a lock blocks an action, the server resends
all control states in case the player's HUD missed an update.

### Cooldowns

`player.cooldown(unit_type, ms, upgrade=True, line=True)` starts a cooldown on a unit line: the base type of
`unit_type` and every type it upgrades into. While the cooldown runs, the server rejects placing
any type of the line, and upgrading into one unless `upgrade` is False. A new cooldown on the same
line replaces the old one. `player.clear_cooldown(unit_type)` ends it, and `player.cooldowns` maps
each cooling line's base type to the milliseconds left. Cooldowns count game time, so they stop
while the game is paused.

With `line=False`, the cooldown covers `unit_type` alone: placing it, and upgrading into it. A
fighter and its upgrade then cool down separately. `player.clear_cooldown(unit_type, line=False)`
ends the cooldown of that type, while `player.clear_cooldown(unit_type)` ends every cooldown of
its line. `player.cooldowns` lists these cooldowns under their own unit type.

On the player's build bar, every button of a cooling line is grayed out, as when the player lacks
gold. A ring on it shows the whole seconds left and loses its arc as they pass. Upgrade buttons
show it too, unless `upgrade` is False. The HUD updates at the end of the server tick, after a
rejected action, and when the player rejoins.

```python
@modes.on("fighter.placed")
def cool_down(ev):
    tier = ev.unit.tier
    ev.game.player(ev.player).cooldown(ev.type, 10000 * tier)
```

### Legion changes

`game.legion_change` is the gold a player pays to change legion during the game. Set it in
`setup`. Defaults to None: players cannot change legion.

```python
def setup(game):
    game.legion_change = 50
```

A **Change legion** button replaces Reroll on the bottom bar and opens the legion menu while the
game continues. The gold is taken when the player picks another legion. Picking the same legion
again is free and changes nothing. Mastermind is the exception: each pick draws six new fighters
for the same price. Placed fighters stay on the field. The cooldowns of fighters that leave the
build bar end. The new legion gives no income.

Mastermind has no playstyles in these games. To remove the playstyles from other modes, set
`game.mastermind_playstyles = False` in `setup`: picking Mastermind then fills the build bar with
six fighters of its draw. This also applies to bots.

## Unit spells

`game.unit_spell(key, cast, title=..., text=..., image=..., gold=...)` sells a spell on
fighters. When a player selects a living fighter of their side, the spell appears on the bottom
bar with its price on the icon and a tooltip in the game's style. For the player's own fighter, it
appears next to the upgrades and the Sell button. For a teammate's fighter, the bar shows only the
spells. A click casts it on the selected fighter. Other units, such as kings and mercenaries, have
no unit spells. A mode has at most 6.

```python
def heal(player, unit):
    unit.life = unit.max_life


def hurt(player, unit):
    return unit.life < unit.max_life


@modes.mode("medic", title="Medic", subtitle="Buy health for fighters.")
def setup(game):
    game.lanes[1].human()
    game.unit_spell(
        "heal", heal, title="Full health",
        text="Restores all health.",
        image="icons/Stimpack.png", gold=50, ready=hurt,
    )
```

The icon is grayed out while the player cannot pay or while `ready` returns False, and the server
rejects the cast in the same cases. The player pays once `cast` returns. Return False from `cast` to
cancel it, which then costs nothing.

## Policies

A policy replaces a single server rule with a function, for example `game.combat.damage = fn`.
Return `None` from the function to use the official rule for that case, or set the policy itself
to `None` to restore the official rule entirely. Unit arguments are server-side units, and
player arguments are `Player` objects.

| System | Policy | Arguments | Answer |
|---|---|---|---|
| economy | `income` | player, default income | gold paid when the wave is cleared |
| economy | `bounty` | dead unit, killer, default bounty | gold awarded for the kill |
| economy | `mythium_rate` | player, default gathering rate | worker gathering rate (1 is the default) |
| economy | `workers` | player, default number of workers | how many workers one trained worker counts as |
| building | `can_build` | player, unit type, x, z | whether the unit can be placed there (`True` bypasses lane and grid restrictions) |
| building | `cost` | player, unit type, default gold cost | placement cost |
| building | `sell_value` | player, unit sold, default gold | gold the sale pays, taken with the unit's life at the time of sale. The Sell tooltip shows this price, or the sum for several selected fighters. Set `game.building.sell_text` to replace the tooltip's text |
| waves | `units` | wave, lane | unit types that spawn in the lane, in order |
| waves | `build_seconds` | wave, default build seconds | duration of the preceding build phase |
| waves | `next_wave` | cleared wave, default next wave | next wave number, or 0 to end the game with a player victory |
| movement | `route` | unit | waypoints replacing the lane's default route |
| movement | `warps` | lane | whether fighters warp to the catch area after clearing the wave (False: stay in place) |
| combat | `damage` | attacker, target, the damage | the damage dealt |
| combat | `target` | unit, candidate targets | target to attack |
| mercenaries | `stock` | player, mercenary type, its stock | how many can be hired now |
| mercenaries | `delivery` | player, default destination lane | destination lane for the mercenary, or `modes.NO_DELIVERY` to send it nowhere (the hire still pays its income) |
| spells | `offer` | player, default legion spell choices | replacement spell choices |
| notices | `leaks` | lane | whether players see the lane's leak notice and its ping (default: yes). The leak itself still counts |
| notices | `clears` | lane | whether players see the lane's clear notice and its ping (default: yes) |
| notices | `versus` | none | whether players see the versus screen after wave 1 spawns (default: yes) |
| gates | `holds` | unit | whether the gate waits for the unit and releases it when opening (default: all wave units not controlled or routed by the mode) |
| gates | `opens` | side (`west`, `east`), units held by the gate | whether the gate opens now (default: once all those units pass the top of the corridor) |
| gates | `damage_share` | wave | the share of its damage that each unit spawned or sent with the wave deals to a gate (default: 1). Called once per wave, when the wave spawns. Damage to other targets does not change |
| bots | `target_value` | flexible bot's player, wave, default target value | the fighter value it builds toward |
| bots | `king_upgrade` | flexible bot's player, king upgrades it can pay (`attack`, `regen`, `spell`) | the upgrade it buys, or `None` for none (replaces its King Regen rule) |
| bots | `sends` | flexible bot's player, mercenary types it can hire | the types it hires, in order (replaces its own sends) |
| bots | `plan` | flexible bot's player, its plan as `{"places": [[type, x, z]], "upgrades": [[unit id, type]], "workers": n}` | the plan to carry out, in the same form |

A policy that references a nonexistent wave number or lane stops the mode.

## Continuous play

Set `game.waves.interval` in `setup` to a number of milliseconds to replace the build and fight
phases with a wave clock. A wave then spawns every interval, whatever is still alive.

```python
@modes.mode("onrush", title="Onrush", subtitle="A wave every 30 seconds.")
def setup(game):
    game.lanes[1].human()
    game.waves.interval = 30000
```

- Wave 1 spawns when every human player is ready, or when the first interval ends. An idle lane
  is not waited for.
- The top bar counts down to the next spawn.
- The building grid and the build bar stay as in a build phase during the fight.
- Every worker gathers in full. Leaks never slow them down, and the game's bonus for a side with
  fewer players does not apply.
- Income is paid at each spawn, through the `income` policy and the `player.income` event, and
  the kings level up as they do after each wave.
- Past the map's last wave, the sudden death period begins and its waves keep coming.
- `wave.started` fires at each spawn. `wave.ended` fires when the last unit of that wave is gone,
  so waves can end in any order.
- A placed fighter fights at once, from where it was placed, and its tower is never shown. A
  fighter that dies does not return: its tower is removed, and its value and food are subtracted
  from the player's. Hired mercenaries are sent at the next tick.
- A lane leaks when a wave's last unit has left it and at least one of them went past its end.
  While one is still on the lane, a new fighter can hold it back. After a leak, the lane's next
  leak counts once a fighter has been placed on the lane again.
- Workers gather mythium from the first spawn on. Players can hire mercenaries and buy king
  upgrades at any time, and queued ones are bought as soon as they are affordable.
- When a player selects one of their fighters, the bottom bar shows its upgrades and Sell button,
  as in a build phase.
- Players can sell one or several selected fighters at any time. A sale pays the fighter's whole value, or what the
  `sell_value` policy answers. An upgrade cannot be undone.
- The `build_seconds` and `next_wave` policies apply only to the official cycle.

While the game runs, you can change the interval but cannot switch between the two kinds of play.
The next wave then spawns one interval after the last one, or at once if that time has passed.

## Server events

`modes.on(event, pre=False, priority=0, **fields)` registers a server event handler. `ev.game`
references the game. Pre handlers can edit editable fields or cancel the event. Field values
filter matching events just like [`@on`](events-guide.md#only-some-dispatches):
`@modes.on("lane.cleared", lane=1)` runs only for lane 1.

| Event | Fields | Pre |
|---|---|---|
| `game.started` | | |
| `game.ended` | `won_side` (`west`, `east`), `reason` | |
| `game.tick` | `tick`, the server clock in milliseconds | |
| `wave.started` | `wave` | |
| `wave.ended` | `wave` | |
| `unit.spawned` | `unit`, `type`, `owner`, `lane` | |
| `unit.died` | `unit`, `killer` | |
| `unit.damaged` | `unit`, `source`, `damage` (editable) | yes, cancellable |
| `unit.attacking` | `unit`, `target`: a unit is about to attack a new target | yes, cancellable |
| `player.income` | `player`, `amount` (editable) | yes |
| `lane.leaked` | `lane`, `wave`, `percent`: once per wave, when all the lane's fighters die (in [continuous play](#continuous-play), when the wave has left the lane) | |
| `wave.leaked` | `lane`, `wave`, `unit`, `percent`: once per wave, when the first wave unit passes the lane's end, even if fighters are still alive | |
| `lane.cleared` | `lane`, `wave`: once per wave, when the lane's fighters kill its last wave unit without leaking | |
| `wave.spawned` | `lane`, `wave`, `units` (the unit IDs in spawn order): once per wave and lane, when the lane's last wave unit has spawned | |
| `lane.reset` | `lane`: after a wave ends, when the lane's fighters stand at their towers again | |
| `fighter.placed` | `unit`, `tower`, `player`, `type`, `area` (the index in the lane's build areas, or -1 for the lane itself): when a player places a fighter. In continuous play `unit` is the live fighter, otherwise the tower. Its fields can be read immediately. A live fighter accepts changes and orders once it joins the field 200 ms later (`unit.spawned`) | |
| `fighter.upgraded` | `unit`, `tower`, `player`, `type`, `from_type`: when a player upgrades a fighter | |
| `mode.message` | `message`, `data` (decoded), `sender` (the sending player): a message sent by the mode's client code using `modes.tell(name, data)`, delivered on the next tick. `modes.heard(name)` handles messages with a specific name | |
| `gate.opened` | `side`, `reason` (`wave`, `mode` or `broken`) | |
| `gate.damaged` | `side`, `life`: each hit on a gate given health by the mode, with its remaining health | |
| `mercenary.hired` | `player`, `type`: when a player or bot hires a mercenary | |
| `king.upgraded` | `player`, `side`, `upgrade` (`attack`, `regen` or `spell`), `stacks` (the king's count of that upgrade, this one included): when a player buys a king upgrade | |
| `unit.order_done` | `unit`, `order` (`move` or `attack`): a move order (`order_move`, `order_route`) reaches its final point, or the target of an `order_attack` disappears. A new order or `controlled = False` cancels the previous order without raising this event | |
| `unit.targeted` | `unit`, `target`: the unit starts moving toward or attacking a different target, chosen by its AI or set by an order. `target` is None when the unit no longer has a target | |

`game.tick` and `unit.damaged` are raised only while a handler is subscribed.

Cancelling `unit.attacking` prevents only the current attack. The unit keeps its target, so the
event fires again on the next server tick (every 100 ms) while that target remains its preferred
target. To prevent a unit from attacking a particular target, call `unit.ignore(target)`. It
selects another target and does not raise attack events for the ignored pair. The
[`target`](#policies) policy selects among all candidates instead.

## The game

| Member | |
|---|---|
| `game.lanes[slot]` | the lanes, set in `setup`. Build areas and leak regions can also change while the game runs |
| `game.players` | the player in each lane: `slot`, `gold`, `mythium`, `income`, `workers`, `supply_cap` (settable and immediately visible), `value` |
| `game.player(slot)` | the player in that slot, or None |
| `game.units(owner=, lane=, type=)` | living units matching the filters |
| `game.unit(id)` | the unit with that id while it lives, else None |
| `game.wave`, `game.tick` | the wave, the server clock in milliseconds |
| `game.random(n)`, `game.random_float()` | the game's seeded random number stream |
| `game.after(ms, fn)`, `game.every(ms, fn)`, `game.cancel(timer)` | timers using the server clock. Timers do not run after the game ends |
| `game.start_wave()` | starts the wave in one second, like `-start` but without awarding mythium. Does nothing outside the build phase. With manual waves, it is the only way a wave starts |
| `game.waves.manual = True` | each build phase waits until `game.start_wave()`. The players' Ready and `-start` start nothing, and the top bar's timer stands still. A cleared wave comes again unless the `next_wave` policy names another |
| `game.clear_wave(lane)` | removes the lane's wave units and their summons without awarding bounty, as `-skip` does for every lane. Does nothing when the lane has no wave units |
| `game.end(won=True)` | ends the game immediately in victory or defeat for the players. To add a line under the end screen title, tell the players and call [`ui.end_line`][proleak.ui.end_line] in the client scope |
| `game.pause()` | pauses the game. The player's pause key or button resumes it. Mode handlers and timers do not run while paused |
| `game.speed` | game seconds per real second. Set it above 0 and up to 8 to slow down or speed up the game, overriding its battle speed increases. Set it to None to restore the game's speed. A mode keeps its wave 1 battle speed until the end of the fight (the official game doubles it after 65 s). Timers use game time: with `game.speed = 0.25`, `game.after(1000, ...)` waits 4 s |
| `game.spawn(type, owner, x, z)` | spawns a unit that stays in place until ordered and attacks enemies in range |
| `game.send(type, lane, x=None, z=None, fight=True)` | spawns a unit on the side attacking `lane`. It follows the lane's wave route from its spawn or a point on that route |
| `game.waves.dps(wave)` | the damage one lane's units of the wave deal per second. During sudden death, the last wave includes the attack speed its units have gained |
| `game.gate(side)` | a corridor gate, `west` or `east` (see below) |
| `game.tell(slot, name, data)` | sends a message to the mode's client code for the player in that slot (on this computer or a friend's). Their plugin receives `mode.told` with `ev.message` and decoded `ev.data`. `modes.tell` sends messages back, and the server's `mode.message` identifies the sending player in `ev.sender` |
| `game.king(side)` | the `west` or `east` king as a unit. It can `learn` any of `modes.KING_SPELLS` and `cast` them, using the same mana costs and cooldowns as the automatic king. `spell_ready_in(spell)` returns the wait in ms. Casting turns the king toward its target and plays the caster effect. `area` sets the spell's reach in map units. Casting an enemy-targeted spell at a point without a target misses: the missile travels to that point and hits nothing (Judgment's missile also travels to the center of its point). The king stays in place whether `controlled` or not. A `controlled` king casts Giant Slayer once per attack interval rather than applying it to every hit |
| `game.king_facing(side, degrees)` | in `setup`: sets the initial facing of the `west` or `east` king (90 faces up the 2v2 corridor, and the map's default of 270 faces down it). Modes retain both kings, even if one team has no players, so the end screen can play the losing king's death |
| `game.effect(effect, x, z)` | plays one of the map's effects (an id such as `teleport_effect_id`) at a map point, for every player |
| `game.load_build(build)` | loads a saved build (the game's `-save` text, or a weekly challenge winner's `towerBuild`) onto the player's lane |
| `game.monument(slot, flag, unit_type, pedestal="")` | sets the monument on a lane flag (1 to 10) in place of the player's card. Use a unit type, `""` for a bare flag, or None to restore the player's card. The pedestal is `""`, `silver`, `gold`, `platinum` or `ruby` |

A unit has `id`, `type`, `owner`, `lane`, `x`, `z`, `alive`, `life` (settable), `is_fighter`
(whether a builder placed it), `line` (the base type of its upgrade line), `tier` (its line's tier
on the build bar, 1 to 6, or 0 for other units), `spawn_index` (a wave unit's place in its wave
on its lane, from 0, or None for other units), `home` (a placed fighter's spot as `(x, z)`, or
None), `tower` (a placed fighter's tower ID, or None) and `regen` (a king's healing per second
from King Regen, as the shares of its whole and missing health, or None for other units), plus
these members:

- `controlled = True`: the mode controls the unit. It stops, leaves its route and attacks only
  when ordered. `controlled = False` restores its AI, which selects targets and resumes a wave
  unit's route from its current position.
- `ai_choice`: the current decision of the unit's AI, even when controlled. Returns
  `{"target": unit, "x": ..., "z": ...}` with the enemy it would attack and that enemy's
  position, or `target` None and the next point on its route. Returns None if the unit is dead
  or has neither option.
- `fights = False`: the unit does not acquire targets automatically, but still follows its route
  and orders. Combine this with `controlled`, `spawn` and `send` to make units stand still,
  stand and fight, follow a lane or follow a lane and fight.
- `sprint(on=True)`: enable or disable the game's sprint buff and speed.
- `search_range`: how far the unit searches for targets, in map units. Setting it overrides the
  unit's own range until it is set again. Set it to None to restore the unit's own range. The
  game also changes it: a leak shortens the search range of the leaking wave's units, and an
  opening gate restores it.
- `order_move(x, z)`, `order_route(x, z)`, `order_attack(unit)`: `order_move` moves in a
  straight line, `order_route` follows the wave route of the unit's lane (exiting at the lane's
  end without crossing walls, or back up toward the spawn for a point above the unit), and
  `order_attack` attacks a unit. An attack order removes any
  ignore for that target. Pass `release=True` to take the unit for that order only: its AI
  takes it back after `unit.order_done`. Pass `avoid_walls=True` to `order_move` or
  `order_attack` to walk around the map's walls.
- `value` and `lowest_life_share`: the gold spent on a placed fighter (upgrades included), and the
  lowest share of its maximum health the unit has ever had.
- `ignore(unit)`, `unignore(unit)`: prevent the unit from automatically targeting another unit,
  immediately dropping it as a target if necessary, or remove that restriction. The ignore
  applies to that unit instance only, even if its ID is reused later.
- `kill()`: kill the unit immediately without awarding its bounty.
- `face(x, z)`: turn the unit toward a map point, as it would toward a target.
- `teleport(x, z)`: move the unit instantly to a map point and resume from there.
- `add_buff(buff, seconds)`: apply one stack of a map buff for the specified duration, like an
  ability (`stunned_buff_id` stuns).
- `max_life` and `max_mana`. `max_mana` is settable and caps current mana. Setting `mana` above
  it clamps the value, and king attacks refill mana up to that limit.
- `enemies_in_range()`: enemies the unit can hit from its current position, nearest first.
- `is_enemy_of(other)`.
- `animate(name)`: play a game animation (`Spell`, `Attack`, `Idle`, `Forward`, `Breathe`,
  `Burrow`, `Unburrow`) as a cast or attack would.
- `steer(x, z, velocity_x, velocity_z)`, `speed`: update a controlled unit's position based on
  movement on the player's client. The server rejects movement that exceeds the unit's `speed`
  since the previous step or crosses into a wall, restoring the previous position on the client.

## Regions

`game.region(name)` returns a named rectangular map region (`left`, `bottom`, `right`, `top`,
`centre`, `contains(x, z)`), or None. Available names include `Spawn1` to `Spawn8`, `Lane1` to
`Lane8`, `LKing` and `RKing` (king areas) and, on the 2v2 map, `LCorridorVisibility` and
`RCorridorVisibility` (the king area and corridor up to its gate).

## Zones

Set `game.combat.zones = True` to bind fights to areas. The map is split into zones:

- each lane (`lane:1` to `lane:8`)
- on the 2v2 map, each corridor from its king up to the corridor top (`corridor:west`, `corridor:east`)
- on the classic map, each middle shared by two lanes (`middle:1` for lanes 1 and 2)
- each build area outside those (`area:1:0` for lane 1's first area)
- the rest of the map (`open`)

A fighter belongs to the zone of the spot where it was placed. The waves' units belong to the zone
they stand in. Units fight only units of their own zone, so a wave that has left a lane and a
fighter placed there later ignore each other. A fighter placed while the wave is in its zone is
fought, and in continuous play every unit in sight of it looks for a target again at once. A unit
gives up a target that leaves its zone, unless the target is still in attack range or attacks it.
Across a [corridor gate](#corridor-gates) with health, only ranged units fight, and only targets in
their attack range.
When no enemy is left in its zone, a fighter walks back to its spot. The map's own moves (antistuck
and the catch area by the king) leave these fighters where they stand. Kings, gates, units the mode
controls and units with `unit.zoned = False` fight in any zone. The setting applies immediately.

- `game.zone_of(x, z)` returns the zone at a map point.
- `game.enemies_in(zone, side)` counts the waves' units attacking the `west` or `east` side that
  stand in a zone. Use it to heal fighters only while their zone is clear.

```python
@modes.mode("held", title="Held", subtitle="Fighters hold their ground.")
def setup(game):
    game.lanes[1].human()
    game.combat.zones = True
```

## Corridor gates

On the 2v2 map, each side's wave waits behind a gate at the bottom of its corridor. By default,
the gate opens after the wave passes the top of the corridor, and closes when the next wave
arrives. A mode can change this behavior through the `gates` system and its policies, or control
a gate directly:

- `gate.x`, `gate.z`: the gate's position.
- `gate.is_open`, `gate.open()`, `gate.close()`.
- `gate.life = 500` on a closed gate: the gate becomes an armored target for the waiting wave,
  without an attack, and opens when its health reaches zero. A gate with health ignores the
  default opening rule, but the `opens` policy and `gate.open()` can still open it.
- `gate.max_life`: the gate's maximum health, also set by `gate.life` until you set `max_life`
  yourself. From then on, `gate.life` is capped at `max_life`, so raising the health of a damaged
  gate heals it. The maximum is kept while the gate is open.
- `gate.close(life=100)` closes an open gate with that health. Units already below the gate
  continue to their king.
- `gate.armor = "immaterial"` sets the gate's armor type: `immaterial`, `swift`, `natural`, `arcane`
  or `fortified` (the default).
- `gate.attackers` returns the units attacking the gate.

In continuous play, a wave never closes a gate. A gate that opens stays open until the mode closes
it.

```python
@modes.on("wave.started")
def sturdy_gates(ev):
    for side in ("west", "east"):
        ev.game.gate(side).life = 400
```

`game.waves.dps(wave)` returns the damage one lane's units of a wave deal per second. Use it with the
`damage_share` policy to make a gate last as long against every wave:

```python
@modes.mode("steady-gate", title="Steady gate", subtitle="It holds 10 s.",
            map="legiontd2_2v2")
def setup(game):
    game.lanes[1].human()
    waves = game.waves
    game.gates.damage_share = lambda wave: waves.dps(1) / waves.dps(wave)


@modes.on("game.started")
def ten_seconds(ev):
    gate = ev.game.gate("west")
    gate.armor = "immaterial"
    gate.life = ev.game.waves.dps(1) * 10
```

## Randomness and time

!!! tip "Use the game's clock and dice"

    Use `game.random`, `game.after`, `game.every` and `game.tick` instead of Python's `random`
    and `time` modules. They use the game's seed and clock, so replaying the same commands
    produces the same result. A recording captures exactly what the mode does.

## Chat commands

The server handles the game's chat commands, which start with `-` and are case insensitive (such
as `-gold 500`). Cheat commands require debug mode. The mode controls it through
`game.commands.cheats`:

| Value | Debug mode |
|---|---|
| `"off"` | always disabled: `-debug` is rejected, and cheat commands tell players that debug mode is off |
| `"debug"` (the default) | once a player types `-debug`, for the rest of the game, as in an official custom game |
| `"on"` | from the start |

`game.commands.allow(fn)` controls who can cheat and use `-debug`. `fn` receives each `Player`
and returns True or False. `game.commands.disable(name)` disables a command (it behaves like an
unknown command), and `enable(name)` restores it. Standard local games enable cheats only in the
sandbox. Mode games never play as the sandbox, even when cheats are enabled for local games: they
start with the usual gold, mythium and build time. The game's Codex omits `-ratings`, `-next`,
`-info` and the type and wave kind commands, but the server still supports them.

| Command | Cheat | What it does |
|---|---|---|
| `-debug` | | enables debug mode if the mode allows that player to use it |
| `-ready` | | votes to start wave 1 early |
| `-ff` | | votes to forfeit |
| `-abandon` | | leaves the game in defeat |
| `-keep 1 2 3 4 5 6` | | keeps the specified fighters from a Mastermind roll |
| `-kills`, `-dps`, `-lifetime` | | during the build phase, displays each fighter's total kills, DPS in the last fight or survival time above it, at most once every 8 s |
| `-loadbest` | | in a weekly challenge, shows the best attempt of the game |
| `-skip` | | in a weekly challenge, once the wave is in progress, clears it without a score |
| `-save`, `-saveplayer X` | | copies the player's build (or player X's, with opponents available only outside the build phase) to the clipboard: towers and stacks, rolls, legion spell, champion, gold, mythium and wave |
| `-load`, `-reload` | while debug mode is on | in the build phase, replaces the player's fighters with the build on the clipboard (or the last one copied), its stacks, rolls, wave, gold, mythium, legion spell and champion |
| `-ratings` | | reports that the command is disabled, like the official game |
| `-next`, `-info X` | | displays the next wave or wave X: its units, health, types, gold, total gold and recommended value |
| `-pierce` (or `-piercing`), `-impact`, `-magic`, `-pure` | | shows damage modifiers against each defense type and waves using the specified attack type |
| `-immaterial`, `-swift`, `-natural`, `-arcane`, `-fortified` | | shows damage modifiers from each attack type and waves using the specified defense type |
| `-ranged`, `-air` (or `-flying`), `-boss`, `-miniboss` | | lists the waves of that kind |
| `-builder X` | yes, once a legion is picked | picks legion X |
| `-greedisgood` | yes | +10000 gold and mythium, supply cap set to the sandbox cap |
| `-gold X`, `-mythium X`, `-income X` | yes | sets the player's gold, mythium or income to X |
| `-goldall X`, `-mythiumall X` | yes | sets every player's gold or mythium to X |
| `-supply X` | yes | sets the supply cap to X, up to the sandbox cap |
| `-workers X` | yes | sets the player's workers to X |
| `-nodouble` | yes | switches double workers on or off (each town trains a double worker once wave 15 is cleared) |
| `-wave X` | yes | sets the wave to X |
| `-start` | yes | starts the wave in one second. After wave 1, if the build timer has less than its full duration remaining, each player first receives the mythium their workers would have gathered during the skipped time |
| `-clear` | yes | clears the wave, once it has finished spawning |
| `-clearwest`, `-cleareast` | yes | clears one side's wave at any time: its fighters warp to their catch area and its gate opens |
| `-win`, `-lose` | yes | sends thirty Dire Toads at the east king or the west one |
| `-heal` | yes | fully restores both kings' health and mana |
| `-healwest`, `-healeast` | yes | fully restores one king's health |
| `-autoheal` | yes | toggles automatic full healing when a king is about to die |
| `-smite X` | yes | sets the selected unit's health to X percent (0 kills it without awarding a bounty) |
| `-powerup` | yes | offers every legion spell at any time, and the player may pick again |
| `-maphack` | yes | shows the whole map for the rest of the game |
| `-mana X` | yes | sets the selected unit's mana to X percent |
| `-lockwave` | yes | repeats the wave with the same sends and resources until used again |
| `-sethp X`, `-setdamage X` | yes | sets the selected unit's maximum and current health, or its base damage, to X |
| `-setaspd X` | yes | sets the selected unit's attack rate multiplier to X |
| `-stacks X` | yes | sets the selected fighter's stacks to X: a Hydra's, Sakura's or Nekomata's buff stacks, a Kingpin's mana, a Mud Man's or Golem's harden (1 active, -1 recovering) |
| `-playback X` | yes | sets game speed to X (0 pauses, up to 100). Battles still increase speed in steps to their own rate, and subsequent build phases keep the resulting speed |
| `-blitz` | yes | turns Blitz on from the next wave's start or end (wave 1 included) |
| `-eg` | yes | offers the Extra Gold choice again |
| `-bigbattle` | yes | each player builds the same 36 fighters on their lane, with 99999 gold |
| `-mob` | yes | twenty crabs of the west waves appear at random by the player's king |
| `-disablecoop X` | yes | disables coop mode (one team is empty) for the rest of the game, regardless of X |

## Budgets and faults

All server code in a single tick shares the plugin's handler budget (50 ms by default,
configurable through `plugin_handler_ms` or its `budgets` entry in [settings](settings.md)). A
tick that exceeds it still finishes and logs a warning identifying the last code executed, at
most once every 10 s of game time. A handler, policy or timer that runs for 5 s is stopped and
causes a fault. `setup` is stopped after 10 s, and the game does not start.

!!! danger "A fault ends the game"

    If a mode raises an exception, is stopped as described above, or its
    plugin unloads (disabled or reloaded), it stops immediately. The game ends and displays the
    reason on screen and in the log.
