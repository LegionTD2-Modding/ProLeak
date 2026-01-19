'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakPlaybar = require('../playbar.js');

function fakeDocument() {
  function el(tag) {
    return {
      tagName: tag.toUpperCase(), children: [], attrs: {}, className: '', id: '', parentNode: null, style: {}, textContent: '', listeners: {},
      setAttribute(k, v) { this.attrs[k] = String(v); },
      appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
      removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
      addEventListener(name, fn) { this.listeners[name] = fn; },
    };
  }
  const body = el('body');
  return { body, createElement: el, getElementById: (id) => body.children.find((c) => c.id === id) || null };
}

const show = (bar, buttons, rate) => bar.set({ op: 'playback.bar', id: 'core/playback', show: true, buttons, rate });

test('the bar shows the buttons it is given, named for what they do, and the speed', () => {
  const doc = fakeDocument();
  const bar = ProLeakPlaybar.create(doc, () => {}, fakeTimers());
  show(bar, ['pause', 'slower', 'faster'], 2);
  const box = doc.getElementById('proleak-playback-bar');
  assert.deepStrictEqual(box.children.map((c) => c.textContent), ['Pause', 'Slower', '2x', 'Faster']);
  assert.ok(box.children.every((c) => /debug-link/.test(c.className)));
});

test('a press asks for its control', () => {
  const doc = fakeDocument();
  const sent = [];
  const bar = ProLeakPlaybar.create(doc, (m) => sent.push(m), fakeTimers());
  show(bar, ['play', 'slower', 'faster', 'quit'], 1);
  const quit = doc.getElementById('proleak-playback-bar').children.find((c) => c.textContent === 'Quit');
  quit.listeners.mousedown({});
  assert.deepStrictEqual(sent, [{ op: 'playback.control', id: 'core/playback', button: 'quit' }]);
});

test('the bar is redrawn on each change and leaves when hidden', () => {
  const doc = fakeDocument();
  const bar = ProLeakPlaybar.create(doc, () => {}, fakeTimers());
  show(bar, ['pause', 'slower', 'faster'], 1);
  show(bar, ['play', 'slower', 'faster'], 1);
  assert.strictEqual(doc.body.children.length, 1);
  assert.strictEqual(doc.getElementById('proleak-playback-bar').children[0].textContent, 'Play');
  bar.set({ op: 'playback.bar', id: 'core/playback', show: false });
  assert.strictEqual(doc.getElementById('proleak-playback-bar'), null);
});

test('an unknown button is left out', () => {
  const doc = fakeDocument();
  const bar = ProLeakPlaybar.create(doc, () => {}, fakeTimers());
  show(bar, ['pause', 'eval', 'help'], 1);
  assert.deepStrictEqual(doc.getElementById('proleak-playback-bar').children.map((c) => c.textContent), ['Pause']);
});

test('the bar buttons take the size of the game sandbox buttons wherever the bar sits', () => {
  // The game draws its sandbox buttons inside #Masthead (16px text); the bar sits on the body,
  // so it sets the same text size, line height and padding itself.
  const css = require('fs').readFileSync(require('path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const rule = /\.proleak-playback-bar > span \{([^}]*)\}/.exec(css);
  assert.ok(rule, 'a rule for the bar buttons');
  for (const decl of ['display: inline-block', 'font-size: 16px', 'line-height: normal', 'padding: 6px', 'white-space: nowrap']) {
    assert.ok(rule[1].includes(decl), decl);
  }
});

function withMasthead(rect) {
  const doc = fakeDocument();
  const masthead = doc.createElement('div');
  masthead.id = 'Masthead';
  masthead.getBoundingClientRect = () => rect;
  doc.body.appendChild(masthead);
  return doc;
}

function fakeTimers() {
  const t = { ticks: [], cleared: [] };
  t.setInterval = (fn) => { t.ticks.push(fn); return t.ticks.length; };
  t.clearInterval = (id) => { t.cleared.push(id); };
  return t;
}

test('the bar sits against the left of the top bar, clear of it', () => {
  const doc = withMasthead({ left: 684, top: 14, width: 552, height: 145 });
  const bar = ProLeakPlaybar.create(doc, () => {}, fakeTimers());
  show(bar, ['pause', 'slower', 'faster'], 1);
  const box = doc.getElementById('proleak-playback-bar');
  box.offsetWidth = 300;
  bar.place();
  assert.deepStrictEqual([box.style.left, box.style.top], ['376px', '14px']);
});

test('the bar follows the top bar when it moves, and stops looking once hidden', () => {
  const rect = { left: 684, top: 14, width: 552, height: 145 };
  const doc = withMasthead(rect);
  const timers = fakeTimers();
  const bar = ProLeakPlaybar.create(doc, () => {}, timers);
  show(bar, ['pause'], 1);
  const box = doc.getElementById('proleak-playback-bar');
  box.offsetWidth = 100;
  rect.left = 900;
  timers.ticks[0]();
  assert.strictEqual(box.style.left, '792px');
  bar.set({ op: 'playback.bar', id: 'core/playback', show: false });
  assert.deepStrictEqual(timers.cleared, [1]);
});

test('without a top bar the bar keeps to the top left corner', () => {
  const doc = fakeDocument();
  const bar = ProLeakPlaybar.create(doc, () => {}, fakeTimers());
  show(bar, ['pause'], 1);
  const box = doc.getElementById('proleak-playback-bar');
  assert.deepStrictEqual([box.style.left, box.style.top], [undefined, undefined]);
  assert.match(require('fs').readFileSync(require('path').join(__dirname, '..', 'proleak.css'), 'utf8'),
    /\.proleak-playback-bar \{ position: fixed; z-index: 40; top: 1vh; left: 1vw; white-space: nowrap; \}/);
});
