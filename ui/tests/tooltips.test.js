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
