'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakPrecache = require('../precache.js');

function fakeDocument() {
  function el(tag) {
    return {
      tagName: tag.toUpperCase(), children: [], attrs: {}, className: '', id: '', parentNode: null, style: {}, textContent: '',
      setAttribute(k, v) { this.attrs[k] = String(v); },
      appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
      removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
    };
  }
  const body = el('body');
  const find = (node, id) => {
    for (const c of node.children) { if (c.id === id) { return c; } const f = find(c, id); if (f) { return f; } }
    return null;
  };
  return { body, createElement: el, getElementById: (id) => find(body, id) };
}

const byClass = (node, name) => {
  if (node.className.split(' ').includes(name)) { return node; }
  for (const c of node.children) { const f = byClass(c, name); if (f) { return f; } }
  return null;
};

const layers = [{ part: 'base', src: 'proleak/logo-base.svg', className: 'proleak-logo-base' },
  { part: 'a', src: 'proleak/logo-a.svg', className: 'proleak-logo-part proleak-logo-a' }];

test('the screen covers the page with the logo, its line, the bar and the count', () => {
  const doc = fakeDocument();
  const screen = ProLeakPrecache.create(doc, layers);
  screen.set({ show: true, done: 3, total: 12 });
  const box = doc.getElementById('proleak-precache');
  assert.strictEqual(box.parentNode, doc.body);
  assert.strictEqual(byClass(box, 'proleak-precache-title').textContent, 'Precaching ProLeak assets');
  assert.deepStrictEqual(byClass(box, 'proleak-precache-logo').children.map((c) => c.attrs['data-part']), ['base', 'a']);
  assert.strictEqual(byClass(box, 'proleak-precache-fill').style.width, '25%');
  assert.strictEqual(byClass(box, 'proleak-precache-count').textContent, '3 of 12');
});

test('progress updates the one screen, and the screen leaves once hidden', () => {
  const doc = fakeDocument();
  const screen = ProLeakPrecache.create(doc, layers);
  screen.set({ show: true, done: 0, total: 4 });
  screen.set({ show: true, done: 4, total: 4 });
  assert.strictEqual(doc.body.children.length, 1);
  assert.strictEqual(byClass(doc.body, 'proleak-precache-fill').style.width, '100%');
  assert.ok(screen.shown());
  screen.set({ show: false, done: 0, total: 0 });
  assert.strictEqual(doc.getElementById('proleak-precache'), null);
  assert.ok(!screen.shown());
  screen.set({ show: true, done: 1, total: 2 });
  assert.strictEqual(byClass(doc.body, 'proleak-precache-count').textContent, '1 of 2');
});

test('counts out of range are kept to the bar', () => {
  const doc = fakeDocument();
  const screen = ProLeakPrecache.create(doc, layers);
  screen.set({ show: true, done: 9, total: 3 });
  assert.strictEqual(byClass(doc.body, 'proleak-precache-fill').style.width, '100%');
  screen.set({ show: true, done: -2, total: 0 });
  assert.strictEqual(byClass(doc.body, 'proleak-precache-fill').style.width, '0%');
  assert.strictEqual(byClass(doc.body, 'proleak-precache-count').textContent, '0 of 0');
});
