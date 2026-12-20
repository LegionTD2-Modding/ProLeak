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
| `closed()` | removes the lane |

Lanes not configured in `setup` are closed. `local_teams` applies only to standard local games.
Only teams with players have kings. Lanes cannot change after the game starts.

### Seating the lobby

Use `seat=` to place the [ProLeak lobby](local-games.md#playing-with-friends) on lanes. ProLeak
calls the function with a `modes.Lobby` each time the lobby changes, and once more as the game
starts. It returns a dict of lane (1 to 8) to player or bot, or `modes.refuse(reason)`. A refused
mode has a greyed card, with the reason in its tooltip. Lanes left out are closed, and each player
must have exactly one lane. ProLeak sets these lanes before `setup` runs. `setup` can read them
with `game.lanes[slot].kind` but cannot change them.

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
| building | `can_build` | player, unit type, x, z | whether the unit can be placed there (`True` bypasses lane and grid restrictions) |
| building | `cost` | player, unit type, default gold cost | placement cost |
| waves | `units` | wave, lane | unit types that spawn in the lane, in order |
| waves | `build_seconds` | wave, default build seconds | duration of the preceding build phase |
| waves | `next_wave` | cleared wave, default next wave | next wave number, or 0 to end the game with a player victory |
| movement | `route` | unit | waypoints replacing the lane's default route |
| movement | `warps` | lane | whether fighters warp to the catch area after clearing the wave (False: stay in place) |
| combat | `damage` | attacker, target, the damage | the damage dealt |
| combat | `target` | unit, candidate targets | target to attack |
| mercenaries | `stock` | player, mercenary type, its stock | how many can be hired now |
| mercenaries | `delivery` | player, default destination lane | destination lane for the mercenary |
| spells | `offer` | player, default legion spell choices | replacement spell choices |
| gates | `holds` | unit | whether the gate waits for the unit and releases it when opening (default: all wave units not controlled or routed by the mode) |
| gates | `opens` | side (`west`, `east`), units held by the gate | whether the gate opens now (default: once all those units pass the top of the corridor) |

A policy that references a nonexistent wave number or lane stops the mode.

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
| `lane.leaked` | `lane`, `wave`, `percent`: once per wave, when all the lane's fighters die | |
| `wave.leaked` | `lane`, `wave`, `unit`, `percent`: once per wave, when the first wave unit passes the lane's end, even if fighters are still alive | |
| `lane.cleared` | `lane`, `wave`: once per wave, when the lane's fighters kill its last wave unit without leaking | |
| `mode.message` | `message`, `data` (decoded), `sender` (the sending player): a message sent by the mode's client code using `modes.tell(name, data)`, delivered on the next tick. `modes.heard(name)` handles messages with a specific name | |
| `gate.opened` | `side`, `reason` (`wave`, `mode` or `broken`) | |
| `gate.damaged` | `side`, `life`: each hit on a gate given health by the mode, with its remaining health | |
| `unit.order_done` | `unit`, `order` (`move` or `attack`): a move order (`order_move`, `order_route`) reaches its final point, or the target of an `order_attack` disappears. A new order or `controlled = False` cancels the previous order without raising this event | |

`game.tick` and `unit.damaged` are raised only while a handler is subscribed.

Cancelling `unit.attacking` prevents only the current attack. The unit keeps its target, so the
event fires again on the next server tick (every 100 ms) while that target remains its preferred
target. To prevent a unit from attacking a particular target, call `unit.ignore(target)`. It
selects another target and does not raise attack events for the ignored pair. The
[`target`](#policies) policy selects among all candidates instead.

## The game

| Member | |
|---|---|
| `game.lanes[slot]` | the lanes, set in `setup` |
| `game.players` | the player in each lane: `slot`, `gold`, `mythium`, `income`, `workers` (settable and immediately visible), `value` |
| `game.player(slot)` | the player in that slot, or None |
| `game.units(owner=, lane=, type=)` | living units matching the filters |
| `game.unit(id)` | the unit with that id while it lives, else None |
| `game.wave`, `game.tick` | the wave, the server clock in milliseconds |
| `game.random(n)`, `game.random_float()` | the game's seeded random number stream |
| `game.after(ms, fn)`, `game.every(ms, fn)`, `game.cancel(timer)` | timers using the server clock. Timers do not run after the game ends |
| `game.start_wave()` | starts the wave in one second, like `-start` but without awarding mythium. Does nothing outside the build phase |
| `game.end(won=True)` | ends the game immediately in victory or defeat for the players |
| `game.pause()` | pauses the game. The player's pause key or button resumes it. Mode handlers and timers do not run while paused |
| `game.speed` | game seconds per real second. Set it above 0 and up to 8 to slow down or speed up the game, overriding its battle speed increases. Set it to None to restore the game's speed. A mode keeps its wave 1 battle speed until the end of the fight (the official game doubles it after 65 s). Timers use game time: with `game.speed = 0.25`, `game.after(1000, ...)` waits 4 s |
| `game.spawn(type, owner, x, z)` | spawns a unit that stays in place until ordered and attacks enemies in range |
| `game.send(type, lane, x=None, z=None, fight=True)` | spawns a unit on the side attacking `lane`. It follows the lane's wave route from its spawn or a point on that route |
| `game.gate(side)` | a corridor gate, `west` or `east` (see below) |
| `game.tell(slot, name, data)` | sends a message to the mode's client code for the player in that slot (on this computer or a friend's). Their plugin receives `mode.told` with `ev.message` and decoded `ev.data`. `modes.tell` sends messages back, and the server's `mode.message` identifies the sending player in `ev.sender` |
| `game.king(side)` | the `west` or `east` king as a unit. It can `learn` any of `modes.KING_SPELLS` and `cast` them, using the same mana costs and cooldowns as the automatic king. `spell_ready_in(spell)` returns the wait in ms. Casting turns the king toward its target and plays the caster effect. `area` sets the spell's reach in map units. Casting an enemy-targeted spell at a point without a target misses: the missile travels to that point and hits nothing (Judgment's missile also travels to the center of its point). The king stays in place whether `controlled` or not. A `controlled` king casts Giant Slayer once per attack interval rather than applying it to every hit |
| `game.king_facing(side, degrees)` | in `setup`: sets the initial facing of the `west` or `east` king (90 faces up the 2v2 corridor, and the map's default of 270 faces down it). Modes retain both kings, even if one team has no players, so the end screen can play the losing king's death |
| `game.effect(effect, x, z)` | plays one of the map's effects (an id such as `teleport_effect_id`) at a map point, for every player |
| `game.load_build(build)` | loads a saved build (the game's `-save` text, or a weekly challenge winner's `towerBuild`) onto the player's lane |
| `game.monument(slot, flag, unit_type, pedestal="")` | sets the monument on a lane flag (1 to 10) in place of the player's card. Use a unit type, `""` for a bare flag, or None to restore the player's card. The pedestal is `""`, `silver`, `gold`, `platinum` or `ruby` |

A unit has `id`, `type`, `owner`, `lane`, `x`, `z`, `alive`, `life` (settable) and `is_fighter`
(whether a builder placed it), plus these members:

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
- `order_move(x, z)`, `order_route(x, z)`, `order_attack(unit)`: `order_move` moves in a
  straight line, `order_route` follows the wave route of the unit's lane (exiting at the lane's
  end without crossing walls), and `order_attack` attacks a unit. An attack order removes any
  ignore for that target.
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

```python
@modes.on("wave.started")
def sturdy_gates(ev):
    for side in ("west", "east"):
        ev.game.gate(side).life = 400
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
| `"off"` (the default) | always disabled: `-debug` is rejected, and cheat commands tell players that debug mode is off |
| `"debug"` | once a player types `-debug`, for the rest of the game, as in an official custom game |
| `"on"` | from the start |

`game.commands.allow(fn)` controls who can cheat and use `-debug`. `fn` receives each `Player`
and returns True or False. `game.commands.disable(name)` disables a command (it behaves like an
unknown command), and `enable(name)` restores it. Standard local games enable cheats only in the
sandbox. The game's Codex omits `-ratings`, `-next`, `-info` and the type and wave kind
commands, but the server still supports them.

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

Each handler, policy and timer uses the plugin's handler budget (50 ms by default, configurable
through `plugin_handler_ms` or its `budgets` entry in [settings](settings.md)). All server code
in a single tick also shares that budget. A tick that exceeds it logs a warning identifying the
last code executed. Three such ticks within 10 s of game time, or any single tick exceeding 1 s,
cause a fault.

!!! danger "A fault ends the game"

    If a mode raises an exception, exceeds its handler or tick budget as described above, or its
    plugin unloads (disabled or reloaded), it stops immediately. The game ends and displays the
    reason on screen and in the log.
