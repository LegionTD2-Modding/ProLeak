'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakOverview = require('../overview.js');

function node(tag, className, style) {
  return {
    nodeType: 1, tagName: tag.toUpperCase(), className: className || '', id: '', style: Object.assign({}, style), attrs: {}, children: [],
    parentNode: null, textContent: '', listeners: {},
    setAttribute(k, v) { this.attrs[k] = String(v); },
    getAttribute(k) { return k in this.attrs ? this.attrs[k] : null; },
    removeAttribute(k) { delete this.attrs[k]; },
    appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
    addEventListener(name, fn) { this.listeners[name] = fn; },
  };
}

const all = (n) => [n].concat(...n.children.map(all));
const byClass = (root, cls) => all(root).filter((n) => (' ' + n.className + ' ').indexOf(' ' + cls + ' ') >= 0);
const texts = (root, cls) => byClass(root, cls).map((n) => n.textContent);

function page(hooks) {
  const body = node('body');
  // The game's popup: its header (the emblem is its background) holds an h1, which holds the title.
  const header = body.appendChild(node('div', 'header', { background: 'url(hud/img/victory/DefeatBG.png)' }));
  const banner = header.appendChild(node('h1')).appendChild(node('div', 'defeat', { paddingTop: '35.18vh' }));
  const row = body.appendChild(node('div', 'defeat'));        // a match history row's result: not the banner
  const handlers = {};
  const doc = {
    body,
    listeners: {},
    createElement: (t) => node(t),
    getElementById: (id) => all(body).find((n) => n.id === id) || null,
    querySelectorAll: (sel) => (sel === '[data-proleak-banner]'
      ? all(body).filter((n) => n.getAttribute('data-proleak-banner') !== null)
      : all(body).filter((n) => n.tagName === 'DIV' && /(^| )(victory|defeat)( |$)/.test(n.className))),
    addEventListener(name, fn) { this.listeners[name] = fn; },
  };
  const engine = { on: (name, fn) => { handlers[name] = fn; } };
  const sent = [];
  const calls = [];
  const o = ProLeakOverview.create(doc, (m) => sent.push(m), engine, () => 1, () => {}, Object.assign({
    focus: (p, r, m) => calls.push(['focus', p, r, m]), advanced: (on) => calls.push(['advanced', on]),
    simpleRatingImage: (r) => (r >= 1600 ? 'hud/img/icons/Ranks/Simple/Platinum.png' : 'hud/img/icons/Ranks/Simple/Gold.png'), queue: () => 'Normal',
  }, hooks || {}));
  return { doc, header, banner, row, handlers, sent, calls, o };
}

const INFO = {
  westRows: [{ key: 1, name: '<b>Kidev</b>', rolls: ['icons/A.png', 'icons/B.png'], opening: [{ icon: 'hud/img/icons/B.png', count: 2 }],
    gold: 67, mythium: 8, workers: 7.04, income: 45, value: 425, netWorth: 900, lostToLeaks: 3, gainedFromLeaks: 4, leakValue: 5, catchValue: 6,
    totalMythium: 120, countryCode: 'fr', legionSpell: 'icons/Spell.png', rerollsRemaining: 1, rerollsMax: 3 },
  { key: 2, name: 'Bot', rolls: [], gold: 1, mythium: 2, workers: 3, income: 4, value: 5, rerollsRemaining: 0, rerollsMax: 3 }],
  eastRows: [{ key: 5, name: 'East', rolls: [], gold: 9, mythium: 9, workers: 9, income: 9, value: 9, rerollsRemaining: 2, rerollsMax: 3 },
    { key: 6, name: 'Six', rolls: [], gold: 9, mythium: 9, workers: 9, income: 9, value: 9, rerollsRemaining: 3, rerollsMax: 3 }],
};
const STACKRANK = [{ number: 1, color: '#ff0303', score: 1520, rating: 2310, leakRatioFirstNumber: 2, leakRatioSecondNumber: 1, shutdownBounty: 40, clientOnlyExtras: {} },
  { number: 5, color: 'red; background: url(x)', score: 900, rating: 0, leakRatioFirstNumber: 0, leakRatioSecondNumber: 3, clientOnlyExtras: {} }];
const PLAYERS = { players: [
  { player: 1, name: 'Kidev', color: '#ff0303', legion: 'icons/Element.png', defender: 5, attacker: 6, decision: 2, rating: 1650, showRanks: true, queuedWorkers: 2,
    mercenaries: [{ image: 'icons/Snail.png', amount: 2, queued: false }, { image: 'icons/Lizard.png', amount: 1, queued: true }],
    king: [{ image: 'icons/KingAttack.png', amount: 1, queued: true }], received: { 3: 40 },
    recommended: { yellowMin: 300, greenMin: 380, greenMax: 470, yellowMax: 520 } },
  { player: 2, name: 'Bot', color: '#0042ff', defender: 6, attacker: 5, decision: 3, mercenaries: [], king: [] },
  { player: 5, name: 'East', color: 'red; background: url(x)', defender: 2, attacker: 1, decision: 1, mercenaries: [], king: [] },
  { player: 6, name: 'Six', color: '#e55bb0', defender: 1, attacker: 2, decision: 1, mercenaries: [{ image: 'icons/Brute.png', amount: 3, queued: false }], king: [] },
] };
const HALVES = { panes: [{ area: [0, 0, 0.5, 1], players: [1, 2], king: false }, { area: [0.5, 0, 0.5, 1], players: [5, 6], king: true }] };

function watched(p, layout) {
  p.o.state({ shown: true, watching: true });
  p.handlers.refreshSpectatorScoreboard(INFO);
  p.handlers.refreshPlayerStackrank(STACKRANK);
  p.o.players(PLAYERS);
  p.o.layout(layout || HALVES);
}

test('while the overview shows, the HUD is laid out for watching and the end banner is hidden, the rest kept', () => {
  const p = page();
  p.o.state({ shown: true, watching: true });
  assert.match(p.doc.body.className, /\bproleak-overview\b/);
  assert.match(p.doc.body.className, /\bproleak-watching\b/);
  // The whole header goes, its emblem (its background) with the title.
  assert.strictEqual(p.header.style.visibility, 'hidden');
  assert.strictEqual(p.header.style.background, 'url(hud/img/victory/DefeatBG.png)');
  assert.strictEqual(p.row.style.visibility, undefined);
  p.o.state({ shown: false, watching: true });
  assert.doesNotMatch(p.doc.body.className, /\bproleak-overview\b/);
  assert.match(p.doc.body.className, /\bproleak-watching\b/);
  assert.strictEqual(p.header.style.visibility, '');
  assert.strictEqual(p.header.getAttribute('data-proleak-banner'), null);
});

test('the standard view gets one board across the bottom, every player in the order the panes give', () => {
  const p = page();
  watched(p, { standard: true, panes: [{ area: [0, 0, 1, 1], players: [2, 1, 5, 6], king: false }] });
  p.o.state({ shown: false, watching: true });
  const boards = byClass(p.doc.body, 'proleak-board');
  assert.strictEqual(boards.length, 1);
  assert.strictEqual(boards[0].style.bottom, '0vh');
  assert.match(boards[0].className, /\bproleak-board-standard\b/);
  assert.deepStrictEqual(texts(boards[0], 'proleak-board-name-text'), ['Bot', 'Kidev', 'East', 'Six']);
});
test('each pane gets its own board under it, names alone in each player own colour, a colour the page cannot trust left white', () => {
  const p = page();
  watched(p);
  const boards = byClass(p.doc.body, 'proleak-board');
  assert.deepStrictEqual(boards.map((b) => b.style.left), ['0vw', '50vw']);
  assert.doesNotMatch(boards[0].className, /\bproleak-board-standard\b/);
  assert.deepStrictEqual(texts(boards[0], 'proleak-board-name-text'), ['Kidev', 'Bot']);
  const names = byClass(boards[0], 'proleak-board-name-text').concat(byClass(boards[1], 'proleak-board-name-text'));
  assert.deepStrictEqual(names.map((n) => n.style.color), ['#ff0303', '#0042ff', '#ffffff', '#e55bb0']);
  // A line under a king's pane still names its player for the mouse.
  assert.strictEqual(byClass(boards[1], 'proleak-board-row')[0].getAttribute('data-proleak-player'), '5');
});
test('in 4v4 each quarter has its own board at its foot, with its titles over the line\'s own columns', () => {
  const p = page();
  watched(p, { panes: [{ area: [0, 0, 0.5, 0.5], players: [1, 2], king: false }, { area: [0.5, 0, 0.5, 1], players: [5, 6], king: true },
    { area: [0, 0.5, 0.5, 0.5], players: [5, 6], king: false }] });
  const boards = byClass(p.doc.body, 'proleak-board');
  assert.deepStrictEqual(boards.map((b) => b.style.bottom), ['50vh', '0vh', '0vh']);
  assert.ok(boards.every((b) => byClass(b, 'proleak-board-head').length === 1));
  const head = byClass(boards[0], 'proleak-board-head')[0];
  const line = byClass(boards[0], 'proleak-board-row')[0];
  assert.deepStrictEqual(head.children.map((c) => c.attrs['data-proleak-column']), line.children.map((c) => c.attrs['data-proleak-column']));
});
const COLUMNS = ['name', 'legion', 'fighters', 'gold', 'mythium', 'workers', 'income', 'value', 'rerolls'];
const Q_COLUMNS = ['name', 'legion', 'fighters', 'spell', 'netWorth', 'gainedFromLeaks', 'leakValue', 'catchValue', 'totalMythium', 'rerolls', 'power'];

test('a line holds how the player sends, their name, rank and flame, legion, fighters, resources and rerolls', () => {
  const p = page();
  watched(p);
  const line = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row')[0];
  assert.deepStrictEqual(line.children.map((c) => c.attrs['data-proleak-column']), COLUMNS);
  const at = (key) => line.children[COLUMNS.indexOf(key)];
  assert.deepStrictEqual(['gold', 'mythium', 'income', 'value'].map((k) => at(k).textContent), ['67', '8', '45', '425']);
  // The workers, then those queued after them, smaller and grey.
  assert.strictEqual(byClass(at('workers'), 'proleak-board-workers')[0].textContent, '7');
  assert.deepStrictEqual(texts(at('workers'), 'proleak-board-queued'), [' +2']);
  assert.strictEqual(at('rerolls').textContent, '1/3');
  assert.strictEqual(byClass(p.doc.body, 'proleak-board-flag-icon').length, 0);
  // How the player sends, the name, then the rank's icon (its rating under the mouse), then the game's flame for a shutdown bounty.
  assert.deepStrictEqual(at('name').children.map((c) => c.className),
    ['proleak-board-send proleak-board-income', 'proleak-board-name-text', 'proleak-board-rank', 'proleak-board-icon proleak-board-fire']);
  assert.strictEqual(byClass(at('name'), 'proleak-board-rank')[0].attrs.title, '1650');
  assert.strictEqual(at('name').children[3].attrs.src, 'hud/img/small-icons/fire.png');
  const east = byClass(byClass(p.doc.body, 'proleak-board')[1], 'proleak-board-row')[0];
  assert.strictEqual(byClass(east, 'proleak-board-fire').length, 0);
  // How the player sends: the mark alone, no word: a green tick, a red one, the Mythium to save.
  const marks = byClass(p.doc.body, 'proleak-board-row').map((r) => byClass(r, 'proleak-board-send')[0]);
  assert.deepStrictEqual(marks.map((m) => m.children.map((c) => c.attrs.src)), [['hud/img/ui/accept-check.png'], ['hud/img/ui/accept-check-red.png'],
    ['hud/img/smartping/save.png'], ['hud/img/smartping/save.png']]);
  assert.deepStrictEqual(texts(line, 'proleak-board-send').filter((t) => t), []);
});

test('Q puts the legion spell, the leak totals in place of the resources and the power score, and Q again takes them back', () => {
  const p = page();
  watched(p);
  p.o.key({ key: 'q' });
  const line = () => byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row')[0];
  const keys = () => line().children.map((c) => c.attrs['data-proleak-column']);
  const head = () => byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-head')[0];
  assert.deepStrictEqual(keys(), Q_COLUMNS);
  assert.deepStrictEqual(head().children.map((c) => c.attrs['data-proleak-column']), Q_COLUMNS);
  assert.deepStrictEqual(line().children.slice(4, 9).map((c) => c.textContent), ['900', '4', '5', '6', '120']);
  assert.strictEqual(head().children[4].textContent, 'Worth');
  assert.strictEqual(head().children[4].attrs.title, 'Net Worth');
  const at = (key) => line().children[Q_COLUMNS.indexOf(key)];
  assert.strictEqual(byClass(at('spell'), 'proleak-board-icon')[0].attrs.src, 'hud/img/icons/Spell.png');
  // The legion spell's title is the game's own mark for it; the name, legion and fighters have none.
  const title = (key) => head().children[Q_COLUMNS.indexOf(key)];
  assert.strictEqual(byClass(title('spell'), 'proleak-board-icon')[0].attrs.src, 'hud/img/spectator/LegionSpell.png');
  ['name', 'legion', 'fighters'].forEach((k) => {
    assert.match(title(k).className, /\bproleak-board-blank\b/);
    assert.deepStrictEqual(all(title(k)).filter((n) => n.textContent && n.className !== 'proleak-board-sizer' && !/sizer/.test(n.parentNode && n.parentNode.className || '')).map((n) => n.textContent), []);
  });
  // The power score, then the leak ratio; its title the game's power score icon.
  const power = byClass(at('power'), 'proleak-board-score')[0];
  assert.deepStrictEqual(power.children.map((c) => c.className), ['', 'proleak-board-ratio']);
  assert.deepStrictEqual(texts(line(), 'proleak-board-ratio'), [' (2/1)']);
  assert.match(line().children[line().children.length - 1].className, /proleak-board-power-cell/);
  assert.strictEqual(head().children[Q_COLUMNS.indexOf('power')].children[0].attrs.src, 'hud/img/small-icons/powerscore.png');
  p.o.key({ key: 'q' });
  assert.deepStrictEqual(keys(), COLUMNS);
  assert.strictEqual(byClass(p.doc.body, 'proleak-board-power-cell').length, 0);
  assert.strictEqual(byClass(p.doc.body, 'proleak-board-spell-cell').length, 0);
});

test('the mouse on a legion shows the spell its player chose; one who has not chosen shows none', () => {
  const p = page();
  watched(p);
  const lines = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row');
  const legion = (l) => l.children[COLUMNS.indexOf('legion')];
  assert.match(legion(lines[0]).className, /\bproleak-board-tip-cell\b/);
  const tip = byClass(legion(lines[0]), 'proleak-board-choices');
  assert.strictEqual(tip.length, 1);
  assert.strictEqual(byClass(tip[0], 'proleak-board-icon')[0].attrs.src, 'hud/img/icons/Spell.png');
  assert.deepStrictEqual(all(tip[0]).filter((n) => n.tagName === 'SPAN').map((n) => n.textContent), [' Spell']);
  assert.strictEqual(byClass(legion(lines[1]), 'proleak-board-choices').length, 0);
});

test('each column is as wide as its widest cell so far, on every board, and never narrower', () => {
  // Cells measure as wide as their text: 8 pixels a character.
  const p = page();
  const make = p.doc.createElement;
  const width = (n) => all(n).reduce((sum, c) => sum + String(c.textContent || '').length * 8, 0);
  p.doc.createElement = (t) => Object.assign(make(t), { getBoundingClientRect() { return { width: width(this) }; } });
  watched(p);
  const names = () => byClass(p.doc.body, 'proleak-board-name').map((c) => c.style.minWidth);
  // 'Kidev' is the longest name of either board: every name column takes its width.
  assert.deepStrictEqual(names(), ['40px', '40px', '40px', '40px']);
  // A longer name widens every board's column; it never shrinks back.
  p.o.players({ players: PLAYERS.players.map((x) => (x.player === 2 ? Object.assign({}, x, { name: 'Rastapopulous' }) : x)) });
  assert.deepStrictEqual(names(), ['104px', '104px', '104px', '104px']);
  p.o.players(PLAYERS);
  assert.deepStrictEqual(names(), ['104px', '104px', '104px', '104px']);
});
test('a line shows its latest fighters after how many older ones it leaves out; the mouse on them shows the roll, over the board', () => {
  const p = page({ height: () => 1000 });
  const rows = Object.assign({}, INFO, { westRows: [Object.assign({}, INFO.westRows[0], { rolls: 'ABCDEFGHIJ'.split('').map((c) => 'icons/' + c + '.png') })] });
  p.o.state({ shown: false, watching: true });
  p.handlers.refreshSpectatorScoreboard(rows);
  p.o.layout({ panes: [{ area: [0, 0, 1, 1], players: [1], king: false }] });
  const fighters = () => byClass(p.doc.body, 'proleak-board-fighters')[0];
  assert.deepStrictEqual(texts(fighters(), 'proleak-board-more'), ['+2']);
  assert.deepStrictEqual(byClass(fighters(), 'proleak-board-icon').map((i) => i.attrs.src.slice(-5)), 'CDEFGHIJ'.split('').map((c) => c + '.png'));
  assert.strictEqual(byClass(fighters(), 'proleak-board-opener').length, 0);
  const cell = byClass(p.doc.body, 'proleak-board-fighters-cell')[0];
  cell.getBoundingClientRect = () => ({ left: 300, top: 900, width: 150, height: 18 });
  p.doc.listeners.mouseover({ target: fighters().children[1] });
  const all = p.doc.getElementById('proleak-board-all-fighters');
  assert.strictEqual(byClass(all, 'proleak-board-icon').length, 10);
  assert.deepStrictEqual(byClass(all, 'proleak-board-opener').map((i) => i.attrs.src), ['hud/img/icons/B.png']);
  assert.deepStrictEqual([all.style.left, all.style.bottom], ['300px', '102px']);
  // The line itself keeps its size.
  assert.strictEqual(byClass(fighters(), 'proleak-board-icon').length, 8);
  p.doc.listeners.mouseover({ target: p.doc.body });
  assert.strictEqual(p.doc.getElementById('proleak-board-all-fighters'), null);
});

test('the mouse on a line\'s fighters shows how many of each stand on the lane, each upgrade beside the fighter it comes from', () => {
  const p = page({ height: () => 1000 });
  const rows = Object.assign({}, INFO, { westRows: [Object.assign({}, INFO.westRows[0], { rolls: ['icons/A.png', 'icons/B.png'] })] });
  p.o.state({ shown: false, watching: true });
  p.handlers.refreshSpectatorScoreboard(rows);
  p.o.players({ players: [{ player: 1, name: 'one', lane: [
    { icon: 'hud/img/icons/A.png', count: 2, first: true }, { icon: 'hud/img/icons/A2.png', count: 1, first: false },
    { icon: 'hud/img/icons/B.png', count: 0, first: true }, { icon: '../x.png', count: 4, first: false },
  ] }] });
  p.o.layout({ panes: [{ area: [0, 0, 1, 1], players: [1], king: false }] });
  const cell = byClass(p.doc.body, 'proleak-board-fighters-cell')[0];
  cell.getBoundingClientRect = () => ({ left: 300, top: 900, width: 150, height: 18 });
  // Even a line showing every fighter shows the box.
  p.doc.listeners.mouseover({ target: byClass(p.doc.body, 'proleak-board-fighters')[0] });
  const box = p.doc.getElementById('proleak-board-all-fighters');
  const groups = byClass(box, 'proleak-board-lane-group');
  assert.deepStrictEqual(groups.map((g) => byClass(g, 'proleak-board-icon').map((i) => i.attrs.src)),
    [['hud/img/icons/A.png', 'hud/img/icons/A2.png'], ['hud/img/icons/B.png']]);
  assert.deepStrictEqual(texts(box, 'proleak-board-count'), ['2', '1', '0']);
  assert.deepStrictEqual(byClass(box, 'proleak-board-lane-none').length, 1);
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.match(css, /\.proleak-board-all-fighters \.proleak-board-icon \{ width: 36px; height: 36px; \}/);
});

test('the value shows as the game colours the recommended value; the line starts with the name and ends with the rerolls', () => {
  const p = page();
  watched(p);
  const line = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row')[0];
  const value = line.children[COLUMNS.indexOf('value')];
  assert.strictEqual(value.textContent, '425');
  assert.strictEqual(value.style.color, '#8ff110');
  assert.match(line.children[0].className, /proleak-board-name/);
  assert.strictEqual(byClass(line.children[COLUMNS.indexOf('legion')], 'proleak-board-legion')[0].children[0].attrs.src, 'hud/img/icons/Element.png');
  assert.strictEqual(line.children[line.children.length - 1].attrs['data-proleak-column'], 'rerolls');
  assert.strictEqual(byClass(line.children[COLUMNS.indexOf('name')], 'proleak-board-rank')[0].children[0].attrs.src, 'hud/img/icons/Ranks/Simple/Platinum.png');
  const head = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-head')[0];
  assert.strictEqual(head.children[COLUMNS.indexOf('value')].children[0].attrs.src, 'hud/img/icons/Value32.png');
  assert.deepStrictEqual(['name', 'fighters', 'gold'].map((k) => line.children[COLUMNS.indexOf(k)].style.textAlign), ['left', 'left', 'center']);
});
test('the mouse on a line asks for that lane and opens it as Tab does, for that player alone', () => {
  const p = page();
  watched(p);
  p.handlers.refreshSpectatorLeaks({ players: [{ key: 1 }, { key: 2 }], rows: [{ key: 1, percents: [0, 20] }, { key: 2, percents: [35, -1] }] });
  const line = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row')[0];
  p.doc.listeners.mouseover({ target: line.children[5] });
  assert.deepStrictEqual(p.sent, [{ op: 'overview.hover', id: 'core/overview', player: 1, all: false }]);
  const rows = byClass(p.doc.body, 'proleak-board-row');
  assert.match(rows[0].className, /\bopen\b/);
  // Its sides, and no other line's. Left: East's name and an arrow, in East's colour (white: it
  // cannot be trusted), then what the player sends and the king upgrades they buy, each counted,
  // the queued faded.
  const [sent, from] = byClass(rows[0], 'proleak-board-strip');
  assert.deepStrictEqual([sent, from].map((s) => s.getAttribute('data-proleak-link')), ['5', '6']);
  assert.deepStrictEqual(sent.children.map((c) => c.className), ['proleak-board-strip-name', 'proleak-board-arrow', 'proleak-board-sent',
    'proleak-board-sent proleak-board-queued', 'proleak-board-sent proleak-board-queued']);
  assert.deepStrictEqual(sent.children.slice(0, 2).map((c) => [c.textContent, c.style.color]), [['East', '#ffffff'], ['\u2190', '#ffffff']]);
  assert.deepStrictEqual(byClass(sent, 'proleak-board-sent').map((s) => [s.children[0].attrs.src, s.children[1].textContent, /queued/.test(s.className)]),
    [['hud/img/icons/Snail.png', '2', false], ['hud/img/icons/Lizard.png', '1', true], ['hud/img/icons/KingAttack.png', '1', true]]);
  // Right: what Six, who sends to the player, sends, then an arrow and Six's name in Six's colour.
  assert.deepStrictEqual(from.children.map((c) => c.className), ['proleak-board-sent', 'proleak-board-arrow', 'proleak-board-strip-name']);
  assert.deepStrictEqual(from.children.slice(1).map((c) => [c.textContent, c.style.color]), [['\u2190', '#e55bb0'], ['Six', '#e55bb0']]);
  assert.deepStrictEqual(byClass(from, 'proleak-board-sent').map((s) => [s.children[0].attrs.src, s.children[1].textContent]), [['hud/img/icons/Brute.png', '3']]);
  assert.strictEqual(rows.slice(1).reduce((n, r) => n + byClass(r, 'proleak-board-outside').length, 0), 0);
  // The waves it cleared and leaked, and the mythium sent to it, on the top bar.
  assert.deepStrictEqual(p.calls.filter((c) => c[0] === 'focus').pop(), ['focus', 1, { 1: 0, 2: 35 }, { 3: 40 }]);
  p.doc.listeners.mouseover({ target: p.doc.body });
  assert.deepStrictEqual(p.sent.pop(), { op: 'overview.hover', id: 'core/overview', player: 0, all: false });
  assert.strictEqual(byClass(p.doc.body, 'proleak-board-outside').length, 0);
});

test('with Tab on, the mouse on a line still marks that player and shows their waves on the top bar', () => {
  const p = page();
  watched(p);
  p.handlers.refreshSpectatorLeaks({ players: [{ key: 1 }, { key: 2 }], rows: [{ key: 1, percents: [0, 20] }, { key: 2, percents: [35, -1] }] });
  p.o.key({ key: 'tab' });
  const line = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row')[1];
  p.doc.listeners.mouseover({ target: line.children[1] });
  assert.deepStrictEqual(p.sent.pop(), { op: 'overview.hover', id: 'core/overview', player: 2, all: true });
  assert.deepStrictEqual(p.calls.filter((c) => c[0] === 'focus').pop(), ['focus', 2, { 1: 20 }, {}]);
});

test('Tab shows, left of every line, what the player sends alone; the mouse on a line adds whom to and who sends to them', () => {
  const p = page();
  watched(p);
  p.o.key({ key: 'tab' });
  const rows = () => byClass(p.doc.body, 'proleak-board-row');
  // Left, one strip of the player's sends and king upgrades: no name, no arrow, and nothing on the right.
  const left = byClass(rows()[0], 'proleak-board-outside-left')[0];
  assert.strictEqual(left.children.length, 1);
  const sent = left.children[0];
  assert.strictEqual(sent.getAttribute('data-proleak-link'), '5');
  assert.deepStrictEqual(sent.children.map((c) => c.className), ['proleak-board-sent', 'proleak-board-sent proleak-board-queued',
    'proleak-board-sent proleak-board-queued']);
  assert.strictEqual(byClass(p.doc.body, 'proleak-board-outside-right').length, 0);
  // Six sends a Brute; a line sending nothing shows nothing beside it.
  assert.deepStrictEqual(rows().map((r) => byClass(r, 'proleak-board-strip').length), [1, 0, 0, 1]);
  // The mouse on Bot's line: Bot's sides show whole (to Six, from East), the others' stay as Tab has them.
  p.doc.listeners.mouseover({ target: rows()[1].children[1] });
  const bot = rows()[1];
  assert.deepStrictEqual(byClass(bot, 'proleak-board-strip').map((s) => s.children.map((c) => c.className)),
    [['proleak-board-strip-name', 'proleak-board-arrow'], ['proleak-board-arrow', 'proleak-board-strip-name']]);
  assert.deepStrictEqual(byClass(bot, 'proleak-board-strip-name').map((n) => n.textContent), ['Six', 'East']);
  assert.deepStrictEqual(byClass(rows()[0], 'proleak-board-strip').map((s) => byClass(s, 'proleak-board-arrow').length), [0]);
  // Tab again, the mouse off the lines: nothing beside them.
  p.doc.listeners.mouseover({ target: p.doc.body });
  p.o.key({ key: 'tab' });
  assert.strictEqual(byClass(p.doc.body, 'proleak-board-outside').length, 0);
});

test('a click on a strip beside a line takes the mouse to the line of the player its sends go to or come from', () => {
  const p = page({ width: () => 1000, height: () => 1000 });
  watched(p);
  p.o.key({ key: 'tab' });
  p.doc.listeners.mouseover({ target: byClass(p.doc.body, 'proleak-board-row')[0].children[1] });
  // Player 1's line on the west board names East (5), whose line is on the east board.
  const rows = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row');
  const target = byClass(p.doc.body, 'proleak-board-row').find((r) => r.getAttribute('data-proleak-player') === '5');
  const name = target.children.find((c) => c.getAttribute('data-proleak-column') === 'name');
  name.getBoundingClientRect = () => ({ left: 400, top: 900, width: 100, height: 20 });
  const link = byClass(rows[0], 'proleak-board-outside-left')[0].children[0];
  assert.strictEqual(link.getAttribute('data-proleak-link'), '5');
  p.sent.length = 0;
  p.doc.listeners.mousedown({ which: 1, target: byClass(link, 'proleak-board-arrow')[0] });
  const point = p.sent[0];
  assert.deepStrictEqual([point.op, point.id], ['overview.point', 'core/overview']);
  assert.ok(Math.abs(point.x - 0.45) < 1e-9 && Math.abs(point.y - 0.09) < 1e-9, JSON.stringify(point));
  assert.strictEqual(p.sent.filter((m) => m.op === 'overview.go').length, 0);
  assert.deepStrictEqual(p.sent[1], { op: 'overview.hover', id: 'core/overview', player: 5, all: true });
  // A right click on it does nothing.
  p.sent.length = 0;
  p.doc.listeners.mousedown({ which: 3, target: link });
  assert.deepStrictEqual(p.sent, []);
  // The right strip takes the mouse to Six (6), who sends to the player.
  p.doc.listeners.mouseover({ target: byClass(p.doc.body, 'proleak-board-row')[0].children[1] });
  p.sent.length = 0;
  const six = byClass(p.doc.body, 'proleak-board-row').find((r) => r.getAttribute('data-proleak-player') === '6');
  six.children.find((c) => c.getAttribute('data-proleak-column') === 'name').getBoundingClientRect = () => ({ left: 600, top: 500, width: 100, height: 20 });
  const from = byClass(byClass(p.doc.body, 'proleak-board-row').find((r) => r.getAttribute('data-proleak-player') === '1'), 'proleak-board-outside-right')[0].children[0];
  p.doc.listeners.mousedown({ which: 1, target: from });
  assert.ok(Math.abs(p.sent[0].x - 0.65) < 1e-9 && Math.abs(p.sent[0].y - 0.49) < 1e-9, JSON.stringify(p.sent[0]));
});

test('Tab opens every line and asks for every lane; Tab again goes back', () => {
  const p = page();
  watched(p);
  p.o.key({ key: 'tab' });
  assert.deepStrictEqual(p.sent.pop(), { op: 'overview.hover', id: 'core/overview', player: 0, all: true });
  assert.strictEqual(byClass(p.doc.body, 'proleak-board-row').filter((r) => /\bopen\b/.test(r.className)).length, 4);
  assert.deepStrictEqual(p.calls.filter((c) => c[0] === 'advanced'), [['advanced', true]]);
  p.o.key({ key: 'tab' });
  assert.deepStrictEqual(p.sent.pop(), { op: 'overview.hover', id: 'core/overview', player: 0, all: false });
  assert.strictEqual(p.o.advanced(), false);
});

test('leaving the watched game takes the boards, the lanes and Tab away', () => {
  const p = page();
  watched(p);
  p.o.key({ key: 'tab' });
  p.o.state({ shown: false, watching: false });
  assert.strictEqual(p.doc.getElementById('proleak-overview-boards'), null);
  assert.strictEqual(p.o.advanced(), false);
  assert.doesNotMatch(p.doc.body.className, /proleak-watching/);
});

test('a left click on a line asks the camera to go to that player; a right click or a click elsewhere asks nothing', () => {
  const p = page();
  watched(p);
  const line = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row')[1];
  p.doc.listeners.mousedown({ target: line.children[1], button: 2 });
  // The game's page names the right button by which.
  p.doc.listeners.mousedown({ target: line.children[1], which: 3, button: 0 });
  p.doc.listeners.mousedown({ target: p.doc.body, button: 0 });
  assert.strictEqual(p.sent.filter((m) => m.op === 'overview.go').length, 0);
  p.doc.listeners.mousedown({ target: line.children[1], which: 1, button: 0 });
  assert.deepStrictEqual(p.sent.pop(), { op: 'overview.go', id: 'core/overview', player: 2 });
});

function autotabPage() {
  const timers = [];
  const p = page({ later: (fn, ms) => timers.push([fn, ms]), now: () => p.clock, advanced: (on) => p.calls.push(['advanced', on]),
    fade: (level) => p.calls.push(['fade', level]) });
  p.clock = 0;
  p.timers = timers;
  // Time passes: every step due runs, as a page's timers would.
  p.pass = (ms) => {
    const end = p.clock + ms;
    while (timers.length && p.clock < end) {
      const [fn, wait] = timers.shift();
      p.clock = Math.min(end, p.clock + wait);
      fn();
    }
    p.clock = end;
  };
  p.links = () => byClass(p.doc.body, 'proleak-board-outside');
  return p;
}

const BUILD = { shown: true, watching: true, build: true, autotab: true };
const FIGHT = { shown: true, watching: true, build: false, autotab: true };

function autowatched(p, m) {
  p.o.state(m);
  p.handlers.refreshSpectatorScoreboard(INFO);
  p.o.players(PLAYERS);
  p.o.layout(HALVES);
}

test('in the overview, autotab fades every lane in through each build phase and out as the fight starts, every round', () => {
  const p = autotabPage();
  autowatched(p, FIGHT);
  for (let round = 0; round < 3; round++) {
    p.o.state(BUILD);
    assert.strictEqual(p.o.advanced(), true);
    assert.deepStrictEqual(p.sent.filter((m) => m.op === 'overview.hover').pop(),
      { op: 'overview.hover', id: 'core/overview', player: 0, all: true, auto: true, fade: 'in' });
    assert.ok(p.links().every((l) => Number(l.style.opacity) < 0.2), 'the names start faded out');
    p.pass(250);
    assert.ok(p.links().every((l) => Math.abs(Number(l.style.opacity) - 0.5) < 0.1), 'half way after a quarter second');
    p.pass(300);
    assert.ok(p.links().every((l) => Number(l.style.opacity) === 1), 'whole after half a second');
    p.o.state(FIGHT);
    assert.strictEqual(p.o.advanced(), true, 'the lanes stay while they fade out');
    assert.deepStrictEqual(p.sent.filter((m) => m.op === 'overview.hover').pop(),
      { op: 'overview.hover', id: 'core/overview', player: 0, all: true, auto: true, fade: 'out' });
    p.pass(600);
    assert.strictEqual(p.o.advanced(), false);
    assert.deepStrictEqual(p.sent.filter((m) => m.op === 'overview.hover').pop(), { op: 'overview.hover', id: 'core/overview', player: 0, all: false });
  }
  // The waves Tab adds fade with the names, down to nothing before they go.
  assert.ok(p.calls.some((c) => c[0] === 'fade' && c[1] === 0));
});

test('with autotab on, Tab shows every lane while held; the mouse on a name in a build phase marks that player', () => {
  const p = autotabPage();
  autowatched(p, FIGHT);
  p.o.key({ key: 'tab' });
  assert.strictEqual(p.o.advanced(), true);
  assert.deepStrictEqual(p.sent.pop(), { op: 'overview.hover', id: 'core/overview', player: 0, all: true });
  p.o.key({ key: 'tab-up' });
  assert.strictEqual(p.o.advanced(), false);
  // Neither Tab nor the mouse stops autotab.
  p.o.state(BUILD);
  p.pass(600);
  // Autotab alone leaves the top bar's waves as they are; Tab held opens them all, and its release closes them.
  const waves = () => p.calls.filter((c) => c[0] === 'advanced');
  assert.deepStrictEqual(waves(), [['advanced', true], ['advanced', false]]);
  p.o.key({ key: 'tab' });
  assert.deepStrictEqual(waves().pop(), ['advanced', true]);
  p.o.key({ key: 'tab-up' });
  assert.deepStrictEqual(waves().pop(), ['advanced', false]);
  assert.strictEqual(p.o.advanced(), true);
  const line = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row')[0];
  p.doc.listeners.mouseover({ target: line.children[5] });
  assert.deepStrictEqual(p.sent.pop(), { op: 'overview.hover', id: 'core/overview', player: 1, all: true, auto: true });
  p.doc.listeners.mouseover({ target: p.doc.body });
  p.o.key({ key: 'tab' });
  p.o.key({ key: 'tab-up' });
  assert.strictEqual(p.o.advanced(), true, 'releasing Tab leaves what autotab shows');
  p.o.state(FIGHT);
  p.pass(600);
  assert.strictEqual(p.o.advanced(), false);
  p.o.state(BUILD);
  assert.strictEqual(p.o.advanced(), true);
});

test('autotab waits for the overview and for -autotab; without it Tab toggles', () => {
  const p = autotabPage();
  autowatched(p, { shown: false, watching: true, build: true, autotab: true });
  assert.strictEqual(p.o.advanced(), false);
  p.o.state({ shown: true, watching: true, build: true, autotab: false });
  assert.strictEqual(p.o.advanced(), false);
  p.o.key({ key: 'tab' });
  p.o.key({ key: 'tab-up' });
  assert.strictEqual(p.o.advanced(), true);
  p.o.key({ key: 'tab' });
  assert.strictEqual(p.o.advanced(), false);
});

test('without the game\'s rank picker on the page, the rank shows the icon the game sent', () => {
  const p = page({ simpleRatingImage: () => '' });
  watched(p);
  p.o.players({ players: PLAYERS.players.map((x) => (x.player === 1 ? Object.assign({}, x, { rankIcon: 'hud/img/icons/Ranks/Simple/Gold.png' }) : x)) });
  const line = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row')[0];
  assert.strictEqual(byClass(line, 'proleak-board-rank')[0].children[0].attrs.src, 'hud/img/icons/Ranks/Simple/Gold.png');
});

test('a game watched live keeps a column empty for every player', () => {
  const p = page();
  watched(p);
  p.o.players({ players: PLAYERS.players.map((x) => Object.assign({}, x, { legion: undefined })) });
  const columns = () => byClass(p.doc.body, 'proleak-board-head').map((h) => h.children.map((c) => c.attrs['data-proleak-column']));
  assert.ok(columns().every((c) => c.indexOf('legion') >= 0));
});

test('a replay leaves out the columns its recording never fills, and keeps the others from the start, empty or not', () => {
  const p = page();
  const noSpell = Object.assign({}, INFO, { westRows: INFO.westRows.map((r) => Object.assign({}, r, { legionSpell: '' })) });
  p.o.state({ shown: true, watching: true });
  p.handlers.refreshSpectatorScoreboard(noSpell);
  p.handlers.refreshPlayerStackrank(STACKRANK);
  p.o.players(PLAYERS);
  p.o.layout(HALVES);
  const columns = () => byClass(p.doc.body, 'proleak-board-head').map((h) => h.children.map((c) => c.attrs['data-proleak-column']));
  // Nobody has chosen a spell yet, but someone will: on Q, the column waits, with room for the icon.
  p.o.key({ key: 'q' });
  p.o.widest({ gold: 100 }, ['rerolls']);
  assert.ok(columns().every((c) => c.indexOf('spell') >= 0 && c.indexOf('rerolls') < 0));
  const head = byClass(p.doc.body, 'proleak-board-head')[0].children.find((c) => c.attrs['data-proleak-column'] === 'spell');
  assert.strictEqual(byClass(byClass(head, 'proleak-board-sizer')[0], 'proleak-board-room').length, 1);
  // A recording where nobody chose a spell drops the column, from every line too.
  p.o.widest({ gold: 100 }, ['spell', 'rerolls']);
  assert.ok(columns().every((c) => c.indexOf('spell') < 0));
  assert.ok(byClass(p.doc.body, 'proleak-board-row').every((r) => r.children.every((c) => c.attrs['data-proleak-column'] !== 'spell')));
  // The mouse on a line: its sides stand against the first and last cells left.
  p.doc.listeners.mouseover({ target: byClass(p.doc.body, 'proleak-board-row')[0].children[1] });
  const line = byClass(p.doc.body, 'proleak-board-row')[0];
  assert.strictEqual(byClass(line.children[0], 'proleak-board-outside-left').length, 1);
  assert.strictEqual(byClass(line.children[line.children.length - 1], 'proleak-board-outside-right').length, 1);
});

test('the rerolls show while every player\'s are known, and go when one player\'s are not', () => {
  const p = page();
  watched(p);
  const has = () => byClass(p.doc.body, 'proleak-board-head').every((h) => h.children.some((c) => c.attrs['data-proleak-column'] === 'rerolls'));
  assert.ok(has());
  p.handlers.refreshSpectatorScoreboard(Object.assign({}, INFO, { eastRows: [INFO.eastRows[0], Object.assign({}, INFO.eastRows[1], { rerollsMax: 0 })] }));
  assert.ok(byClass(p.doc.body, 'proleak-board-head').every((h) => h.children.every((c) => c.attrs['data-proleak-column'] !== 'rerolls')));
});

test('with Q, the legion spell\'s title shows the spells everyone chose from under the mouse; without them, its name', () => {
  const p = page();
  watched(p);
  // Without Q no title holds them: the legion's stands empty.
  assert.strictEqual(byClass(byClass(p.doc.body, 'proleak-board-head')[0], 'proleak-board-choices').length, 0);
  p.o.key({ key: 'q' });
  const head = () => byClass(p.doc.body, 'proleak-board-head')[0].children.find((c) => c.attrs['data-proleak-column'] === 'spell');
  assert.match(head().className, /\bproleak-board-tip-cell\b/);
  assert.strictEqual(byClass(head(), 'proleak-board-choices').length, 0);
  assert.strictEqual(head().attrs.title, 'Legion Spell');
  p.handlers.refreshSpectatorScoreboard(Object.assign({}, INFO, { legionSpellChoices: ['Icons/DarkRitual.png', 'icons/Savior.png', '../x.png'] }));
  const box = byClass(head(), 'proleak-board-choices')[0];
  assert.deepStrictEqual(byClass(box, 'proleak-board-icon').map((i) => i.attrs.src), ['hud/img/Icons/DarkRitual.png', 'hud/img/icons/Savior.png']);
  assert.deepStrictEqual(byClass(box, 'proleak-board-choice').map((c) => c.children[1].textContent), [' Dark Ritual', ' Savior']);
  assert.strictEqual(head().attrs.title, undefined);
});

test('a thin bar parts the left panes from the right ones, first on the page; none in the standard view', () => {
  const p = page();
  watched(p);
  const bar = () => p.doc.getElementById('proleak-overview-divider');
  assert.ok(bar());
  assert.strictEqual(bar().className, 'proleak-overview-divider');
  assert.strictEqual(byClass(p.doc.body, 'proleak-overview-divider').length, 1);
  p.o.layout({ standard: true, panes: [{ area: [0, 0, 1, 1], players: [1, 2, 5, 6], king: false }] });
  assert.strictEqual(bar(), null);
  p.o.layout(HALVES);
  assert.ok(bar());
  p.o.state({ watching: false });
  assert.strictEqual(bar(), null);
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  // Under all else on the page, the top bar among it.
  assert.match(css, /\.proleak-overview-divider \{[^}]*z-index: -1;[^}]*background: rgb\(24, 52, 56\);/);
  assert.match(css, /\.proleak-board-head \.proleak-board-in \{ background: rgb\(24, 52, 56\);/);
});

test('the bar starts under the top of the page: the top bar, what hangs from it and the timeline there; tooltips and parts further down never count', () => {
  const p = page();
  const part = (top, height, className) => Object.assign(node('div', className), { getBoundingClientRect: () => ({ top, height, left: 0, width: 10 }) });
  const parts = {
    '#Masthead': [part(14, 100)],
    '#Masthead *': [part(20, 60), part(118, 30), part(150, 400, 'tooltip below'), part(0, 0)],
    '#proleak-timeline': [part(600, 52)],
  };
  const others = p.doc.querySelectorAll;
  p.doc.querySelectorAll = (sel) => parts[sel] || others(sel);
  watched(p);
  // The top bar from 14 to 114, the play button hanging from it to 148; the tooltip and the timeline dragged low never count.
  assert.strictEqual(p.doc.getElementById('proleak-overview-divider').style.top, '148px');
  parts['#proleak-timeline'] = [part(0, 52)];
  p.o.layout(HALVES);
  assert.strictEqual(p.doc.getElementById('proleak-overview-divider').style.top, '148px');
  parts['#proleak-timeline'] = [part(0, 160)];
  p.o.layout(HALVES);
  assert.strictEqual(p.doc.getElementById('proleak-overview-divider').style.top, '160px');
});

test('a replay makes each column as wide as its widest entry of the whole recording from the start', () => {
  const p = page({ number: (v) => (v >= 1000 ? (v / 1000).toFixed(1) + 'k' : String(v)) });
  watched(p);
  const sizer = (key) => {
    const head = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-head')[0];
    const cell = head.children.find((c) => c.attrs['data-proleak-column'] === key);
    const box = cell && byClass(cell, 'proleak-board-sizer')[0];
    return box ? box.children.map((c) => c.textContent || c.className).join('|') : null;
  };
  // Live, only the fighters make room ahead: eight icons and a count.
  assert.strictEqual(sizer('gold'), null);
  assert.match(sizer('fighters'), /^(proleak-board-icon proleak-board-room\|){8}\+99$/);
  p.o.widest({ gold: 12040, workers: 21.04, value: 9100, score: 1520, ratioFirst: 4, ratioSecond: 11, bounty: 1, rerolls: 3 });
  assert.strictEqual(sizer('gold'), '12040');
  assert.strictEqual(sizer('workers'), '21 +9');
  assert.strictEqual(sizer('rerolls'), '3/3');
  assert.strictEqual(sizer('income'), null);
  // On Q, the longer of the score's two forms, then the ratio: the flame stands by the name.
  p.o.key({ key: 'q' });
  assert.strictEqual(sizer('power'), '1.5k (4/11)');
  p.o.key({ key: 'q' });
  p.o.widest(null);
  assert.strictEqual(sizer('gold'), null);
});

test('a board\'s cells keep three pixels each side', () => {
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.match(css, /\.proleak-board-cell \{ padding: 1px 3px;/);
});

test('every board, split screen or not, shows its text and icons at the standard view\'s size', () => {
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.doesNotMatch(css, /\.proleak-board-standard /);
  assert.match(css, /\.proleak-board-table \{[^}]*font-size: 16px;/);
  assert.match(css, /\.proleak-board-row \.proleak-board-icon \{ width: 24px; height: 24px; \}/);
  assert.match(css, /\.proleak-board-row \.proleak-board-cell \{ height: 28px; line-height: 26px; \}/);
});
