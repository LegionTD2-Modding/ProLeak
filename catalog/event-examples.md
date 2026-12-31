# Game event examples

The Game events page of the API reference shows each game event's example from this file, under
its heading (tools/gen_events_doc.py).

## ability.using

```python
from proleak import on


@on("ability.using", pre=True)
def no_treasure_hunts(ev):
    if ev.order == "search_for_treasure":
        ev.cancel()
```

## chat.received

```python
from proleak import on


@on("chat.received", pre=True)
def no_shouting(ev):
    if ev.text.isupper():
        ev.text = ev.text.lower()
```

## chat.send

```python
from proleak import on


# "/t gl" goes to your team only, as "gl".
@on("chat.send", pre=True, channel="game")
def team_prefix(ev):
    if ev.text.startswith("/t "):
        ev.text = ev.text[3:]
        ev.all_chat = False
```

## emote.received

```python
from proleak import log, on


@on("emote.received")
def emote(ev):
    log.info(f"{ev.player.name} played emote {ev.emote}")
```

## emote.sending

```python
from proleak import on


@on("emote.sending", pre=True, emote=3)
def never_slot_three(ev):
    ev.cancel()
```

## fighter.died

```python
from proleak import log, on


@on("fighter.died", mine=True)
def lost(ev):
    log.info(f"Wave {ev.wave}: {ev.placed.name} fell")
```

## game.ended

```python
from proleak import chat, on


@on("game.ended")
def summary(ev):
    minutes, seconds = divmod(ev.seconds, 60)
    chat.say(f"{ev.result} at wave {ev.wave}, {minutes}:{seconds:02}")
```

## game.started

```python
from proleak import on, ui


@on("game.started")
def mission(ev):
    if ev.mission_id:
        ui.toast(ev.mission_id, header="Mission")
```

## input.click

```python
from proleak import log, on


@on("input.click", button=1)
def right_click(ev):
    if ev.unit is not None:
        log.info(f"{ev.unit.name}: {ev.unit.hp:.0f} HP")
```

## input.release

```python
from proleak import log, on


@on("input.release", button=0)
def flag(ev):
    if ev.unit is None:
        log.info(f"clicked at {ev.world_x:.0f}, {ev.world_z:.0f}")
```

## input.hover

```python
from proleak import on, ui


@on("input.hover")
def enemy_health(ev):
    unit = ev.unit
    if unit.is_enemy:
        ui.toast(f"{unit.hp:.0f} / {unit.max_hp:.0f}", header=unit.name)
```

## input.key

```python
from proleak import input, log, on


@input.key("F8")
def watch_f8(ev):
    pass


# Every key some plugin watches, F8 among them.
@on("input.key")
def watched(ev):
    log.debug(f"{ev.key} shift={ev.shift} ctrl={ev.ctrl} alt={ev.alt}")
```

## king.damaged

```python
from proleak import on, ui


# Once, as your king drops under a quarter of its health.
@on("king.damaged")
def low_king(ev):
    quarter = ev.max_hp / 4
    if ev.king.is_ally and ev.hp < quarter <= ev.hp + ev.amount:
        ui.toast(f"{ev.hp:.0f} HP left", header="King")
```

## king.died

```python
from proleak import on, ui


@on("king.died")
def fallen(ev):
    side = "Your" if ev.king.is_ally else "The enemy"
    ui.toast(f"{side} king has fallen")
```

## king.upgraded

```python
from proleak import log, on


@on("king.upgraded")
def enemy_king(ev):
    if ev.player.is_enemy:
        log.info(f"{ev.player.name}: king {ev.upgrade} {ev.level}")
```

## king.upgrading

```python
from proleak import on


@on("king.upgrading", pre=True, upgrade="spell")
def no_spell_upgrades(ev):
    ev.cancel()
```

## loading.player_shown

```python
from proleak import log, on


@on("loading.player_shown")
def opponent(ev):
    if not ev.name.endswith(" Bot"):
        log.info(f"{ev.name} plays in slot {ev.slot} ({ev.queue})")
```

## mastermind.choosing

```python
from proleak import log, on
from proleak.errors import EditRefused


@on("mastermind.choosing", pre=True)
def choosing(ev):
    try:
        ev.fighters = ["peewee_unit_id"]  # a Lock-in pick of Peewee
    except EditRefused as refused:
        log.info(f"{ev.mastermind.name} goes out: {refused}")
```

## mastermind.chosen

```python
from proleak import chat, on


@on("mastermind.chosen")
def chosen(ev):
    chat.say(f"{ev.player.name} plays {ev.mastermind.name}")
```

## mercenary.buying

```python
from proleak import on


# Hire only what you can pay for now.
@on("mercenary.buying", pre=True, queued=True)
def no_queue(ev):
    ev.cancel()
```

## mercenary.hired

```python
from proleak import on, ui


@on("mercenary.hired", mine=True)
def hired(ev):
    ui.toast(ev.info.name, header="Mercenary hired")
```

## mercenary.sent

```python
from proleak import on, ui


@on("mercenary.sent")
def incoming(ev):
    if ev.target.is_me:
        text = f"{ev.info.name} from {ev.sender.name}"
        ui.toast(text, header=f"Wave {ev.wave}")
```

## mode.told

```python
from proleak import on, ui


# The mode's server code ran game.tell(slot, "score", {"points": 3}).
@on("mode.told", message="score")
def score(ev):
    ui.toast(f"{ev.data['points']} points")
```

## model.clicked

```python
from proleak import on


# A model placed with assets.place_unit(..., pickable=True) goes when
# clicked.
@on("model.clicked", button=0)
def picked(ev):
    ev.model.hide()
```

## model.hovered

```python
from proleak import on


@on("model.hovered")
def hovered(ev):
    ev.model.ring("hover", side="ally")
```

## model.unhovered

```python
from proleak import on


@on("model.unhovered")
def unhovered(ev):
    ev.model.ring(None)
```

## phase.changed

```python
from proleak import on, ui


@on("phase.changed", phase="fight")
def fight(ev):
    ui.toast(ev.info.name, header=f"Wave {ev.wave}")
```

## ping.received

```python
from proleak import on


@on("ping.received", pre=True, kind="question")
def no_question_pings(ev):
    ev.cancel()
```

## ping.sending

```python
from proleak import log, on


@on("ping.sending")
def pinged(ev):
    log.info(f"{ev.kind} ping at {ev.x:.1f}, {ev.z:.1f}")
```

## player.afk

```python
from proleak import chat, on


@on("player.afk")
def away(ev):
    chat.say(f"{ev.player.name} is away from keyboard")
```

## player.disconnected

```python
from proleak import on, ui


@on("player.disconnected")
def gone(ev):
    ui.toast(ev.player.name, header="Disconnected")
```

## player.leaked

```python
from proleak import chat, on


@on("player.leaked", mine=True)
def leaked(ev):
    if ev.percent > 0:
        chat.say(f"You leaked {ev.percent:.0f}% of wave {ev.wave}")
```

## player.reconnected

```python
from proleak import on, ui


@on("player.reconnected")
def back(ev):
    ui.toast(ev.player.name, header="Reconnected")
```

## profile.hidden

```python
from proleak import log, on


@on("profile.hidden")
def closed(ev):
    log.debug(f"Profile {ev.player_id} closed")
```

## profile.shown

```python
from proleak import log, on


@on("profile.shown")
def opened(ev):
    log.info(f"Looking at {ev.name}")
```

## purchase.cancelled

```python
from proleak import log, on


@on("purchase.cancelled")
def unqueued(ev):
    log.info(f"Took a {ev.kind} out of the queue")
```

## purchase.failed

```python
from proleak import on, ui


@on("purchase.failed", reason="mythium")
def short(ev):
    ui.toast(f"{ev.player.mythium} mythium", header="Not enough mythium")
```

## roll.rerolled

```python
from proleak import chat, data, on


@on("roll.rerolled", mine=True)
def rolled(ev):
    names = [data.unit(t).name for t in ev.new]
    chat.say("New roll: " + ", ".join(names))
```

## roll.rerolling

```python
from proleak import log, on


@on("roll.rerolling", pre=True)
def rerolling(ev):
    log.info(f"Reroll, {ev.level} left after this one")
```

## send_mode.changed

```python
from proleak import data, on, ui


@on("send_mode.changed", mine=True)
def mode(ev):
    names = [data.unit(t).name for t in ev.preview]
    ui.toast(", ".join(names), header=f"Send mode: {ev.mode}")
```

## send_mode.changing

```python
from proleak import on


@on("send_mode.changing", pre=True, mode="power")
def no_auto_power(ev):
    ev.cancel()
```

## signal.received

```python
from proleak import on


@on("signal.received", pre=True, key="ping_player_gold")
def no_gold_signals(ev):
    ev.cancel()
```

## signal.sending

```python
from proleak import log, on


@on("signal.sending")
def asked(ev):
    if ev.amount:
        log.info(f"{ev.key}: {ev.amount} missing")
```

## spell.choosing

```python
from proleak import log, on
from proleak.errors import EditRefused


@on("spell.choosing", pre=True)
def choosing(ev):
    try:
        ev.spell = "allowance_powerup_id"
    except EditRefused as refused:
        log.info(f"Keeping {ev.spell.name}: {refused}")
```

## spell.chosen

```python
from proleak import chat, on


@on("spell.chosen")
def chosen(ev):
    chat.say(f"{ev.player.name} took {ev.spell.name}")
```

## spell.placed

```python
from proleak import on, ui


@on("spell.placed", mine=False)
def placed(ev):
    ui.toast(f"{ev.spell.name} on {ev.unit.name}", header=ev.player.name)
```

## spell.placing

```python
from proleak import on


# Keep the legion spell for a fighter of tier 3 or more.
@on("spell.placing", pre=True)
def strong_fighters_only(ev):
    if ev.unit.tier < 3:
        ev.cancel()
```

## spell.removed

```python
from proleak import log, on


@on("spell.removed")
def removed(ev):
    log.info(f"{ev.spell.name} came off {ev.unit.name}")
```

## spell.undoing

```python
from proleak import on


@on("spell.undoing", pre=True)
def keep_it(ev):
    ev.cancel()
```

## team.leaked

```python
from proleak import log, on


@on("team.leaked")
def team_leak(ev):
    names = ", ".join(p.name for p in ev.players)
    log.info(f"Wave {ev.wave}: {names} leaked {ev.percent:.0f}%")
```

## tooltip.hidden

```python
from proleak import log, on


@on("tooltip.hidden")
def hidden(ev):
    log.debug(f"Tooltip of action {ev.action} closed")
```

## tooltip.shown

```python
from proleak import on, ui


@on("tooltip.shown")
def always_extended(ev):
    if ev.long_text:
        ui.extend_tooltip(ev.action)
```

## unit.built

```python
from proleak import log, on


@on("unit.built", mine=True)
def built(ev):
    log.info(f"{ev.info.name} at {ev.x:.1f}, {ev.z:.1f}")
```

## unit.died

```python
from proleak import log, on


@on("unit.died")
def bounty(ev):
    if ev.bounty_receiver is not None and ev.bounty_receiver.is_me:
        log.info(f"+{ev.bounty} gold")
```

## unit.downgraded

```python
from proleak import data, log, on


@on("unit.downgraded")
def downgraded(ev):
    old, new = data.unit(ev.old_type), data.unit(ev.new_type)
    log.info(f"{ev.player.name}: {old.name} back to {new.name}")
```

## unit.downgrading

```python
from proleak import on


# One fighter at a time.
@on("unit.downgrading", pre=True)
def one_at_a_time(ev):
    if len(ev.units) > 1:
        ev.cancel()
```

## unit.selling

```python
from proleak import on


@on("unit.selling", pre=True)
def keep_top_tiers(ev):
    if any(u.tier >= 5 for u in ev.units):
        ev.cancel()
```

## unit.sold

```python
from proleak import log, on


@on("unit.sold")
def sold(ev):
    log.info(f"{ev.player.name} sold {ev.info.name}")
```

## unit.spawned

```python
from proleak import log, on


@on("unit.spawned")
def workers(ev):
    if ev.info is not None and ev.info.unit_class == "worker":
        log.info(f"{ev.owner.name} has a new worker")
```

## unit.trained

```python
from proleak import log, on


@on("unit.trained", canceled=False)
def trained(ev):
    log.info(f"{ev.player.name} trained a {ev.info.name}")
```

## unit.upgraded

```python
from proleak import data, on, ui


@on("unit.upgraded", mine=True)
def upgraded(ev):
    ui.toast(data.unit(ev.new_type).name, header="Upgraded")
```

## upgrade.buying

```python
from proleak import log, on


@on("upgrade.buying", pre=True)
def buying(ev):
    log.info(f"{ev.research} to level {ev.level}")
```

## wave.ended

```python
from proleak import chat, on


@on("wave.ended")
def ended(ev):
    chat.say(f"Wave {ev.wave} is over")
```

## wave.started

```python
from proleak import on, ui


@on("wave.started")
def announce(ev):
    ui.toast(f"{ev.info.name} is coming", header=f"Wave {ev.wave}")
```

## worker.buying

```python
from proleak import on


# Train workers only when you can pay for them now.
@on("worker.buying", pre=True, queued=True)
def no_queue(ev):
    ev.cancel()
```
