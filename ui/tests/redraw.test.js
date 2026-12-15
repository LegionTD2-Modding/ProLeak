'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakRedraw = require('../redraw.js');

function page() {
  const listeners = {};
  function Kings() {}
  Kings.prototype.componentDidUpdate = function () { this.updated = (this.updated || 0) + 1; };
  function Wave() {}
  const later = [];
  const win = { Kings, Wave, addEventListener: (name, fn) => { listeners[name] = fn; }, setTimeout: (fn) => later.push(fn) };
  return { win, listeners, Kings, Wave, later };
}

test('a function runs after each mount and update of the views it names', () => {
  const p = page();
  const r = ProLeakRedraw.create(p.win);
  let runs = 0;
  r.after(['Kings', 'Wave'], () => { runs += 1; });
  const kings = new p.Kings();
  kings.componentDidMount();
  kings.componentDidUpdate();
  new p.Wave().componentDidUpdate();
  assert.strictEqual(runs, 3);
  // The view's own method still runs.
  assert.strictEqual(kings.updated, 1);
});

test('a view is wrapped once however many functions follow it, and a stopped one runs no more', () => {
  const p = page();
  const r = ProLeakRedraw.create(p.win);
  const seen = [];
  const stop = r.after(['Kings'], () => seen.push('a'));
  r.after(['Kings'], () => seen.push('b'));
  new p.Kings().componentDidUpdate();
  stop();
  new p.Kings().componentDidUpdate();
  assert.deepStrictEqual(seen, ['a', 'b', 'b']);
});

test('a resize runs each function once, and a view the page lacks is left alone', () => {
  const p = page();
  const r = ProLeakRedraw.create(p.win);
  let runs = 0;
  r.after(['Kings', 'Wave', 'Nothing'], () => { runs += 1; });
  p.listeners.resize();
  assert.strictEqual(runs, 1);
});

test('a function that throws stops neither the view nor the others', () => {
  const p = page();
  const r = ProLeakRedraw.create(p.win);
  let ran = false;
  r.after(['Kings'], () => { throw new Error('broken'); });
  r.after(['Kings'], () => { ran = true; });
  const kings = new p.Kings();
  kings.componentDidUpdate();
  assert.ok(ran);
  assert.strictEqual(kings.updated, 1);
});

test('the first failure of a function goes to the game\'s log, once', () => {
  const p = page();
  const logged = [];
  p.win.console = { log: (line) => logged.push(line) };
  const r = ProLeakRedraw.create(p.win);
  r.after(['Kings'], () => { throw new TypeError('no children'); });
  const kings = new p.Kings();
  kings.componentDidUpdate();
  kings.componentDidUpdate();
  p.listeners.resize();
  assert.strictEqual(logged.length, 1);
  assert.ok(logged[0].startsWith('ProLeak redraw after Kings: TypeError: no children'));
});

test('a view taken away runs the functions once it has left the page', () => {
  const p = page();
  const r = ProLeakRedraw.create(p.win);
  let runs = 0;
  r.after(['Kings'], () => { runs += 1; });
  new p.Kings().componentWillUnmount();
  assert.strictEqual(runs, 0);
  p.later.forEach((fn) => fn());
  assert.strictEqual(runs, 1);
});

test('a function learns the view drawn, and none once a view is taken away', () => {
  const p = page();
  const r = ProLeakRedraw.create(p.win);
  const seen = [];
  r.after(['Kings'], (view) => seen.push(view));
  const kings = new p.Kings();
  kings.componentDidMount();
  kings.componentWillUnmount();
  p.later.forEach((fn) => fn());
  assert.deepStrictEqual(seen, [kings, null]);
});
