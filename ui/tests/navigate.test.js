'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakNavigate = require('../navigate.js');

// The game's page: its current view, its event hub (triggers and calls kept), its tab menu drawn
// on demand, and a clock.
function page(view) {
  const listeners = {};
  const triggered = [];
  const called = [];
  let follow = null;
  let ms = 0;
  const win = { globalState: { currentView: view || 'launcher' } };
  const engine = {
    on: (name, fn) => { listeners[name] = fn; },
    trigger: (...args) => triggered.push(args),
    call: (...args) => called.push(args),
  };
  const redraw = { after: (names, fn) => { assert.deepStrictEqual(names, ['TabbedMenu']); follow = fn; } };
  const nav = ProLeakNavigate.create(win, engine, redraw, () => ms);
  const CODEX = [{ name: 'Game Manual', menuId: 1 }, { name: 'Units', menuId: 2 }, { name: 'King', menuId: 4 }];
  return {
    nav, win, triggered, called,
    tabsDrawn: (items) => follow({ props: { items: items || CODEX } }),
    codexShows: (unitType) => listeners.refreshCodexSelectedUnit({ unitType }),
    later: (n) => { ms += n; },
  };
}

test('a menu opens, its tab is picked by name once drawn, and the Codex shows the unit asked for', () => {
  const p = page('gamemenu');
  p.nav.go({ view: 'codex', tab: 'units', unit: 'peewee_unit_id' });
  assert.deepStrictEqual(p.triggered, [['loadView', 'codex']]);
  // Nothing more until the game has drawn the Codex's tabs.
  assert.deepStrictEqual(p.called, []);
  p.win.globalState.currentView = 'codex';
  p.tabsDrawn();
  assert.deepStrictEqual(p.triggered[1], ['selectSubmenu', 2]);
  assert.deepStrictEqual(p.called, [['OnFetchCodexInfoForUnit', 'peewee_unit_id']]);
  // Later draws of the tabs ask for nothing more.
  p.tabsDrawn();
  assert.strictEqual(p.triggered.length, 2);
  assert.strictEqual(p.called.length, 1);
});

test('the Codex loaded again on its default unit is asked for the unit again, until it shows it', () => {
  const p = page('codex');
  p.nav.go({ view: 'codex', tab: 2, unit: 'peewee_unit_id' });
  p.tabsDrawn();
  p.codexShows('seedling_unit_id');
  assert.strictEqual(p.called.length, 2);
  p.codexShows('peewee_unit_id');
  p.codexShows('seedling_unit_id');   // the player's own click afterwards
  assert.strictEqual(p.called.length, 2);
});

test('a unit asked for long ago is not asked for again', () => {
  const p = page('codex');
  p.nav.go({ view: 'codex', unit: 'peewee_unit_id' });
  p.tabsDrawn();
  p.later(ProLeakNavigate.Wait);
  p.codexShows('seedling_unit_id');
  assert.strictEqual(p.called.length, 1);
});

test('already in the view, the tab is picked from the tabs drawn before; a name it lacks picks none', () => {
  const p = page('codex');
  p.tabsDrawn();
  p.nav.go({ view: 'codex', tab: 'king' });
  assert.deepStrictEqual(p.triggered, [['selectSubmenu', 4]]);
  p.nav.go({ view: 'codex', tab: 'Shop' });
  assert.strictEqual(p.triggered.length, 1);
  assert.strictEqual(p.nav.tabId([], 3), 3);
});
