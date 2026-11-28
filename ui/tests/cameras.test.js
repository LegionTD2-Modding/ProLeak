'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakCameras = require('../cameras.js');

function fakeDocument() {
  function el(tag) {
    return {
      tagName: tag.toUpperCase(), children: [], className: '', id: '', parentNode: null, textContent: '', listeners: {},
      appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
      removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
      addEventListener(name, fn) { this.listeners[name] = fn; },
    };
  }
  const body = el('body');
  const find = (node, id) => {
    for (const c of node.children) { if (c.id === id) { return c; } const f = find(c, id); if (f) { return f; } }
    return null;
  };
  return { body, createElement: el, getElementById: (id) => find(body, id) };
}

const all = (node) => [node].concat(...node.children.map(all));
const byClass = (node, cls) => all(node).filter((n) => (' ' + n.className + ' ').indexOf(' ' + cls + ' ') >= 0);
const press = (node) => node.listeners.mousedown({ stopPropagation() {} });
const TOOL = { view: 'orthographic', knobs: [{ key: 'width', label: 'Width', value: '0.80' }, { key: 'lift', label: 'Lift', value: '+0.00' }], stretch: '1.25' };

function tool() {
  const doc = fakeDocument();
  const sent = [];
  return { doc, sent, cameras: ProLeakCameras.create(doc, (m) => sent.push(m)) };
}

test('the tool shows as a tab while ProLeak sends its settings, and goes without them', () => {
  const { doc, cameras } = tool();
  cameras.set(null);
  assert.strictEqual(doc.getElementById('proleak-cameras'), null);
  cameras.set(TOOL);
  const panel = doc.getElementById('proleak-cameras');
  assert.deepStrictEqual(byClass(panel, 'proleak-cameras-tab').map((t) => t.textContent), ['Cameras']);
  assert.strictEqual(byClass(panel, 'proleak-cameras-row').length, 0);
  cameras.set(null);
  assert.strictEqual(doc.getElementById('proleak-cameras'), null);
});

test('the 2v2 panes name their own views', () => {
  const { doc, cameras } = tool();
  cameras.set(Object.assign({}, TOOL, { view: 'perspective-2v2' }));
  press(byClass(doc.getElementById('proleak-cameras'), 'proleak-cameras-tab')[0]);
  assert.deepStrictEqual(byClass(doc.getElementById('proleak-cameras'), 'proleak-cameras-view').map((v) => v.textContent), ['2v2 overview']);
  cameras.set(Object.assign({}, TOOL, { view: 'orthographic-2v2' }));
  assert.deepStrictEqual(byClass(doc.getElementById('proleak-cameras'), 'proleak-cameras-view').map((v) => v.textContent), ['2v2 overview, straight down']);
});

test('the tab opens the view named, its settings each between minuses and pluses that turn it one step or ten, then the stretch and Reset', () => {
  const { doc, sent, cameras } = tool();
  cameras.set(TOOL);
  press(byClass(doc.getElementById('proleak-cameras'), 'proleak-cameras-tab')[0]);
  const panel = doc.getElementById('proleak-cameras');
  const rows = byClass(panel, 'proleak-cameras-row');
  assert.deepStrictEqual(byClass(panel, 'proleak-cameras-view').map((v) => v.textContent), ['Overview, straight down']);
  assert.deepStrictEqual(rows.slice(0, 2).map((r) => r.children.map((c) => c.textContent)),
    [['Width', '--', '-', '0.80', '+', '++'], ['Lift', '--', '-', '+0.00', '+', '++']]);
  assert.deepStrictEqual(byClass(panel, 'proleak-cameras-stretch').map((s) => s.textContent), ['Stretch 1.25x']);
  press(rows[0].children[4]);
  press(rows[1].children[2]);
  press(rows[1].children[5]);
  press(rows[0].children[1]);
  press(byClass(panel, 'proleak-cameras-reset')[0]);
  assert.deepStrictEqual(sent, [
    { op: 'cameras.tune', id: 'core/cameras', key: 'width', step: 1 },
    { op: 'cameras.tune', id: 'core/cameras', key: 'lift', step: -1 },
    { op: 'cameras.tune', id: 'core/cameras', key: 'lift', step: 10 },
    { op: 'cameras.tune', id: 'core/cameras', key: 'width', step: -10 },
    { op: 'cameras.tune', id: 'core/cameras', key: 'reset' },
  ]);
  // New values keep it open; the tab closes it.
  cameras.set(Object.assign({}, TOOL, { stretch: '1.20' }));
  assert.deepStrictEqual(byClass(doc.getElementById('proleak-cameras'), 'proleak-cameras-stretch').map((s) => s.textContent), ['Stretch 1.20x']);
  press(byClass(doc.getElementById('proleak-cameras'), 'proleak-cameras-tab')[0]);
  assert.strictEqual(byClass(doc.getElementById('proleak-cameras'), 'proleak-cameras-row').length, 0);
});
