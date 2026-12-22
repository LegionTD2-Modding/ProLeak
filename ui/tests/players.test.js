'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakPlayers = require('../players.js');

function page() {
  const follow = {};
  const sent = [];
  const p = { sent, queue: 'Normal' };
  ProLeakPlayers.create({ after: (names, fn) => names.forEach((n) => { follow[n] = fn; }) }, () => p.queue, (m) => sent.push(m));
  // A view as the game's React hands it: its props, its state and whether it is on the page.
  const view = (name, props, state) => {
    const v = { props, state, mounted: true, isMounted: () => v.mounted };
    v.draw = (change) => { Object.assign(v.state, change); follow[name](v); return v; };
    // The page tells a view went on the next tick, without saying which.
    v.close = () => { v.mounted = false; follow[name](null); };
    return v;
  };
  p.profile = (state) => view('ProfileOverview', {}, Object.assign({ placeholderText: '' }, state));
  p.card = (player, state) => view('LoadingSticker', { player }, Object.assign({ name: '', disabled: false }, state));
  p.resize = () => Object.keys(follow).forEach((n) => follow[n](undefined));
  return p;
}

const ann = { name: 'Ann', playFabId: 'A1' };
const bob = { name: 'Bob', playFabId: 'B2' };
const shown = (p) => ({ op: 'profile.shown', id: 'core/players', name: p.name, player_id: p.playFabId });
const hidden = (p) => ({ op: 'profile.hidden', id: 'core/players', player_id: p.playFabId });
const loading = (slot, name, queue) => ({ op: 'loading.player_shown', id: 'core/players', slot, name, queue: queue || 'Normal' });

test('a profile is told once however often it is drawn, and its going too', () => {
  const p = page();
  const v = p.profile({ profile: ann }).draw();
  v.draw({ queueType: 1 });
  p.resize();
  v.close();
  v.close();
  assert.deepStrictEqual(p.sent, [shown(ann), hidden(ann)]);
});

test('while the next profile loads, the previous one the view still holds is not told', () => {
  const p = page();
  const v = p.profile({ profile: ann, placeholderText: 'Loading' }).draw();
  assert.deepStrictEqual(p.sent, []);
  v.draw({ profile: bob, placeholderText: '' });
  assert.deepStrictEqual(p.sent, [shown(bob)]);
});

test('another player searched in an open profile hides the first', () => {
  const p = page();
  const v = p.profile({ profile: ann }).draw();
  v.draw({ placeholderText: 'Loading' });
  v.draw({ profile: bob, placeholderText: '' });
  assert.deepStrictEqual(p.sent, [shown(ann), hidden(ann), shown(bob)]);
});

test('a profile opened as another closes stays shown', () => {
  const p = page();
  const old = p.profile({ profile: ann }).draw();
  p.profile({ profile: bob }).draw();
  old.close();
  assert.deepStrictEqual(p.sent, [shown(ann), hidden(ann), shown(bob)]);
});

test('a profile without a player is not told', () => {
  const p = page();
  p.profile({ profile: null }).draw();
  p.profile({ profile: { name: '', playFabId: 'A1' } }).draw();
  p.profile({ profile: { name: 'Ann' } }).draw();
  assert.deepStrictEqual(p.sent, []);
});

test('each loading card is told once its name is known, and again when its name or queue changes', () => {
  const p = page();
  const first = p.card(1).draw();
  const fifth = p.card(5, { name: ' Bob ' }).draw();
  first.draw({ name: 'Ann' });
  first.draw({ progress: 0.5 });
  p.queue = 'Classic';
  first.draw({ progress: 1 });
  fifth.draw({ name: 'Bobby' });
  assert.deepStrictEqual(p.sent, [loading(5, 'Bob'), loading(1, 'Ann'), loading(1, 'Ann', 'Classic'), loading(5, 'Bobby', 'Classic')]);
});

test('the next loading screen tells the same players again', () => {
  const p = page();
  p.card(1, { name: 'Ann' }).draw().close();
  p.card(1, { name: 'Ann' }).draw();
  assert.deepStrictEqual(p.sent, [loading(1, 'Ann'), loading(1, 'Ann')]);
});

test('a card the game leaves out is told when it is back', () => {
  const p = page();
  const v = p.card(1, { name: 'Ann', disabled: true }).draw();
  assert.deepStrictEqual(p.sent, []);
  v.draw({ disabled: false });
  v.draw({ disabled: true });
  v.draw({ disabled: false });
  assert.deepStrictEqual(p.sent, [loading(1, 'Ann'), loading(1, 'Ann')]);
});
