'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakBarPicker = require('../barpicker.js');

const rect = (left, top, bottom) => () => ({ left, top, bottom });

function node(parent) {
  const n = {
    parentNode: null, children: [], style: {}, attrs: {}, listeners: {},
    getAttribute: (name) => (name in n.attrs ? n.attrs[name] : null),
    addEventListener: (name, fn) => { n.listeners[name] = fn; },
    appendChild: (c) => { c.parentNode = n; n.children.push(c); return c; },
    removeChild: (c) => { c.parentNode = null; n.children.splice(n.children.indexOf(c), 1); },
    querySelector: () => null,
    getBoundingClientRect: rect(0, 0, 0),
  };
  if (parent) { parent.appendChild(n); }
  return n;
}

// The page: the bottom bar 100 px from the left of its holder, its fighters' tops 90 px above the
// holder's bottom, and React reduced to the elements last drawn in each container.
function page() {
  const sent = [], pinged = [], handlers = {}, timers = [];
  const holder = node();
  holder.getBoundingClientRect = rect(20, 0, 1000);
  const bar = node(holder);
  bar.getBoundingClientRect = rect(120, 900, 1000);
  bar.querySelector = (q) => (q === '.Action img.icon' ? { getBoundingClientRect: rect(125, 910, 958) } : null);
  let drawn = null, unmounted = 0, capture = null;
  const doc = {
    getElementById: (id) => (id === 'DashboardWindow' ? bar : null),
    createElement: () => node(),
    addEventListener: (name, fn) => { capture = fn; },
  };
  const engine = {
    on: (name, fn) => { (handlers[name] = handlers[name] || []).push(fn); },
    trigger: (name, ...args) => (handlers[name] || []).forEach((fn) => fn(...args)),
  };
  const win = {
    bindings: { rightClickAction: (a) => pinged.push(a), enableActionTooltip: [], showExtendedActionTooltip: [] },
    React: { createElement: (type, props, children) => ({ type, props, children }) },
    ReactDOM: { render: (el) => { drawn = el; }, unmountComponentAtNode: () => { unmounted++; } },
    Action: 'Action', setTimeout: (fn) => timers.push(fn),
  };
  const picker = ProLeakBarPicker.create(doc, win, engine, (m) => sent.push(m));
  const box = () => holder.children[1] || null;
  const press = (unit, button) => {
    const target = node(box());
    if (unit) { target.attrs['data-unit'] = unit; }
    const e = { target, button, stopped: false, stopPropagation() { e.stopped = true; } };
    capture(e);
    assert.ok(!e.stopped);
    box().listeners.mousedown(e);
    return e;
  };
  return {
    picker, sent, pinged, engine, win, box, press, unmounted: () => unmounted, buttons: () => drawn.children.map((c) => c.children.props),
    size: () => drawn.props.style, outside: () => capture({ target: node(), button: 0 }), later: () => timers.splice(0).forEach((fn) => fn()),
  };
}

const UNITS = [{ unit: 'a', row: 0, image: 'A.png', role: 'tank', gold: 15 }, { unit: 'b', row: 0, image: 'B.png', role: '', gold: 20 },
  { unit: 'c', row: 2, image: 'C.png', role: '', gold: 50 }];

function opened() {
  const p = page();
  p.picker.debug(true);
  p.win.bindings.rightClickAction(2);
  p.picker.units({ place: 2, units: UNITS });
  return p;
}

test('a right click on the bar asks for the fighters in debug mode, and pings otherwise', () => {
  const p = page();
  p.win.bindings.rightClickAction(2);
  assert.deepStrictEqual(p.pinged, [2]);
  p.picker.debug(true);
  p.win.bindings.rightClickAction(2);
  p.win.bindings.rightClickAction(7);
  assert.deepStrictEqual(p.pinged, [2, 7]);
  assert.deepStrictEqual(p.sent, [{ op: 'bar.open', id: 'core/bar', place: 2 }]);
  // The bar shows something else, such as a fighter's upgrades: the game's ping.
  p.picker.units({ place: 2 });
  assert.deepStrictEqual(p.pinged, [2, 7, 2]);
  assert.strictEqual(p.box(), null);
});

test('the fighters stand over the bar, a row a tier, as the game\'s buttons without a tooltip yet', () => {
  const p = opened();
  assert.deepStrictEqual([p.box().style.left, p.box().style.bottom], ['100px', '100px']);
  assert.deepStrictEqual(p.buttons().map((b) => [b.actionId, b.index, b.actionsPerRow, b.image, b.hideTooltip]),
    [[1000, 1, 2, 'A.png', true], [1001, 2, 2, 'B.png', true], [1002, 3, 2, 'C.png', true]]);
  assert.deepStrictEqual([p.size().width, p.size().height], ['124px', '124px']);
});

test('the mouse on a fighter asks for its tooltip once and opens it when it comes', () => {
  const p = opened();
  p.engine.trigger('enableActionTooltip', 1001, true);
  assert.deepStrictEqual(p.sent.slice(1), [{ op: 'bar.tip', id: 'core/bar', place: 2, unit: 'b' }]);
  const shown = [];
  p.engine.on('enableActionTooltip', (id, on) => shown.push([id, on]));
  p.picker.tip({ place: 2, unit: 'b', header: 'Deploy B', subheader: 's', description: 'short', long_description: 'long' });
  assert.deepStrictEqual(shown, [[1001, true]]);
  const b = p.buttons()[1];
  assert.deepStrictEqual([b.hideTooltip, b.header, b.description, b.longDescription], [false, 'Deploy B', 'short', 'long']);
  p.engine.trigger('enableActionTooltip', 1001, false);
  p.engine.trigger('enableActionTooltip', 1001, true);
  assert.strictEqual(p.sent.length, 2);
  // One that comes after the mouse left stays closed.
  p.engine.trigger('enableActionTooltip', 1001, false);
  shown.length = 0;
  p.picker.tip({ place: 2, unit: 'a', header: 'Deploy A' });
  assert.deepStrictEqual(shown, []);
});

test('a click picks the fighter, closes the list and never reaches the game\'s button', () => {
  const p = opened();
  p.win.bindings.enableActionTooltip[1000] = () => {};
  assert.ok(p.press('a', 0).stopped);
  assert.deepStrictEqual(p.sent.slice(1), [{ op: 'bar.pick', id: 'core/bar', place: 2, unit: 'a' }]);
  assert.strictEqual(p.box(), null);
  assert.strictEqual(p.unmounted(), 1);
  assert.strictEqual(p.win.bindings.enableActionTooltip[1000], undefined);
});

test('a click between the fighters does nothing, and a right click closes the list without a pick', () => {
  const p = opened();
  p.press(null, 0);
  assert.notStrictEqual(p.box(), null);
  p.press('a', 2);
  assert.strictEqual(p.box(), null);
  assert.strictEqual(p.sent.length, 1);
});

test('a click elsewhere closes the list, and the right click that closed it does not open it again', () => {
  const p = opened();
  p.outside();
  assert.strictEqual(p.box(), null);
  p.win.bindings.rightClickAction(2);
  assert.strictEqual(p.sent.length, 1);
  p.win.bindings.rightClickAction(2);
  assert.strictEqual(p.sent.length, 2);
  // Another place opens at once, and so does the same place later.
  p.picker.units({ place: 2, units: UNITS });
  p.outside();
  p.win.bindings.rightClickAction(3);
  p.picker.units({ place: 3, units: UNITS });
  p.outside();
  p.later();
  p.win.bindings.rightClickAction(3);
  assert.deepStrictEqual(p.sent.slice(2).map((m) => m.place), [3, 3]);
});

test('debug mode ending closes the list, and an answer that comes later opens nothing', () => {
  const p = opened();
  p.picker.debug(false);
  assert.strictEqual(p.box(), null);
  p.picker.units({ place: 2, units: UNITS });
  assert.strictEqual(p.box(), null);
});
