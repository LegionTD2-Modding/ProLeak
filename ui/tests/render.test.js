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

function press(el, which) { el.props.onMouseDown({ nativeEvent: { which: which || 1 } }); }
const field = (cls) => (e) => e.props && typeof e.props.className === 'string' && e.props.className.split(' ').indexOf(cls) >= 0;

test('the page uses the game options layout and leaves the title to the game frame', () => {
  const el = page({ id: 'a.b/p', title: 'Smoke check', tree: { type: 'column', wid: 'a.b/p/0', props: {}, children: [
    { type: 'text', wid: 'a.b/p/1', props: { text: 'hello' } }] } }, () => {}, React, {});
  assert.strictEqual(el.type, 'ul');
  assert.ok(field('options-container')(el));
  assert.ok(!find(el, (e) => e.children && e.children[0] === 'Smoke check'));
});

test('a toggle is a game toggle button that flips its value', () => {
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'toggle', wid: 'a.b/p/2', props: { label: 'Hints', value: true } } },
    (m) => sent.push(m), React, {});
  assert.ok(find(el, (e) => field('description')(e) && e.children[0] === 'Hints'));
  const btn = find(el, field('toggle-button'));
  assert.deepStrictEqual(btn.children, ['On']);
  press(btn);
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'a.b/p', wid: 'a.b/p/2', kind: 'change', value: false }]);
});

test('a choice cycles forward on left click and back on right click', () => {
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'choice', wid: 'a.b/p/3',
    props: { label: 'Mode', options: ['a', 'b', 'c'], value: 'a' } } }, (m) => sent.push(m), React, {});
  const btn = find(el, field('toggle-button'));
  assert.deepStrictEqual(btn.children, ['a']);
  press(btn, 1);
  press(btn, 3);
  assert.deepStrictEqual(sent.map((m) => m.value), ['b', 'c']);
});

test('a slider steps within its range', () => {
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'slider', wid: 'a.b/p/4',
    props: { label: 'Hits', min: 0, max: 10, step: 2, value: 9 } } }, (m) => sent.push(m), React, {});
  // The game styles .option-slider-value as position: absolute, which covers the buttons.
  assert.ok(!find(el, field('option-slider-value')));
  assert.ok(find(el, (e) => field('proleak-step-value')(e) && e.children[0] === '9'));
  press(find(el, field('proleak-step-up')));
  press(find(el, field('proleak-step-down')));
  assert.deepStrictEqual(sent.map((m) => m.value), [10, 7]);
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

test('a fractional slider step lands on clean values', () => {
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'slider', wid: 'a.b/p/8',
    props: { label: 'Size', min: 0.5, max: 3, step: 0.1, value: 0.7 } } }, (m) => sent.push(m), React, {});
  press(find(el, field('proleak-step-up')));
  assert.deepStrictEqual(sent.map((m) => m.value), [0.8]);
});

test('a group is one framed row and a small button is a compact game button', () => {
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'group', wid: 'a.b/p/1', props: {}, children: [
    { type: 'button', wid: 'a.b/p/2', props: { label: 'Reload', style: 'small' } }] } },
  (m) => sent.push(m), React, { StandardMenuButton: function Std() {} });
  const group = find(el, field('proleak-group'));
  assert.strictEqual(group.type, 'li');
  const btn = find(group, field('proleak-small'));
  assert.ok(field('button')(btn));
  btn.props.onMouseDown({ nativeEvent: { which: 1 } });
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'a.b/p', wid: 'a.b/p/2', kind: 'click' }]);
});

test('a color field is one line until its code is clicked; it sends only a valid hex', () => {
  const sent = [];
  const pg = { id: 'a.b/p', title: 'T', tree: { type: 'color', wid: 'a.b/p/1', props: { label: 'Tag', value: '#33ff33' } } };
  pg.redraw = () => {};
  let el = page(pg, (m) => sent.push(m), React, {});
  assert.ok(!find(el, field('proleak-sv-hit')));
  assert.ok(!find(el, field('proleak-swatch')));
  const code = find(el, field('proleak-color-code'));
  assert.deepStrictEqual(code.children, ['#33ff33']);
  assert.ok(find(el, (e) => field('proleak-color-preview')(e) && e.props.style.background === '#33ff33'));
  press(code);
  el = page(pg, (m) => sent.push(m), React, {});
  assert.ok(find(el, field('proleak-sv-hit')));
  const hex = find(el, (e) => e.type === 'input');
  hex.props.onKeyDown({ keyCode: 13, target: { value: 'A0B1C2' } });
  hex.props.onKeyDown({ keyCode: 13, target: { value: 'nope' } });
  assert.deepStrictEqual(sent.map((m) => m.value), ['#a0b1c2']);
  press(find(el, field('proleak-color-code')));
  el = page(pg, (m) => sent.push(m), React, {});
  assert.ok(!find(el, field('proleak-sv-hit')));
});

test('the color plane and hue strip pick a color, sent once on release', () => {
  const sent = [];
  const pg = { id: 'a.b/p', title: 'T', tree: { type: 'color', wid: 'a.b/p/1',
    props: { label: 'Tag', value: '#ff0000' } } };
  let redraws = 0;
  pg.redraw = () => { redraws++; };
  const box = { getBoundingClientRect: () => ({ left: 0, top: 0, width: 100, height: 100 }) };
  const at = (x, y) => ({ clientX: x, clientY: y, currentTarget: box, nativeEvent: { which: 1 } });
  pg.colors = { 'a.b/p/1': { open: true } };
  let el = page(pg, (m) => sent.push(m), React, {});
  const plane = find(el, field('proleak-sv-hit'));
  plane.props.onMouseDown(at(50, 0));
  plane.props.onMouseMove(at(50, 0));
  assert.deepStrictEqual(sent, []);                 // dragging only previews
  assert.ok(redraws >= 1);
  el = page(pg, (m) => sent.push(m), React, {});
  assert.ok(find(el, (e) => field('proleak-color-preview')(e) && e.props.style.background === '#ff8080'));
  find(el, field('proleak-sv-hit')).props.onMouseUp(at(50, 0));
  assert.deepStrictEqual(sent.map((m) => m.value), ['#ff8080']);

  pg.colors = { 'a.b/p/1': { open: true } };         // a fresh picker on #ff0000
  el = page(pg, (m) => sent.push(m), React, {});
  const hue = find(el, field('proleak-hue-hit'));
  hue.props.onMouseDown(at(100 / 3, 5));
  hue.props.onMouseUp(at(100 / 3, 5));
  assert.strictEqual(sent[sent.length - 1].value, '#00ff00');
});

test('a slider track drags to a value, snapped to the step and sent once on release', () => {
  const sent = [];
  const pg = { id: 'a.b/p', title: 'T', tree: { type: 'slider', wid: 'a.b/p/9',
    props: { label: 'Size', min: 0, max: 10, step: 2, value: 4 } } };
  pg.redraw = () => {};
  const box = { getBoundingClientRect: () => ({ left: 0, top: 0, width: 100, height: 10 }) };
  const at = (x) => ({ clientX: x, clientY: 5, currentTarget: box, nativeEvent: { which: 1 } });
  let el = page(pg, (m) => sent.push(m), React, {});
  const track = find(el, field('proleak-track-hit'));
  track.props.onMouseDown(at(55));
  track.props.onMouseMove(at(71));
  assert.deepStrictEqual(sent, []);
  el = page(pg, (m) => sent.push(m), React, {});
  assert.ok(find(el, (e) => field('proleak-step-value')(e) && e.children[0] === '8'));
  find(el, field('proleak-track-hit')).props.onMouseUp(at(71));
  assert.deepStrictEqual(sent.map((m) => m.value), [8]);
});

test('a heading badge sits beside the title with its tone', () => {
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'heading', wid: 'a.b/p/1',
    props: { text: 'Smoke 0.1.0', badge: 'Loaded', tone: 'good' } } }, () => {}, React, {});
  const h1 = find(el, field('proleak-heading'));
  assert.strictEqual(h1.children[0], 'Smoke 0.1.0');
  const badge = find(h1, field('proleak-badge'));
  assert.deepStrictEqual(badge.children, ['Loaded']);
  assert.ok(field('proleak-badge-good')(badge));
});

test('a heading without a badge is plain text', () => {
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'heading', wid: 'a.b/p/1', props: { text: 'Plain' } } },
    () => {}, React, {});
  const h1 = find(el, field('proleak-heading'));
  assert.deepStrictEqual(h1.children, ['Plain']);
});

test('a field shows its hint under the label, and no hint line without one', () => {
  const withHint = page({ id: 'a.b/p', title: 'T', tree: { type: 'input', wid: 'a.b/p/1',
    props: { label: 'Tag names', hint: 'Comma separated', value: '' } } }, () => {}, React, {});
  const hint = find(withHint, field('proleak-hint'));
  assert.deepStrictEqual(hint.children, ['Comma separated']);
  const plain = page({ id: 'a.b/p', title: 'T', tree: { type: 'input', wid: 'a.b/p/1', props: { label: 'N', value: '' } } },
    () => {}, React, {});
  assert.strictEqual(find(plain, field('proleak-hint')), null);
});
