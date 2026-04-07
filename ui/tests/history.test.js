'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakHistory = require('../history.js');

function el(tag, className) {
  return {
    tagName: tag.toUpperCase(), children: [], attrs: {}, className: className || '', parentNode: null, textContent: '', listeners: {},
    setAttribute(k, v) { this.attrs[k] = String(v); },
    getAttribute(k) { return Object.prototype.hasOwnProperty.call(this.attrs, k) ? this.attrs[k] : null; },
    appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
    addEventListener(name, fn) { this.listeners[name] = fn; },
    querySelector(sel) {
      const cls = sel.replace(/^\./, '');
      for (const c of this.children) { if (c.className === cls) { return c; } const f = c.querySelector(sel); if (f) { return f; } }
      return null;
    },
  };
}

// The game's rows: each with a date line, as its match history draws them.
function rows(n) {
  return Array.from({ length: n }, () => { const li = el('li', 'match-history-row'); li.appendChild(el('div', 'game-date')); return li; });
}

const actionsOf = (row) => row.children.find((c) => c.className === 'proleak-history-actions');
const buttonOf = (row, kind = 'watch') => actionsOf(row) && actionsOf(row).children.find((c) => c.className === 'proleak-history-' + kind);

function history(list, sent) {
  return ProLeakHistory.create({ createElement: (t) => el(t) }, (m) => sent.push(m), () => list);
}

test('only the recorded rows of the history on screen get a Watch button, at the end of the row', () => {
  const list = rows(3);
  const h = history(list, []);
  h.set({ op: 'history.recordings', id: 'core/history', playFabId: 'ME', rows: { 1: '20261020-143230-abc.ltd2demo' } });
  assert.strictEqual(buttonOf(list[1]), undefined, 'not before the page says whose history it shows');
  h.show('ME');
  assert.strictEqual(buttonOf(list[0]), undefined);
  assert.strictEqual(buttonOf(list[1]).textContent, 'Watch');
  assert.strictEqual(buttonOf(list[2]), undefined);
});

test('the Mods page rows, drawn in the same markup, get no buttons and do not shift the history\'s', () => {
  const mods = rows(2).map((li) => { li.className = 'match-history-row proleak-match'; return li; });
  const game = rows(2);
  const h = history(mods.concat(game), []);
  h.set({ op: 'history.recordings', id: 'core/history', playFabId: 'ME', rows: { 0: '20261020-143230-abc.ltd2demo' } });
  h.show('ME');
  assert.strictEqual(actionsOf(mods[0]), undefined);
  assert.strictEqual(actionsOf(mods[1]), undefined);
  assert.strictEqual(actionsOf(game[0]).getAttribute('data-file'), '20261020-143230-abc.ltd2demo');
  assert.strictEqual(actionsOf(game[1]), undefined);
});

test('another player\'s history shows its own recorded rows', () => {
  const list = rows(2);
  const h = history(list, []);
  h.set({ playFabId: 'ME', rows: { 0: 'a.ltd2demo' } });
  h.set({ playFabId: 'FRIEND', rows: { 1: 'b.ltd2demo' } });
  h.show('FRIEND');
  assert.strictEqual(buttonOf(list[0]), undefined);
  assert.strictEqual(actionsOf(list[1]).getAttribute('data-file'), 'b.ltd2demo');
});

test('a press watches the recording and keeps the row from opening the game\'s match details', () => {
  const list = rows(1);
  const sent = [];
  const h = history(list, sent);
  h.set({ playFabId: 'ME', rows: { 0: '20261020-143230-abc.ltd2demo' } });
  h.show('ME');
  let stopped = false;
  const b = buttonOf(list[0]);
  b.listeners.mousedown.call(b, { button: 0, stopPropagation() { stopped = true; } });
  assert.ok(stopped);
  assert.deepStrictEqual(sent, [{ op: 'history.watch', id: 'core/history', file: '20261020-143230-abc.ltd2demo' }]);
});

test('drawing again keeps one set of buttons a row', () => {
  const list = rows(1);
  const h = history(list, []);
  h.set({ playFabId: 'ME', rows: { 0: 'a.ltd2demo' } });
  h.show('ME');
  h.decorate();
  h.decorate();
  assert.strictEqual(list[0].children.filter((c) => c.className === 'proleak-history-actions').length, 1);
});

test('a recorded row has Share under Watch, and a press shares the recording', () => {
  const list = rows(1);
  const sent = [];
  const h = history(list, sent);
  h.set({ playFabId: 'ME', rows: { 0: '20261020-143230-abc.ltd2demo' } });
  h.show('ME');
  assert.deepStrictEqual(actionsOf(list[0]).children.map((c) => c.textContent), ['Watch', 'Share']);
  const b = buttonOf(list[0], 'share');
  b.listeners.mousedown.call(b, { button: 0, stopPropagation() {} });
  assert.deepStrictEqual(sent, [{ op: 'history.share', id: 'core/history', file: '20261020-143230-abc.ltd2demo' }]);
});

test('a row with buttons is marked for their column, keeps its own classes, and loses the mark with them', () => {
  const list = rows(2).map((li) => { li.className = 'match-history-row'; return li; });
  const h = history(list, []);
  h.set({ playFabId: 'ME', rows: { 0: 'a.ltd2demo' } });
  h.show('ME');
  assert.strictEqual(list[0].className, 'match-history-row proleak-has-actions');
  assert.strictEqual(list[1].className, 'match-history-row');
  h.set({ playFabId: 'ME', rows: {} });
  assert.strictEqual(list[0].className, 'match-history-row');
  assert.strictEqual(actionsOf(list[0]), undefined);
});
