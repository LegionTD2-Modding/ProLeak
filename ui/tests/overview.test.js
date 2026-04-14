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

function page() {
  const body = node('body');
  const header = body.appendChild(node('div', 'header', { background: 'url(hud/img/victory/DefeatBG.png)' }));
  const banner = header.appendChild(node('div', 'defeat', { paddingTop: '35.18vh' }));
  const row = body.appendChild(node('div', 'defeat'));        // a match history row's result: not the banner
  const stack = body.appendChild(node('div'));
  stack.id = 'StackrankApp';
  const rows = stack.appendChild(node('div', 'player-rows-container'));
  const first = rows.appendChild(node('div', 'player-row simple-tooltip'));
  const second = rows.appendChild(node('div', 'player-row simple-tooltip'));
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
  const o = ProLeakOverview.create(doc, (m) => sent.push(m), engine, () => 1, () => {});
  return { doc, header, banner, row, first, second, handlers, sent, o };
}

const INFO = {
  westRows: [{ key: 1, name: '<b>Kidev</b>', rolls: ['icons/A.png', 'icons/B.png'], gold: 67, mythium: 8, workers: 7, income: 45, value: 425 },
    { key: 2, name: 'Bot', rolls: [], gold: 1, mythium: 2, workers: 3, income: 4, value: 5 }],
  eastRows: [{ key: 5, name: 'East', rolls: [], gold: 9, mythium: 9, workers: 9, income: 9, value: 9 }],
};
const PANES = { panes: [{ area: [0, 0, 0.5, 1], players: [1, 2], king: false }, { area: [0.5, 0, 0.5, 1], players: [5], king: true }] };

test('while the overview shows, the HUD is laid out for watching and the end banner is hidden, the rest kept', () => {
  const p = page();
  p.o.set(true);
  assert.match(p.doc.body.className, /\bproleak-overview\b/);
  assert.strictEqual(p.banner.style.visibility, 'hidden');
  assert.strictEqual(p.header.style.background, 'none');
  assert.strictEqual(p.row.style.visibility, undefined);
  // The whole header goes, its emblem (its background) with the title.
  p.header.style.background = 'url(hud/img/victory/DefeatBG.png)';
  p.o.set(true);
  p.o.set(false);
  assert.doesNotMatch(p.doc.body.className, /\bproleak-overview\b/);
  assert.strictEqual(p.header.style.background, 'url(hud/img/victory/DefeatBG.png)');
  assert.strictEqual(p.banner.style.visibility, '');
});

test('each pane gets its own board, under it, of the players whose lanes it shows, names as text', () => {
  const p = page();
  p.o.set(true);
  p.handlers.refreshSpectatorScoreboard(INFO);
  p.o.layout(PANES);
  const boards = byClass(p.doc.body, 'proleak-board');
  assert.strictEqual(boards.length, 2);
  assert.strictEqual(boards[0].style.left, '0vw');
  assert.strictEqual(boards[1].style.left, '50vw');
  assert.deepStrictEqual(byClass(boards[0], 'proleak-board-name').map((n) => n.textContent), ['Kidev', 'Bot']);
  assert.deepStrictEqual(byClass(boards[1], 'proleak-board-name').map((n) => n.textContent), ['East']);
  assert.strictEqual(byClass(boards[0], 'proleak-board-icon').filter((i) => /icons\/A/.test(i.attrs.src)).length, 1);
});

test('a click on a board, or Q, shows the next view on every board', () => {
  const p = page();
  p.o.set(true);
  p.handlers.refreshSpectatorScoreboard(INFO);
  p.o.layout(PANES);
  const heads = () => byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-head')[0].children.map((c) => c.textContent);
  assert.ok(heads().includes('Fighters'));
  byClass(p.doc.body, 'proleak-board')[0].listeners.mousedown({ stopPropagation() {} });
  assert.ok(heads().includes('Net worth'));
  p.handlers.toggleSpectatorScoreboardView();
  assert.ok(!heads().includes('Net worth') && !heads().includes('Fighters'));
});

test('the mouse on a name asks for that lane, from a board or the power scores; never for a pane showing its king', () => {
  const p = page();
  p.o.set(true);
  p.handlers.refreshSpectatorScoreboard(INFO);
  p.handlers.refreshPlayerStackrank([{ number: 5 }, { number: 2 }]);
  p.o.layout(PANES);
  const line = byClass(byClass(p.doc.body, 'proleak-board')[0], 'proleak-board-row')[1];
  p.doc.listeners.mouseover({ target: line.children[0] });
  p.doc.listeners.mouseover({ target: p.second });
  const kingLine = byClass(byClass(p.doc.body, 'proleak-board')[1], 'proleak-board-row')[0];
  p.doc.listeners.mouseover({ target: kingLine });
  // Kidev's board line asks for 2 (Bot); the second power score row is 2 too (no repeat); the
  // king pane's line asks for none.
  assert.deepStrictEqual(p.sent.map((m) => [m.op, m.player]), [['overview.hover', 2], ['overview.hover', 0]]);
});

test('a hovered lane shows its fighters where the camera shows them, and under it the send state and mercenaries', () => {
  const p = page();
  p.o.set(true);
  p.o.hover({ player: 2, cells: [{ x: 0.25, y: 0.5, size: 20, image: 'icons/A.png' }], label: { x: 0.25, y: 0.8 }, decision: 3,
    mercenaries: [{ image: 'icons/Snail.png', amount: 2, queued: true }] });
  const layer = p.doc.getElementById('proleak-overview-hover');
  const fighter = byClass(layer, 'proleak-hover-fighter')[0];
  assert.deepStrictEqual([fighter.style.left, fighter.style.top, fighter.style.width], ['25vw', '50vh', '20px']);
  assert.strictEqual(byClass(layer, 'proleak-hover-power')[0].textContent, 'AUTO');
  assert.ok(byClass(layer, 'queued').length === 1);
  p.o.hover({ player: 0 });
  assert.strictEqual(p.doc.getElementById('proleak-overview-hover'), null);
});
