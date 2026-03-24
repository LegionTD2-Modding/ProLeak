'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakLoading = require('../loading.js');

const layers = [{ part: 'base', src: 'proleak/logo-base.svg', className: 'proleak-logo-base' },
  { part: 'a', src: 'proleak/logo-a.svg', className: 'proleak-logo-part proleak-logo-a' }];

// The game's popup, reduced to what it keeps: whether one is up and its header.
function game() {
  const triggered = [];
  const state = { popup: false, lastPopupName: '' };
  const trigger = (name, ...args) => {
    triggered.push([name, ...args]);
    if (name === 'loadPopupExplicit') { state.popup = true; state.lastPopupName = args[0]; }
    if (name === 'hidePopup') { state.popup = false; }
  };
  const cancel = (behavior) => [{ key: 0, name: 'Cancel', behavior }];
  return { triggered, state, trigger, cancel, loading: ProLeakLoading.create(trigger, layers, () => state, cancel) };
}

const popups = (g) => g.triggered.filter((t) => t[0] === 'loadPopupExplicit');

test('the popup shows the logo over its line, the game loader and the count', () => {
  const g = game();
  g.loading.set({ show: true, done: 3, total: 12, startup: false });
  const [, header, text, , items, , , , silent, settings] = popups(g)[0];
  assert.ok(header.startsWith('<span class="proleak-loading-logo"><img src="proleak/logo-base.svg" data-part="base"'));
  assert.ok(header.endsWith('</span><br/>Loading ProLeak'));
  assert.strictEqual(text, 'Precaching assets: 3 of 12');
  assert.deepStrictEqual(items, []);
  assert.strictEqual(silent, true);
  assert.deepStrictEqual(settings, { hasLoader: true });
});

test('at the start the popup has the game Cancel button, which quits', () => {
  const g = game();
  g.loading.set({ show: true, done: 0, total: 0, startup: true });
  const [, , text, , items] = popups(g)[0];
  assert.strictEqual(text, '');
  assert.strictEqual(items.length, 1);
  items[0].behavior();
  assert.deepStrictEqual(g.triggered[g.triggered.length - 1], ['quitApplication']);
});

test('hiding takes down the popup ProLeak showed', () => {
  const g = game();
  g.loading.set({ show: true, done: 0, total: 2 });
  g.loading.set({ show: false, done: 0, total: 0 });
  assert.deepStrictEqual(g.triggered[g.triggered.length - 1], ['hidePopup', true]);
  assert.ok(!g.loading.shown());
});

test('hiding leaves a popup the game showed since', () => {
  const g = game();
  g.loading.set({ show: true, done: 0, total: 2, startup: true });
  g.trigger('loadPopupExplicit', 'Connecting to login server', '', null, [], false, false, null, true, { hasLoader: true });
  g.loading.set({ show: false, done: 0, total: 0 });
  assert.ok(!g.triggered.some((t) => t[0] === 'hidePopup'));
  assert.ok(g.state.popup);
});

test('counts out of range are kept in range', () => {
  const g = game();
  g.loading.set({ show: true, done: 9, total: 3 });
  g.loading.set({ show: true, done: -2, total: 4 });
  assert.deepStrictEqual(popups(g).map((p) => p[2]), ['Precaching assets: 3 of 3', 'Precaching assets: 0 of 4']);
});
