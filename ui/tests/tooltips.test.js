'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakTooltips = require('../tooltips.js');

function page() {
  const listeners = {};
  const triggered = [];
  const sent = [];
  let follow = null;
  const engine = { on: (name, fn) => { listeners[name] = fn; }, trigger: (...args) => triggered.push(args) };
  const redraw = { after: (names, fn) => { assert.deepStrictEqual(names, ['Action']); follow = fn; } };
  const t = ProLeakTooltips.create(engine, redraw, (m) => sent.push(m));
  return { t, sent, triggered, draw: (props) => follow({ props }), hover: (id, on) => listeners.enableActionTooltip(id, on) };
}

test('a tooltip shown goes to ProLeak with its button\'s texts as plain text, and its going too', () => {
  const p = page();
  p.draw({ actionId: 7, header: '<span style="color: gold">Peewee</span>', subheader: 'Tier 1', description: 'Cheap.<br>Fast.',
    longDescription: 'Cheap &amp; fast.' });
  p.hover(7, true);
  p.hover(7, false);
  assert.deepStrictEqual(p.sent, [
    { op: 'tooltip.shown', id: 'core/tooltip', action: 7, header: 'Peewee', subheader: 'Tier 1', text: 'Cheap.\nFast.', long_text: 'Cheap & fast.' },
    { op: 'tooltip.hidden', id: 'core/tooltip', action: 7 },
  ]);
});

test('an action the page has not drawn shows with empty texts, and no action is no message', () => {
  const p = page();
  p.hover(3, true);
  p.hover(0, true);
  p.hover('x', true);
  assert.deepStrictEqual(p.sent, [{ op: 'tooltip.shown', id: 'core/tooltip', action: 3, header: '', subheader: '', text: '', long_text: '' }]);
});

test('a plugin opens the extended text as Ctrl does, and closes it', () => {
  const p = page();
  p.t.extend({ action: 7 });
  p.t.extend({ action: 7, on: false });
  p.t.extend({ action: 0 });
  assert.deepStrictEqual(p.triggered, [['showExtendedTooltip', 7, true], ['showExtendedTooltip', 7, false]]);
});

// The game's side of its tooltips: its handlers run before ProLeak's, as they are registered first.
function gamePage(option) {
  const handlers = {};
  const on = (name, fn) => { (handlers[name] = handlers[name] || []).push(fn); };
  const trigger = (name, ...args) => (handlers[name] || []).slice().forEach((fn) => fn(...args));
  const state = { alwaysShowExtendedTooltips: option, isCtrlHeld: false };
  let opened = false;
  let reroll = false;
  let drawn = '';
  const draw = () => { drawn = opened || state.alwaysShowExtendedTooltips ? 'long' : 'short'; };
  const bindings = {
    showExtendedActionTooltip: { 7: (v) => { opened = v; draw(); } },
    refreshRerollShowExtended: (v) => { reroll = v; },
  };
  on('showExtendedTooltip', (id, v) => { if (bindings.showExtendedActionTooltip[id]) { bindings.showExtendedActionTooltip[id](v); } });
  on('enableCtrlHeld', (v) => { state.isCtrlHeld = v; });
  on('refreshRerollShowExtended', (v) => bindings.refreshRerollShowExtended(v));
  on('alwaysShowExtendedTooltips', (v) => { state.alwaysShowExtendedTooltips = v; });
  const t = ProLeakTooltips.create({ on, trigger }, null, () => {}, state, bindings);
  return {
    t, state, trigger, text: () => drawn, reroll: () => reroll || state.alwaysShowExtendedTooltips,
    hover: () => { trigger('enableActionTooltip', 7, true); draw(); if (state.isCtrlHeld) { trigger('showExtendedTooltip', 7, true); } },
    leave: () => { trigger('enableActionTooltip', 7, false); opened = false; },
    // As the game orders them, and the other way round.
    ctrl: (v, tooltipFirst) => {
      const events = [() => trigger('enableCtrlHeld', v), () => { trigger('showExtendedTooltip', 7, v); trigger('refreshRerollShowExtended', v); }];
      (tooltipFirst ? events.reverse() : events).forEach((fn) => fn());
    },
  };
}

test('detailed tooltips show the extended text, and the short one while Ctrl is held', () => {
  [false, true].forEach((tooltipFirst) => {
    const p = gamePage(false);
    p.t.detailed({ on: true });
    p.hover();
    assert.strictEqual(p.text(), 'long');
    p.ctrl(true, tooltipFirst);
    assert.strictEqual(p.text(), 'short');
    assert.strictEqual(p.reroll(), false);
    p.leave();
    p.hover();
    assert.strictEqual(p.text(), 'short');
    p.ctrl(false, tooltipFirst);
    assert.strictEqual(p.text(), 'long');
    assert.strictEqual(p.reroll(), true);
  });
});

test('without the setting, Ctrl and the game\'s own option work as the game has them', () => {
  const p = gamePage(false);
  p.t.detailed({ on: false });
  p.hover();
  assert.strictEqual(p.text(), 'short');
  p.ctrl(true);
  assert.strictEqual(p.text(), 'long');
  assert.strictEqual(p.reroll(), true);
  p.ctrl(false);
  assert.strictEqual(p.text(), 'short');
  p.trigger('alwaysShowExtendedTooltips', true);
  p.ctrl(true);
  p.ctrl(false);
  assert.strictEqual(p.text(), 'long');
});

test('the game sending its options leaves the setting as it is, and turned off the option is the game\'s again', () => {
  const p = gamePage(true);
  p.t.detailed({ on: true });
  p.trigger('alwaysShowExtendedTooltips', false);
  p.hover();
  assert.strictEqual(p.text(), 'long');
  p.t.detailed({ on: false });
  assert.strictEqual(p.state.alwaysShowExtendedTooltips, false);
});

test('a plugin still opens the extended text while Ctrl shows the short one', () => {
  const p = gamePage(false);
  p.t.detailed({ on: true });
  p.hover();
  p.ctrl(true);
  p.t.extend({ action: 7 });
  assert.strictEqual(p.text(), 'long');
});

test('a button whose tooltip is hidden is no tooltip shown', () => {
  const p = page();
  p.draw({ actionId: 1001, header: 'Peewee', hideTooltip: true });
  p.hover(1001, true);
  assert.deepStrictEqual(p.sent, []);
});
