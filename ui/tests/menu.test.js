'use strict';
const test = require('node:test');
const assert = require('node:assert');
const { splice } = require('../menu.js');

const item = (name, displayName) => ({ name, displayName });
const stock = () => [item('play', 'Multiplayer'), false, item('profile', 'Profile'), item('guild', 'Guild'),
  item('', 'Patchnotes'), item('', '')];
const names = (arr) => arr.map((x) => (x === false ? 'FALSE' : x.displayName));

test('default entries go before the promo slot, in registration order', () => {
  const out = splice(stock(), [{ item: item('proleak:a', 'Mods') }, { item: item('proleak:b', 'Other') }]);
  assert.deepStrictEqual(names(out), ['Multiplayer', 'FALSE', 'Profile', 'Guild', 'Patchnotes', 'Mods', 'Other', '']);
});

test('without a promo slot entries go at the end', () => {
  const items = [item('play', 'Multiplayer'), item('guild', 'Guild')];
  assert.deepStrictEqual(names(splice(items, [{ item: item('x', 'Mods') }])), ['Multiplayer', 'Guild', 'Mods']);
});

test('after and before anchor on names, keeping order for one anchor', () => {
  const out = splice(stock(), [
    { after: 'profile', item: item('x', 'A1') },
    { after: 'profile', item: item('y', 'A2') },
    { before: 'play', item: item('z', 'B') },
  ]);
  assert.deepStrictEqual(names(out), ['B', 'Multiplayer', 'FALSE', 'Profile', 'A1', 'A2', 'Guild', 'Patchnotes', '']);
});

test('a missing anchor falls back to the default position', () => {
  const out = splice(stock(), [{ after: 'nope', item: item('x', 'Lost') }]);
  assert.deepStrictEqual(names(out), ['Multiplayer', 'FALSE', 'Profile', 'Guild', 'Patchnotes', 'Lost', '']);
});

test('the game array is not mutated', () => {
  const items = stock();
  splice(items, [{ item: item('x', 'Mods') }]);
  assert.strictEqual(items.length, 6);
});

test('plugin items go above the in-game Quit and Return to game buttons', () => {
  const game = [{ name: 'ff' }, { name: 'codex' }, { name: 'options' }, { name: 'Quit' }, { name: 'Return to game' }];
  const out = splice(game, [{ item: { name: 'proleak:core/menu/1' } }, { item: { name: 'proleak:a.b/menu/2' } }]);
  assert.deepStrictEqual(out.map((i) => i.name),
    ['ff', 'codex', 'options', 'proleak:core/menu/1', 'proleak:a.b/menu/2', 'Quit', 'Return to game']);
});
