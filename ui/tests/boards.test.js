'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakBoards = require('../boards.js');

function node(tag, className) {
  return {
    tagName: tag.toUpperCase(), className: className || '', style: {}, children: [], parentNode: null, textContent: '',
    appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
  };
}
const all = (n) => [n].concat(...n.children.map(all));

function page() {
  const body = node('body');
  const doc = { body, createElement: (t) => { const n = node(t); Object.defineProperty(n, 'textContent', { writable: true, value: '' }); return n; } };
  return { body, boards: ProLeakBoards.create(doc, () => [1000, 500]) };
}

test('a board is a black table of the plugin\'s columns and rows, every cell as text', () => {
  const p = page();
  p.boards.set({ id: 'tally/board/a', columns: ['Name', { title: 'Gold', width: 60, align: 'right' }],
    rows: [['<i>x</i>', { text: 12, color: '#ffd700' }], ['y', { text: 3, color: 'url(x)' }]] });
  const cells = all(p.body).filter((n) => n.tagName === 'TD');
  assert.deepStrictEqual(cells.map((c) => c.textContent), ['Name', 'Gold', '<i>x</i>', '12', 'y', '3']);
  assert.strictEqual(cells[1].style.width, '60px');
  assert.strictEqual(cells[3].style.textAlign, 'right');
  assert.strictEqual(cells[3].style.color, '#ffd700');
  assert.strictEqual(cells[5].style.color, undefined);
  assert.ok(!all(p.body).some((n) => n.tagName === 'I'));
});

test('a board sits at its point of the screen, or of its pane, by its anchor; the same id replaces it, remove takes it away', () => {
  const p = page();
  p.boards.set({ id: 'tally/board/a', columns: ['A'], rows: [], x: 0.5, y: 1, anchor: 'bottom' });
  let board = p.body.children[0];
  assert.deepStrictEqual([board.style.left, board.style.top, board.style.transform], ['500px', '500px', 'translate(-50%, -100%)']);
  p.boards.set({ id: 'tally/board/a', columns: ['A'], rows: [], x: 0, y: 0, anchor: 'top-left', pane: 3 });
  assert.strictEqual(p.body.children.length, 1);
  board = p.body.children[0];
  assert.deepStrictEqual([board.style.left, board.style.top], ['0px', '0px']);
  p.boards.layout([{ area: [0, 0, 0.5, 0.5] }, { area: [0, 0.5, 0.5, 0.5] }, { area: [0.5, 0, 0.5, 0.5] }, { area: [0.5, 0.5, 0.5, 0.5] }]);
  assert.deepStrictEqual([board.style.left, board.style.top], ['500px', '250px']);
  p.boards.layout([]);
  assert.deepStrictEqual([board.style.left, board.style.top], ['0px', '0px']);
  p.boards.remove({ id: 'tally/board/a' });
  assert.strictEqual(p.body.children.length, 0);
});
