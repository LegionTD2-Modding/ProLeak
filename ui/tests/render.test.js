'use strict';
const test = require('node:test');
const assert = require('node:assert');
const { page } = require('../render.js');

// Minimal React stand-in: elements are plain objects a test can walk.
const React = {
  createElement(type, props, ...children) {
    return { type, props: props || {}, children: children.flat().filter((c) => c !== null && c !== undefined && c !== false) };
  },
};
function find(el, pred) {
  if (!el || typeof el !== 'object') return null;
  if (pred(el)) return el;
  for (const c of el.children || []) { const f = find(c, pred); if (f) return f; }
  return null;
}

test('a button uses the game component when it exists', () => {
  const Std = function Std() {};
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'button', wid: 'a.b/p/1', props: { label: 'Go', style: 'standard' } } },
    (m) => sent.push(m), React, { StandardMenuButton: Std });
  const btn = find(el, (e) => e.type === Std);
  assert.ok(btn);
  assert.strictEqual(btn.props.displayName, 'Go');
  btn.props.behavior();
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'a.b/p', wid: 'a.b/p/1', kind: 'click' }]);
});

test('a button falls back to ProLeak markup without the game component', () => {
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'button', wid: 'a.b/p/1', props: { label: 'Go' } } },
    (m) => sent.push(m), React, {});
  const btn = find(el, (e) => e.props && e.props.className && e.props.className.indexOf('proleak-button') >= 0);
  btn.props.onClick();
  assert.strictEqual(sent.length, 1);
});

test('a toggle reports changes with the new value', () => {
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'toggle', wid: 'a.b/p/2', props: { label: 'Hints', value: true } } },
    (m) => sent.push(m), React, {});
  const input = find(el, (e) => e.type === 'input');
  assert.strictEqual(input.props.checked, true);
  input.props.onChange({ target: { checked: false } });
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'a.b/p', wid: 'a.b/p/2', kind: 'change', value: false }]);
});

test('tabs show the first tab and switch locally', () => {
  const pg = { id: 'a.b/p', title: 'T', tree: { type: 'tabs', wid: 'a.b/p/3', props: {}, children: [
    { type: 'tab', wid: 'a.b/p/4', props: { label: 'One' }, children: [{ type: 'text', wid: 'a.b/p/5', props: { text: 'first' } }] },
    { type: 'tab', wid: 'a.b/p/6', props: { label: 'Two' }, children: [{ type: 'text', wid: 'a.b/p/7', props: { text: 'second' } }] },
  ] } };
  let redraws = 0;
  pg.redraw = () => { redraws++; };
  let el = page(pg, () => {}, React, {});
  assert.ok(find(el, (e) => e.children && e.children[0] === 'first'));
  assert.ok(!find(el, (e) => e.children && e.children[0] === 'second'));
  find(el, (e) => e.props && e.props['data-tab'] === 1).props.onClick();
  assert.strictEqual(redraws, 1);
  el = page(pg, () => {}, React, {});
  assert.ok(find(el, (e) => e.children && e.children[0] === 'second'));
});

test('unknown widget types render as a visible error, never throw', () => {
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'marquee', wid: 'a.b/p/1', props: {} } }, () => {}, React, {});
  assert.ok(find(el, (e) => e.props && e.props.className === 'proleak-error'));
});
