'use strict';
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const ProLeakParty = require('../party.js');

const LEA = { key: 'l', playFabId: 'LEAPF', steam: '1', name: 'Lea', image: 'icons/Lea.png', playingAs: '' };
const ANN = { key: 'a', playFabId: 'ANNPF', steam: '2', name: 'Ann', image: 'icons/Ann.png', playingAs: '' };
const PAL = { key: 'p', playFabId: 'PALPF', name: 'Pal', image: 'icons/Pal.png' };
const ME = { key: 'm', playFabId: 'MEPF', name: 'Me', image: 'icons/Me.png' };

// The game's refreshParty handler as bindings.js has it: globalState from the party, the sidebar's
// binding in between.
function gameHandler(win) {
  return function (party) {
    win.globalState.party = party;
    win.bindings.refreshParty(party);
    win.globalState.partyLeader = party[0].playFabId;
    win.globalState.partyPlayFabIds = party.map((m) => m.playFabId);
    win.globalState.partyDisplayNames = party.map((m) => m.name);
  };
}

// The menu page: the sidebar's binding, the game's handler registered first, then ProLeak.
function page(handler) {
  const drawn = [];
  const sent = [];
  const listeners = {};
  const engine = {
    on(name, fn) { (listeners[name] = listeners[name] || []).push(fn); },
    trigger(name, ...args) { (listeners[name] || []).forEach((fn) => fn(...args)); },
  };
  const win = {
    bindings: { refreshParty(party) { drawn.push(party.map((m) => m.name)); } },
    globalState: { party: [ME, PAL], partyLeader: 'MEPF', partyPlayFabIds: ['MEPF', 'PALPF'], partyDisplayNames: ['Me', 'Pal'],
      partySizeLimit: 4, partyLeaderEnabled: false },
  };
  engine.on('refreshParty', (handler || gameHandler)(win));
  const party = ProLeakParty.create(win, engine, (m) => sent.push(m));
  // The sidebar mounts again and assigns its own binding: ProLeak still hears it.
  win.bindings.refreshParty = function (p) { drawn.push(p.map((m) => m.name)); };
  return { win, engine, party, drawn, sent };
}

test('an active lobby shows its members, the leader first, and the game menus act on them', () => {
  const p = page();
  p.party.set({ active: true, lock: false, members: [LEA, ANN] });
  assert.deepStrictEqual(p.drawn.at(-1), ['Lea', 'Ann']);
  const gs = p.win.globalState;
  assert.deepStrictEqual([gs.partyLeader, gs.partyPlayFabIds, gs.partyDisplayNames, gs.partySizeLimit, gs.partyLeaderEnabled],
    ['LEAPF', ['LEAPF', 'ANNPF'], ['Lea', 'Ann'], 8, true]);
});

test('an official party sent while in a lobby is kept out of sight', () => {
  const p = page();
  p.party.set({ active: true, lock: false, members: [LEA, ANN] });
  p.engine.trigger('refreshParty', [PAL, ME]);
  assert.deepStrictEqual(p.drawn.at(-1), ['Lea', 'Ann']);
  assert.deepStrictEqual([p.win.globalState.partyLeader, p.win.globalState.partyDisplayNames], ['LEAPF', ['Lea', 'Ann']]);
});

test('leaving the lobby shows the official party again, the last one the game sent', () => {
  const p = page();
  p.party.set({ active: true, lock: true, members: [LEA, ANN] });
  p.engine.trigger('refreshParty', [PAL, ME]);
  p.party.set({ active: false, lock: false, members: [] });
  assert.deepStrictEqual(p.drawn.at(-1), ['Pal', 'Me']);
  const gs = p.win.globalState;
  assert.deepStrictEqual([gs.partyLeader, gs.partyDisplayNames, gs.partySizeLimit, gs.partyLeaderEnabled], ['PALPF', ['Pal', 'Me'], 4, false]);
  p.engine.trigger('refreshParty', [ME]);
  assert.deepStrictEqual(p.drawn.at(-1), ['Me']);
});

test('the bar\'s remove, leave and invite act on the lobby while in one, and reach the game otherwise', () => {
  const p = page();
  const calls = [['OnRemoveFromParty', ['ANNPF']], ['OnLeaveParty', []], ['OnSendPartyInvite', ['Pal', false]]];
  assert.deepStrictEqual(calls.map(([n, a]) => p.party.call(n, a)), [false, false, false]);
  assert.strictEqual(p.party.trigger('searchPartyInvite'), false);
  assert.deepStrictEqual(p.sent, []);
  p.party.set({ active: true, lock: false, members: [LEA, ANN] });
  assert.deepStrictEqual(calls.map(([n, a]) => p.party.call(n, a)), [true, true, true]);
  assert.strictEqual(p.party.trigger('searchPartyInvite'), true);
  assert.deepStrictEqual(p.sent.map((m) => [m.action, m.steam]), [['remove', '2'], ['leave', undefined], ['invite', undefined], ['invite', undefined]]);
});

test('accepting an official party invite leaves the lobby and still joins the party', () => {
  const p = page();
  assert.strictEqual(p.party.call('OnAcceptPartyInvite', ['PALPF']), false);
  assert.deepStrictEqual(p.sent, []);
  p.party.set({ active: true, lock: false, members: [LEA] });
  assert.strictEqual(p.party.call('OnAcceptPartyInvite', ['PALPF']), false);
  assert.deepStrictEqual(p.sent.map((m) => m.action), ['leave']);
});

test('with another player in the lobby the official play buttons are disabled, ProLeak cards are not', () => {
  const p = page();
  const items = () => [{ name: 'Ranked', disabled: false, disabledTooltip: '' }, { name: 'proleak-mode', proleak: true, disabled: false, disabledTooltip: '' }];
  p.party.set({ active: true, lock: false, members: [LEA] });
  assert.deepStrictEqual(p.party.lock(items()).map((i) => [i.disabled, i.disabledTooltip]), [[false, ''], [false, '']]);
  assert.strictEqual(p.party.set({ active: true, lock: true, members: [LEA, ANN] }), true);
  assert.deepStrictEqual(p.party.lock(items()).map((i) => [i.disabled, i.disabledTooltip]),
    [[true, 'Leave your ProLeak lobby to play this'], [false, '']]);
  assert.strictEqual(p.party.set({ active: true, lock: true, members: [LEA, ANN] }), false);
  p.party.set({ active: false, lock: true, members: [] });
  assert.deepStrictEqual(p.party.lock(items()).map((i) => i.disabled), [false, false]);
});

test('while locked, nothing else in the menus starts or joins an official game', () => {
  const p = page();
  const starts = [['OnTrySearchGame', ['challenge']], ['OnPlayAgain', []], ['OnAcceptCustomGameInvite', ['PALPF', 'Pal']], ['OnTryJoinCustomGame', ['PALPF']]];
  const notices = [];
  p.engine.on('displayClientNotification', (header, text) => notices.push([header, text]));
  p.party.set({ active: true, lock: false, members: [LEA] });
  assert.deepStrictEqual(starts.map(([n, a]) => p.party.call(n, a)), [false, false, false, false]);
  assert.deepStrictEqual(notices, []);
  p.party.set({ active: true, lock: true, members: [LEA, ANN] });
  assert.deepStrictEqual(starts.map(([n, a]) => p.party.call(n, a)), [true, true, true, true]);
  assert.deepStrictEqual(notices, starts.map(() => ['Multiplayer', 'Leave your ProLeak lobby to play this']));
  assert.deepStrictEqual(p.sent, []);
  assert.strictEqual(p.party.call('OnTryCancelSearchGame', []), false);
});

test('a search still running when the lock comes is cancelled, once', () => {
  const p = page();
  let cancels = 0;
  p.engine.on('tryCancelSearchGame', () => { cancels += 1; });
  p.party.set({ active: true, lock: true, members: [LEA, ANN] });
  assert.strictEqual(cancels, 0);
  p.party.set({ active: true, lock: false, members: [LEA] });
  p.win.globalState.searchingForMatch = true;
  p.party.set({ active: true, lock: true, members: [LEA, ANN] });
  p.party.set({ active: true, lock: true, members: [LEA, ANN] });
  assert.strictEqual(cancels, 1);
});

// The game's own refreshParty handler, from the game folder in GAME.
const bindingsFile = path.join(process.env.GAME || '', 'Legion TD 2_Data', 'uiresources', 'AeonGT', 'hud', 'js', 'bindings.js');

test('the game\'s own refreshParty handler leaves the lobby in place', { skip: !fs.existsSync(bindingsFile) && 'no game in GAME' }, () => {
  const source = fs.readFileSync(bindingsFile, 'utf8');
  const start = source.indexOf("engine.on('refreshParty', function (party) {");
  assert.ok(start >= 0, 'the game has no refreshParty handler');
  const body = source.slice(start + "engine.on('refreshParty', ".length, source.indexOf('\n})', start) + 2);
  const real = (win) => new Function('globalState', 'bindings', 'engine', 'return ' + body)(win.globalState, win.bindings, { call() {} });
  const p = page((win) => function (party) { return real(win)(party); });
  p.party.set({ active: true, lock: false, members: [LEA, ANN] });
  p.engine.trigger('refreshParty', [PAL, ME]);
  assert.deepStrictEqual(p.drawn.at(-1), ['Lea', 'Ann']);
  assert.deepStrictEqual([p.win.globalState.partyLeader, p.win.globalState.partyPlayFabIds], ['LEAPF', ['LEAPF', 'ANNPF']]);
  p.party.set({ active: false, lock: false, members: [] });
  assert.deepStrictEqual([p.drawn.at(-1), p.win.globalState.partyLeader], [['Pal', 'Me'], 'PALPF']);
});
