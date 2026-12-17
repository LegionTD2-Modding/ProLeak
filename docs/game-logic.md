---
icon: material/function-variant
---

# Game logic

How Legion TD 2 calculates displayed values, rewards and game decisions, as of game version
<!-- game-table game -->. Power and MVP scores come from `MvpScore` in `Natives.dll`. Other
rules come from the map's rules in `server_triggers.dll` and its data files. ProLeak's
[local server](local-games.md) implements these rules as described here. Leak shares, hourglass
weights, fixed boss bounties, powerful mercenaries and Mastermind draw tables come from that
game version's files.

## Power score

<!-- game-sources client: MvpScore -->
The power score determines the scoreboard rankings, shutdown bounty and team gold distribution.
The game calculates it at the start of each wave and again when rewards are given.

```python
PowerScore = (
    NetWorth + PowerScoreValueOffset
    - IncomeGainedThisWave
    + 1.25 * (Mythium + MythiumSentForNextWave)
    + IncomeMultiplier
    + ExtraPowerScore
    + ExtraPowerScoreFromMastermind
    + ExtraPowerScoreFromFighters
    + ExtraPowerScoreOnWave[Wave]
    + (25 if Wave == 1 else 0)
    + (0.08 * Gold if Wave == 2 else 0)
    + PlaystyleBias
    + ClassicIncomeBias
)
```

- `NetWorth` is the value of the player's fighters, unspent gold, gold spent on workers and
  `ExtraNetWorth`.
- `IncomeGainedThisWave` is the current income minus the income at the last wave's spawn. It is
  0 on wave 1 and during sudden death.
- `MythiumSentForNextWave` is the mythium already sent to the next wave (on wave 21, the
  mythium sent during wave 21's battle phase).
- `IncomeMultiplier` weights the income at the last wave's spawn by the remaining waves, with a
  lower multiplier in smaller games:

  ```python
  IncomeMultiplier = IncomeAtLastSpawn * (
      3.49 + 0.8 * (1 - math.exp(0.08 * (Wave + 1)))
  ) / Scale
  ```

  | Game | `Scale` |
  |---|---|
  | One against one | 1.1025 |
  | Four against four, all eight seats playing | 1 |
  | Any other (a 2v2, an uneven game) | 1.05 |

- `PlaystyleBias` accounts for Mastermind playstyles whose income changes on wave 10. `BiasWave`
  is the wave number plus one while rewards are being given. The bias changes linearly from
  `BiasWave` 2 to `BiasWave` 11 and remains constant outside that range.

  | Playstyle | At `BiasWave` 2 | At `BiasWave` 11 |
  |---|---|---|
  | Castle | +11 | +108 |
  | Cartel | -10 | -96 |
  | Champion | -3 | -34 |

- `ClassicIncomeBias` subtracts the matchmaking income bonus only when `IncomeMultiplier` is
  above 0. `SpecialModeWaves` is 2 in classic special mode 9 and 0 otherwise:

  ```python
  ClassicIncomeBias = -MatchmakingIncomeBonus * (
      3.49 + 0.403 * (1 - math.exp(0.108 * (Wave + 1)))
      + (Wave - SpecialModeWaves)
  )
  ```

The `IncomeAtLastSpawn` coefficient in `IncomeMultiplier` by wave (orange: 1v1, blue: 4v4,
green: other games):

```mermaid
%%{init: {"xyChart": {"width": 640, "height": 300}, "themeVariables": {"xyChart": {"backgroundColor": "transparent", "plotColorPalette": "#f39321, #3b8fd9, #3fae5a", "titleColor": "#8b95a1", "xAxisLabelColor": "#8b95a1", "xAxisTitleColor": "#8b95a1", "xAxisTickColor": "#8b95a1", "xAxisLineColor": "#8b95a1", "yAxisLabelColor": "#8b95a1", "yAxisTitleColor": "#8b95a1", "yAxisTickColor": "#8b95a1", "yAxisLineColor": "#8b95a1"}}}}%%
xychart-beta
    x-axis "Wave" [1, 3, 5, 7, 9, 11, 13, 15, 17, 19, 21]
    y-axis "Factor" -0.5 --> 3.5
    line [3.04, 2.89, 2.72, 2.52, 2.28, 2.00, 1.67, 1.28, 0.83, 0.30, -0.33]
    line [3.35, 3.19, 3.00, 2.77, 2.51, 2.20, 1.84, 1.41, 0.91, 0.33, -0.36]
    line [3.19, 3.04, 2.85, 2.64, 2.39, 2.10, 1.75, 1.35, 0.87, 0.31, -0.34]
```

## Shutdown bounty

<!-- game-sources rules: Shutdowns, Equalizer; client: MvpScore -->
When a player's lane leaks, the opposing team receives that player's shutdown bounty, at most
once per player per wave. Only players on the leading team have a bounty. Coop games (see
[Recommended value](#recommended-value)) have no shutdown bounties.

A player's shutdown bounty for a wave is calculated from that wave's power scores:

```mermaid
%%{init: {"flowchart": {"padding": 24, "nodeSpacing": 40, "rankSpacing": 40}, "state": {"padding": 16}}}%%
flowchart TD
    A[Power scores of the wave] --> B[Average of each team]
    B --> C{Higher<br/>average}
    C -- ahead --> D["Pot:<br/>abs(AverageLeft - AverageRight)<br/>/ 5.75 * Players"]
    C -- behind --> X[No bounty]
    D --> E["Weight:<br/>max(0, PowerScore - AverageBehind)"]
    E --> F["Pot times the share<br/>of the weights,<br/>down to 25"]
```

1. Calculate the average power score of active players on each team (slots 1 to 4 and 5 to 8).
   The team with the higher average leads (left team on a tie). The other team has no bounties.
   Wave 1 and co-op games (one team empty) have no shutdown bounties.
2. The leading team's bounty pool is `abs(AverageLeft - AverageRight) / 5.75` multiplied by its
   number of active players.
3. Each player on the leading team has a weight of `max(0, PowerScore - AverageBehind)`, where
   `AverageBehind` is the opposing team's average. If the total weight is 0, nobody has a
   bounty.
4. Multiply the pool by the player's share of the total weight, rounded down to a multiple of 25:

   ```python
   Bounty = 25 * math.floor(Pot * Weight[Player] / sum(Weights) / 25)
   ```

Each player on the opposing team receives the following payout:

```python
GoldReceived = round(
    Bounty * ReceivingTeamSize * TeamGoldMultiplier(Receiver)
)
```

The team gold multiplier distributes team gold by power score. It is recalculated whenever a
wave finishes spawning (0.25 until then). On the classic map, the multiplier is 0.33 per player
on a team of 3, 0.5 on a team of 2 and 1 for a solo player. A team of 4 uses:

```python
LowestShare = min(1, max(0.1, LowestPowerScore / TeamPowerScoreSum))
```

| Player | Classic map | 2v2 map |
|---|---|---|
| Richest | `5 / 3 * LowestShare - 1 / 6` | `5 * LowestShare - 2` |
| Poorest | `1.5 - 5 * LowestShare` | `3 - 5 * LowestShare` |
| Others | `5 / 3 * LowestShare - 1 / 6` | 1 |

On the classic map, the richest and poorest players' shares converge to 0.25 as the team becomes
more balanced (orange: richest, blue: poorest):

```mermaid
%%{init: {"xyChart": {"width": 640, "height": 300}, "themeVariables": {"xyChart": {"backgroundColor": "transparent", "plotColorPalette": "#f39321, #3b8fd9", "titleColor": "#8b95a1", "xAxisLabelColor": "#8b95a1", "xAxisTitleColor": "#8b95a1", "xAxisTickColor": "#8b95a1", "xAxisLineColor": "#8b95a1", "yAxisLabelColor": "#8b95a1", "yAxisTitleColor": "#8b95a1", "yAxisTickColor": "#8b95a1", "yAxisLineColor": "#8b95a1"}}}}%%
xychart-beta
    x-axis "LowestShare" [0.10, 0.13, 0.16, 0.19, 0.22, 0.25]
    y-axis "Share" 0 --> 1
    line [0.00, 0.05, 0.10, 0.15, 0.20, 0.25]
    line [1.00, 0.85, 0.70, 0.55, 0.40, 0.25]
```

On the 2v2 map, `LowestShare` has a minimum of 0.4 instead of 0.1. A solo player receives 1. In
a tie, the first player checked receives the richest or poorest share.

The attacker of the player who triggered the shutdown earns a shutdown factor of
`TotalGoldPaid / 1.1 ** (Wave - 1)`, where `TotalGoldPaid` is the gold awarded to the opposing
team. The MVP score sums these factors, excluding the last wave.

## Leak gold

<!-- game-sources rules: EnemyLeaks, EnemyDeath, Equalizer, UpdateGoldBountyRemaining, Globals -->
When a lane leaks, its surviving wave units distribute gold when killed. The wave's map data row
defines the shares:

<!-- game-table leak_shares -->

The fields are `goldbountyleakleakerpercent`, `leakpercent1v1`, `goldbountyleakkillpercent` and
`goldbountyleakhgpercent`. Each wave has its own values, and the table shows examples. If the
original lane's player kills their own leaked unit, they receive its full `goldbounty` instead
of these shares. The kill does not count as a catch.

```mermaid
%%{init: {"xyChart": {"width": 640, "height": 300}, "themeVariables": {"xyChart": {"backgroundColor": "transparent", "plotColorPalette": "#f39321", "titleColor": "#8b95a1", "xAxisLabelColor": "#8b95a1", "xAxisTitleColor": "#8b95a1", "xAxisTickColor": "#8b95a1", "xAxisLineColor": "#8b95a1", "yAxisLabelColor": "#8b95a1", "yAxisTitleColor": "#8b95a1", "yAxisTickColor": "#8b95a1", "yAxisLineColor": "#8b95a1"}}}}%%
xychart-beta
    title "Hourglass share by wave"
<!-- game-table leak_hourglass_chart -->
```

How gold from a leaked unit is distributed when it dies:

```mermaid
%%{init: {"flowchart": {"padding": 24, "nodeSpacing": 40, "rankSpacing": 40}, "state": {"padding": 16}}}%%
flowchart TD
    U["Leaked unit dies"] --> H["Other team:<br/>round(Bounty * HourglassShare)"]
    U --> L["Leaker:<br/>round(Bounty * LeakerShare)"]
    U --> K{Killed by}
    K -- a unit --> KU["Killer:<br/>Bounty * CatchShare"]
    K -- a king --> KK["King's team:<br/>round(0.10 * Bounty)"]
```

When a leaked unit with bounty `Bounty` dies:

1. The opposing team shares the hourglass gold, `round(Bounty * HourglassShare)` (half in 1v1).
    Each player receives this amount multiplied by their team gold multiplier (see
    [Shutdown bounty](#shutdown-bounty)) and a weight, rounded. The leaker's attacker receives
    at least 1.

    <!-- game-table hourglass_weights -->

2. The leaker receives `round(Bounty * LeakerShare)`. Players with a worker score below the game
    average receive more:

    ```python
    if WorkerRatio < 1:
        LeakerShare = min(1, LeakerShare + 2.5 * (1 - WorkerRatio))
    ```

    `WorkerRatio` is the player's worker score divided by the average worker score of all
    players. The worker score is the power score plus 50 per worker and `ExtraNetWorth`,
    calculated alongside the power score.

3. The killer earns the unit's bounty multiplied by the catch share. If a king kills the unit,
    its team receives `round(0.10 * Bounty)` instead. Each player receives that amount
    multiplied by their team gold multiplier and the "Others" weight above. The leaker also
    receives their usual share.

Waves 10 and 20 have a boss with a fixed bounty component, `BossFixedBounty`
(`goldbountybossconstfactor`: <!-- game-table boss_fixed_bounties -->). Hourglass gold and the
leaker's refund use the following value instead of `Bounty`:

```python
BossBounty = BossFixedBounty + LifeLeftShare * (Bounty - BossFixedBounty)
```

`LifeLeftShare` is the fraction of the boss's health remaining when it leaked.

## Target choice

<!-- game-sources rules: FindAnotherTarget; client: NearbyTargets, UnitProperties -->
Every 0.5 seconds, a unit searches for enemies within 1.2 times its radius plus its acquisition
range. It keeps its target between searches. Each candidate receives a score, and the lowest
score wins. A [game mode](modes.md#policies) can override target selection.

A king or other building scores targets by the number of hits needed to kill them:

```python
HitsToKill = math.ceil(Life / Attack)
Score = (100 * HitsToKill + 100 * Life / MaxLife) / Threat
if not InRange:
    Score += 1000 + Distance ** 2
```

`Attack` includes the king's upgrades. With Giant Slayer, each hit counts as
`Attack + 0.24 * LifeLeft`. `Threat` is the target's `effectivethreat`. A merged Giga Mercs unit
counts once per represented mercenary.

Other units add these terms:

| Term | Value |
|---|---|
| Dead target | 100000 |
| Out of range | `10000 + 10 * Distance` |
| Health | 10000 for a target out of range or at full health (a target treated as injured by the game counts as missing 0.01 health). Otherwise `10000 - 2 * MissingLife / TypeLife` for a wave unit or mercenary, and `9000 - 5000 * MissingLife / TypeLife` for a fighter. |
| Distance to the cave | Wave units and mercenaries only, for targets in range: the distance from the target's placed fighter (or the fighter that summoned it) to the top of its lane, capped at 20. Add 14 for Great Boar or Red Eyes, subtract 6.5 for Sea Serpent or Deepcoiler. |
| Back of the send | For an in-range mercenary target with `spawnbias` of at least 0.75: 5 up to wave 3, decreasing to 0 at wave 8. |
| Tie break | For targets in range: `0.01 * Distance` if the units touch (less than 1.05 apart beyond both radii), otherwise `10 * Distance`. Sea Serpent or Deepcoiler targets count as at least 60. |

`MissingLife` is the unit type's base health (`TypeLife`) minus the target's current health.
Fighters therefore prioritize the most injured enemy in range. Wave units weigh a fighter's
distance from the top of its lane (up to 20) against ten times their own distance to that
fighter.

## Purchase queues

<!-- game-sources rules: HireMercenary, KingUpgrades, TrainWorkerRateBased; client: TrainingQueue -->
Shift-clicking or clicking without enough mythium or gold queues a mercenary, worker or king
upgrade. The server processes queues when resources change, only at these times:

- Mercenaries: during the build phase, when mythium crosses a multiple of 20 upward. The most
  expensive type goes first, and the queue stops at the first unaffordable type.
- King upgrades: during the build phase, when mythium changes and is at least 20. The server
  buys as many upgrades as possible, most expensive first.
- Workers: when gold crosses a multiple of 50 in either direction. One worker of each queued
  type is trained, most expensive first, as gold allows.

A mythium gain that leaves more than 410 but less than 3000 mythium triggers neither queue. When
the wave spawns, the mercenary queue sends as many affordable units as possible (most expensive
first, skipping unaffordable types), and king upgrades are processed once more. Both queues are
then cleared. The worker queue persists between waves.

## Recommended value

<!-- game-sources rules: UpdateRecommendedValues, BotRecommendedValue -->
After each wave's rewards and at the end of each sudden death wave, the server calculates extra
recommended value for each player. The HUD adds this to the next wave's base recommended value.
It estimates what the player's attacker can send next:

```python
ExtraRecommendedValue = (
    1.5 * (
        AttackerMythium
        + BuildSeconds * GatherRate * 0.1 * AttackerWorkers
    )
    + 0.1 * AttackerGold
)
```

- `AttackerMythium` is the attacker's mythium plus mythium already sent for the next wave
  (including queued mercenaries in sudden death). If the player has no attacker, use the
  opposing team's average. A solo player uses their own.
- `BuildSeconds` is the next wave's build time. `GatherRate` is the attacker's mythium gather
  rate (1 by default).
- Around waves 11 to 13, legion spell bonuses are added. From wave 20, sudden death adds
  `round(RecommendedValue * (1.1 ** SuddenDeathSteps - 1))`. `RecommendedValue` is the wave's
  base value. `SuddenDeathSteps` is the number of sudden deaths on the 2v2 map, or twice that
  number plus 2 on the classic map.
- After wave 10, a bot's extra recommended value is capped at `25 * Wave`.

The result is rounded to the nearest 10. Allies see the updated values immediately, and enemies see
them when mercenaries warp to the lanes.

Games with one empty team (solo or a team against nobody) use coop mode. The server skips this
update after regular wave rewards and calculates extra value only at the end of sudden death
waves. No shutdown bounty is paid. `-wave` resets all extra values to 0.

## MVP score

<!-- game-sources rules: VictoryDefeat; client: MvpScore -->
Each team's MVP is the player with the highest MVP score at the end of the game. The score is
truncated to a whole number:

```python
MvpScore = int(
    1.0 * WavesSavedFactor(Player)
    + 1.0 * WavesSavedFactor(Attacker)
    + 1.0 * MythiumSpentOnKingUpgrades
    - 5.0 * LeakPercentValue(Player)
    + 5.0 * LeakPercentValue(Defender)
    + 3.0 * LeakCaughtPercentValue(Player)
    + 4.0 * ShutdownGoldEarnedFactor(Player)
    - 4.0 * ShutdownGoldEarnedFactor(Attacker)
    + SpreadTheWealth
)
```

`Attacker` sends mercenaries to the player, and `Defender` receives mercenaries from the player.

The formula also includes end value, total mythium, leak values and power score, each with a
weight of 0. Classic special mode 11 instead uses `0.2 * TotalMythium`, `-5 * LeakPercentValue`,
`3 * LeakCaughtPercentValue` and `-4 * ShutdownGoldEarnedFactor(Attacker)`, plus the Spread the
Wealth term.

- `WavesSavedFactor` sums the mythium left unsent when each wave's mercenaries warped to the
  lanes, up to `LastWave`. Earlier waves receive more weight:

  ```python
  WavesSavedFactor = sum(
      MythiumKept[Wave] * 1.17 ** (21 - Wave) / 7
      for Wave in range(1, LastWave + 1)
  )
  ```

- `LeakPercentValue` sums the percentage of the wave's bounty that remained alive when the
  player's lane leaked. Each enemy contributes its bounty minus any amount already paid for lost
  health. The wave's total excludes mercenaries. Waves without bounty use health instead.
- `LeakCaughtPercentValue` sums the bounty from each leaked enemy the player kills, as a
  percentage of the leaking player's wave bounty.
- `SpreadTheWealth` adds `5 * wave + 15` if the player chose Spread the Wealth, and subtracts
  the same amount if their cross partner chose it.

## Auto Power send

<!-- game-sources rules: AutoPower, SpawnWave -->
**Auto Power** spends the player's mythium (at least 20) when wave rewards arrive and again when
the wave spawns, then switches back to saving. The second send happens before the wave receives
its mercenaries, so they join that wave. After wave 1, the spawn send occurs only if Auto Power
sent at that wave's rewards, or a powerful mercenary is already sent or queued.

The algorithm spends in increments of the Snail's cost. Each step selects the highest scoring
affordable mercenary, with at most 8 of each type per wave:

- 10 minus 0.02 per position in the wave's preference list (`mercpref` in its data row), or 8 if
  the mercenary is not listed.
- Add `(MythiumCost / 20 - min(20, Mythium / 20)) / 4`, favoring more expensive mercenaries.
- Subtract 0.4 for each mercenary of the same type already sent, from wave 10.
- Subtract 0.5 (20 from wave 10) if the send would leave 20 to 39 mythium.
- Add a score based on the defending build, using the share of total fighter value by attack
  type, armor type and role (damage, tank, area damage, scaling, healing):
    - Compare the mercenary's attack against the build's armor types, and the build's attacks
      against the mercenary's armor. Use the average damage multiplier's difference from 1,
      weighted by the mercenary's role (tank, melee or ranged, from `spawnbias`).
    - From wave 8, melee and ranged mercenaries gain score against low-damage builds, and tanks
      against high-damage builds. Tanks gain 1.5 on ranged waves (8, 11, 15, 19).
    - Area damage above 15% favors Safety Mole, Honey Bear and Hermit (less on waves 6, 10, 13,
      18 and 20), as well as ranged mercenaries. Below 15%, Honey Bear and Hermit lose 1.5.
    - Scaling above 30% favors melee and ranged mercenaries, and adds 2 for Pack Leader.
- Add the game's individual mercenary bonuses:

| Mercenary | Bonus |
|---|---|
| Powerful mercenaries (below) | 8 |
| Giant Snail | 20 |
| Robo, with 59 mythium or less, up to wave 3 | 0.5 (in place of the powerful bonus) |
| Brute, with 60 to 79 mythium | 3.5 |
| Ogre, up to wave 10 | 2.5 |
| Imp, on wave 7 | -1 |
| Shaman | 50 on wave 21, 15 on wave 20, 3 on waves 15 and 18, -2 otherwise |
| Witch, from wave 10 | `1.5 * Crowding` |
| Mimic, before wave 17 | `5 * Crowding` |
| Four Eyes, from wave 10 | `1.5 * (1 - Crowding)`, plus 12 times the healing share |
| Centaur | 1.5 times the melee share |
| Ghost Knight | 2 times the build's damage per second over its value |
| Siege Ram | 1.5 times the ranged share |

`Crowding` is the number of fighters in the build divided by 30, capped at 1. Safety Mole and
Pack Leader lose 2.5 if the other is already sent. Additional support mercenaries of the same
type (Safety Mole, Pack Leader, Hermit, Shaman) score 0.

The powerful mercenaries are <!-- game-table powerful_mercenaries -->.

## Auto Income send

<!-- game-sources rules: EndWaveRegulation, NoSavingMode -->
**Auto Income** spends the player's mythium (at least the cost of a Snail) just before each
wave's rewards. The mercenaries join the next wave. Wave 1 receives none because the first send
occurs at its rewards. Auto Income remains enabled.

The algorithm spends in increments of the Snail's cost. Each step selects the affordable
mercenary with the highest income (`incomebonus`), breaking ties by barracks list order. It
selects powerful mercenaries only when no other mercenary is affordable.

The send menu previews the send from the wave's spawn until its rewards, except on wave 21. It
includes affordable queued mercenaries first (most expensive first), then fills the remaining
budget with at most 8 of each type.

## Proc chances

<!-- game-sources client: Rng, PseudoRng, AbilityProperties -->
Chance-based abilities roll from 1 to 100 and compare the result with the chance rounded down to
a whole percent. A 15.9% chance succeeds on rolls up to 15. Bash, Evasion and Shadowbreeder use
a pseudo random roll: the chance starts at `Step`, increases by `Step` after each miss and
resets to `Step` after a proc. This makes procs more evenly spaced while preserving the stated
average rate:

| Stated chance | `Step` |
|---|---|
| 5% or less | 0.2% |
| 10% | 1.47% |
| 15% | 3.22% |
| 20% | 5.57% |
| 25% | 8.47% |

```mermaid
%%{init: {"xyChart": {"width": 640, "height": 300}, "themeVariables": {"xyChart": {"backgroundColor": "transparent", "plotColorPalette": "#f39321", "titleColor": "#8b95a1", "xAxisLabelColor": "#8b95a1", "xAxisTitleColor": "#8b95a1", "xAxisTickColor": "#8b95a1", "xAxisLineColor": "#8b95a1", "yAxisLabelColor": "#8b95a1", "yAxisTitleColor": "#8b95a1", "yAxisTickColor": "#8b95a1", "yAxisLineColor": "#8b95a1"}}}}%%
xychart-beta
    title "Pseudo random step by stated chance"
    x-axis "Stated chance (%)" [5, 10, 15, 20, 25]
    y-axis "Step (%)" 0 --> 10
    bar [0.2, 1.47, 3.22, 5.57, 8.47]
```

Above 5%, `Step` is chosen so the average proc rate matches the stated chance. In game version
<!-- game-table game -->, some of these abilities instead trigger every specified number of
hits, without a roll.

## Mastermind draws

<!-- game-sources rules: MastermindPlaystyles, BotRolls, RerollFighters; client: MastermindBuilderV2 -->
A Mastermind offer contains 11 fighters drawn from all legions in this order:

```mermaid
%%{init: {"flowchart": {"padding": 24, "nodeSpacing": 40, "rankSpacing": 40}, "state": {"padding": 16}}}%%
flowchart LR
    G[Guaranteed fighters] --> R[3 damage dealers, 3 tanks]
    R --> P[One per missing roll group]
    P --> W[The rest by roll weight]
    W --> S[Sorted by gold cost]
```

1. Guaranteed fighters (Lock In).
2. Three damage dealers with different attack types and three tanks with different armor types,
   with no more than two of the same tier. Each type's chance is proportional to the number of
   fighters of that type.
3. One fighter for each missing roll group, processing groups in random order: tier 1, arcane,
   fortified or natural, swift or natural, magic, pierce, impact, tier 6, tier 4 or 5, tier 2
   and tier 3. Groups are defined by the `mm_groups` flags in the fighter data rows.
4. Draw remaining fighters by roll weight. Each fighter has `mm_roll_weight` tickets, drawn
   without replacement. Once three tier 6 fighters have been drawn, tier 6 has no remaining
   tickets.

The offer is sorted by gold cost. A reroll keeps six fighters and draws five more, including at
most one tier 1 fighter.

At each step, a fighter's selection chance is proportional to its pick weight, compared with a
default weight of 1 for others. Step 2 uses role weights for damage dealers and tanks instead.
Pick weights:

<!-- game-table mastermind_pick_weights -->

Role weights:

<!-- game-table mastermind_role_weights -->

Some rules randomly exclude fighters from the entire draw:

<!-- game-table mastermind_skip_rules -->

Aristocrat adds a second tier 2 check and a second tier 6 check. Swarm starts with its tier 1
fighters, then draws without tier 1, including one damage dealer and one tank, using its own
groups and no pick weights.

## Announcements

<!-- game-sources rules: WinProbabilities; client: Extensions -->
The game displays announcements for changes in the spectator win probability:

- **Game changer** and **Power play**: from wave 4, when the scoreboard refreshes before rewards
  and the west team's win probability has changed by at least 0.25 since the previous refresh.
  Game changer if the favored team changed, otherwise Power play.
- **Not even close**: 0.3 seconds after a side clears its enemies, if its king has low health
  and took damage this wave: `LifeLeft * 20 - LifeTaken < 30` and `LifeTaken > 0.1`, both
  expressed as percentages of the king's health. Once per wave.

Announcements appear at most once every 2.5 seconds. The sandbox's `-wave` command disables them
for the rest of the game.

## Sudden death

<!-- game-sources rules: BeginSuddenDeath, EndWaveSuddenDeath -->
Sudden death begins at the end of wave 20. Every subsequent wave ends as a sudden death wave and
repeats wave 21. The HUD displays 21 plus the number of sudden deaths. Players receive no income
at the end of sudden death waves. Legion Lords and the Legion King gain Indomitable (increased
attack speed and reduced damage taken), growing 5% larger per stack:

| Map | Stacks after `n` sudden deaths |
|---|---|
| Classic | `2 + 2 * n` |
| 2v2 | `n` |

The stacks use the regular buff after the first sudden death and the red buff otherwise. Wave 21
itself therefore has two red stacks on the classic map. X2 doubles `n`. The sandbox's `-wave`
command sets `n` from the wave number (`-wave 23` sets 2) without starting sudden death. The
selected wave ends as a regular wave, and sudden death starts at its end.

Recommended value increases as described in [Recommended value](#recommended-value). At the end
of each sudden death wave, the mythium sent for it no longer counts toward that value.

At the end of the fourteenth sudden death, 30 Dire Toads spawn at the west king's waypoint,
regardless of the teams.

```mermaid
%%{init: {"flowchart": {"padding": 24, "nodeSpacing": 40, "rankSpacing": 40}, "state": {"padding": 16}}}%%
stateDiagram-v2
    direction LR
    Wave21: Wave 21
    SD: Sudden death n<br/>wave 21 again
    Toads: 30 Dire Toads<br/>at the west king
    Wave21 --> SD: no king fell
    SD --> SD: n + 1
    SD --> Toads: end of n = 14
```
