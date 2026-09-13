'use strict';
const test = require('node:test');
const assert = require('node:assert');
const OptionsBack = require('../optionsback.js');

// The game's page, reduced to its options, its question and its event hub; the game's own
// listeners come first, as on the real page.
function game() {
  const listeners = {};
  const engine = {
    on: (name, fn) => { (listeners[name] = listeners[name] || []).push(fn); },
    trigger: (name, ...args) => (listeners[name] || []).forEach((fn) => fn(...args)),
  };
  const asked = [];
  const win = {
    options: {},
    loc: (key, fallback) => fallback,
    loadPopupYesCancel: (title, text, yes, no) => asked.push({ title, yes, no }),
  };
  engine.on('loadOptions', (opts) => { for (const k in opts) { win.options[k] = opts[k].value; } });
  engine.on('setOptionsValue', (key, value) => { win.options[key] = value; });
  OptionsBack.install(win, engine);
  return { win, engine, asked };
}

function back(g) {
  let left = 0;
  g.win.loadPopupYesCancel('Go back without saving?', '', () => { left++; }, () => {});
  return left;
}

test('Back from options nobody changed goes back without asking', () => {
  const g = game();
  g.engine.trigger('loadOptions', { volume: { optionType: 'range', value: 50 }, lang: { optionType: 'choice', value: 'en' } });
  g.engine.trigger('setOptionsValue', 'hotkey_q', 'Q');
  assert.strictEqual(back(g), 1);
  assert.strictEqual(g.asked.length, 0);
  // A slider gives its value back as text: the same value.
  g.win.options.volume = '50';
  assert.strictEqual(back(g), 1);
});

test('Back from a changed option asks as the game does, and not once it is set back', () => {
  const g = game();
  g.engine.trigger('loadOptions', { volume: { optionType: 'range', value: 50 } });
  g.win.options.volume = '70';
  assert.strictEqual(back(g), 0);
  assert.strictEqual(g.asked.length, 1);
  g.win.options.volume = 50;
  assert.strictEqual(back(g), 1);
  g.win.options.added = 'x';
  assert.strictEqual(back(g), 0);
});

test('before the game loaded its options, and for any other question, the game asks', () => {
  const g = game();
  assert.strictEqual(back(g), 0);
  g.engine.trigger('loadOptions', {});
  g.win.loadPopupYesCancel('Leave the lobby?', '', () => {}, () => {});
  assert.strictEqual(g.asked.length, 2);
});
