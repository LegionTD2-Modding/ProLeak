---
icon: material/identifier
hide:
  - toc
---

# Game ids

This list contains all IDs for game version <!-- game-ids version -->, taken directly from the
game files. [Ids in the API](#ids-in-the-api) explains which values each function accepts.

<!-- game-ids -->

## Ids in the API

Game data lookups ([`data.unit`][proleak.data.unit], [`data.legion`][proleak.data.legion],
[`data.spell`][proleak.data.spell], [`data.mastermind`][proleak.data.mastermind],
[`data.ability`][proleak.data.ability], [`data.buff`][proleak.data.buff]) accept an ID or a case
insensitive name. Event fields containing IDs return the corresponding objects. For example,
`ev.mastermind.name` is `Greed` for the ID `greed_mastermind_id`. To set such a field, use
either the ID or the object.

| Kind | Where the API uses it |
|------|-----------------------|
| fighter, mercenary, wave creature, worker, king, other unit | [`data.unit`][proleak.data.unit], [`data.units`][proleak.data.units] (its `kind` is `fighter`, `mercenary`, `wave`, `worker`, `king` or `other`), [`Unit.type`][proleak.world.Unit.type], the `type` field of unit events |
| legion | [`data.legion`][proleak.data.legion], [`Player.legion`][proleak.world.Player.legion] |
| legion spell | [`data.spell`][proleak.data.spell], [`Player.spell`][proleak.world.Player.spell], [`Player.spell_choices`][proleak.world.Player.spell_choices], the `spell` field of spell events |
| playstyle | [`data.mastermind`][proleak.data.mastermind], [`Player.mastermind`][proleak.world.Player.mastermind], the `mastermind` and `excluded` fields of `mastermind.choosing` |
| research | [`Unit.researches`][proleak.world.Unit.researches], the `research` of each [`data.king_upgrades`][proleak.data.king_upgrades] entry |
| ability | [`data.ability`][proleak.data.ability], [`Unit.abilities`][proleak.world.Unit.abilities], the `abilities` of a [`UnitInfo`][proleak.data.UnitInfo] |
| buff | [`data.buff`][proleak.data.buff], the keys of [`Unit.buffs`][proleak.world.Unit.buffs] |
| wave | [`data.wave`][proleak.data.wave], which takes the wave's number |
| emote | [`data.emote`][proleak.data.emote], which takes the emote's name or slot |

### Numbers

Three types of values use numbers in game messages:

- A `wave` field contains the wave number, starting at 1. `data.wave(3)` returns wave 3, whose
  ID is `level2_wave_id`.
- The detail column lists each playstyle's number in the game code. Events use the playstyle ID
  instead. `data.mastermind(2)` returns playstyle 2, and the `number` field of a
  [`MastermindInfo`][proleak.data.MastermindInfo] returns its number.
- Emote events contain a slot on the player's emote wheel. Slots depend on which game coaches
  the player owns, so this list uses emote names. `data.emote("clap").slot` returns the emote's
  slot once the game has built your wheel.

### Detail column

- A fighter's detail is its legion and its tier.
- A mercenary's detail is its mythium cost.
- A legion spell marked "second choice of" is an option offered after choosing another spell.
  Its `spell.choosing` event has `sub_spell` set. A spell marked "not offered" exists in the
  game files but is never offered.
- A playstyle's detail is its number in the game's code.
- A wave's detail is its number.
- An emote marked "with" a game coach is on the wheel of players who own that coach.

### Game updates

This list matches the game version supported by ProLeak. Game updates may add IDs or rename
existing entries. This page is updated with each corresponding ProLeak release. Plugins using
IDs instead of names are unaffected by name changes.
