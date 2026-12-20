'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakLobbyGame = require('../lobbygame.js');

// The game's page: the masthead's pause handler, the popup bindings as the popup component
// assigns them on mount, and the game's quit menu.
function page() {
  const listeners = {};
  const timers = [];
  const engine = {
    on(name, fn) { (listeners[name] = listeners[name] || []).push(fn); },
    trigger(name, ...args) { (listeners[name] || []).forEach((fn) => fn(...args)); },
  };
  const shown = [];
  const popups = [];
  const win = {
    bindings: {},
    quitMenu: [{ name: 'quit' }],
    setTimeout(fn) { timers.push(fn); },
  };
  engine.on('refreshMastheadPauseValue', (v) => shown.push(v));
  const game = ProLeakLobbyGame.create(win, engine);
  // The popup component mounts after ProLeak's scripts ran.
  win.bindings.loadPopup = (name) => popups.push(['named', name]);
  win.bindings.loadPopupExplicit = (header, description, behavior, items, a, b, c, silent, settings) =>
    popups.push(['explicit', header, description, items, settings]);
  const run = () => { while (timers.length) { timers.shift()(); } };
  return { win, engine, game, shown, popups, run };
}

test('a friend in the leader\'s game sees no pause button when only the leader pauses', () => {
  const p = page();
  p.game.set({ leader_pauses: true });
  p.engine.trigger('refreshMastheadPauseValue', 1);
  p.run();
  assert.strictEqual(p.shown.at(-1), 0);
  p.engine.trigger('refreshMastheadPauseValue', 2);
  p.run();
  assert.strictEqual(p.shown.at(-1), 0);
});

test('when everyone pauses the button stays, and comes back as the game last showed it', () => {
  const p = page();
  p.engine.trigger('refreshMastheadPauseValue', 2);
  p.run();
  assert.strictEqual(p.shown.at(-1), 2);
  p.game.set({ leader_pauses: true });
  p.run();
  assert.strictEqual(p.shown.at(-1), 0);
  p.game.set({ leader_pauses: false });
  p.run();
  assert.strictEqual(p.shown.at(-1), 2);
});

test('the leader quitting a game with friends is told it ends the game for everyone', () => {
  const p = page();
  p.game.set({ hosting: true });
  for (const name of ['quitpvp', 'quit']) {
    p.popups.length = 0;
    p.win.bindings.loadPopup(name);
    assert.strictEqual(p.popups.length, 1);
    const [kind, , description, items, settings] = p.popups[0];
    assert.strictEqual(kind, 'explicit');
    assert.match(description, /ENDS THE GAME FOR EVERYONE/);
    assert.strictEqual(items, p.win.quitMenu);
    assert.ok(settings.customHeaderStyle.background);
  }
});

test('other popups, and quitting without friends, stay the game\'s own', () => {
  const p = page();
  p.win.bindings.loadPopup('quitpvp');
  p.game.set({ hosting: true });
  p.win.bindings.loadPopup('exit');
  assert.deepStrictEqual(p.popups, [['named', 'quitpvp'], ['named', 'exit']]);
});
