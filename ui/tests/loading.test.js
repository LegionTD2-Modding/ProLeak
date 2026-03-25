'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakLoading = require('../loading.js');

// The game's popup, reduced to what it keeps: whether one is up and its header.
function game() {
  const triggered = [];
  const state = { popup: false, lastPopupName: '' };
  const trigger = (name, ...args) => {
    triggered.push([name, ...args]);
    if (name === 'loadPopupExplicit') { state.popup = true; state.lastPopupName = args[0]; }
    if (name === 'hidePopup') { state.popup = false; }
  };
  const cancel = (behavior) => [{ key: 0, name: 'Cancel', displayName: 'x', behavior }];
  return { triggered, state, trigger, loading: ProLeakLoading.create(trigger, () => state, cancel) };
}

const popups = (g) => g.triggered.filter((t) => t[0] === 'loadPopupExplicit');

test('the popup is the game\'s loading popup: its logo, a still line, its loader and its x', () => {
  const g = game();
  g.loading.set({ show: true, startup: true });
  const [, header, text, , items, , , , silent, settings] = popups(g)[0];
  assert.strictEqual(header, '<img src="hud/img/brand/logo.png"><br/>Loading ProLeak');
  assert.strictEqual(text, '');
  assert.strictEqual(items.length, 1);
  assert.strictEqual(silent, true);
  assert.deepStrictEqual(settings, { hasLoader: true });
});

test('at the start the x quits, as the game\'s own does', () => {
  const g = game();
  g.loading.set({ show: true, startup: true });
  popups(g)[0][4][0].behavior();
  assert.deepStrictEqual(g.triggered[g.triggered.length - 1], ['quitApplication']);
});

test('after the start the x only closes the popup', () => {
  const g = game();
  g.loading.set({ show: true, startup: false });
  popups(g)[0][4][0].behavior();
  assert.ok(!g.triggered.some((t) => t[0] === 'quitApplication'));
});

test('hiding takes down the popup ProLeak showed', () => {
  const g = game();
  g.loading.set({ show: true, startup: false });
  g.loading.set({ show: false, startup: false });
  assert.deepStrictEqual(g.triggered[g.triggered.length - 1], ['hidePopup', true]);
  assert.ok(!g.loading.shown());
});

test('hiding leaves a popup the game showed since', () => {
  const g = game();
  g.loading.set({ show: true, startup: true });
  g.trigger('loadPopupExplicit', 'Connecting to login server', '', null, [], false, false, null, true, { hasLoader: true });
  g.loading.set({ show: false, startup: false });
  assert.ok(!g.triggered.some((t) => t[0] === 'hidePopup'));
  assert.ok(g.state.popup);
});
