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
  const bar = ProLeakPlaybar.create(doc, () => {});
  show(bar, ['pause', 'slower', 'faster', 'help'], 2);
  const box = doc.getElementById('proleak-playback-bar');
  assert.deepStrictEqual(box.children.map((c) => c.textContent), ['Pause', 'Slower', '2x', 'Faster', 'Help']);
  assert.ok(box.children.every((c) => /debug-link/.test(c.className)));
});

test('a press asks for its control', () => {
  const doc = fakeDocument();
  const sent = [];
  const bar = ProLeakPlaybar.create(doc, (m) => sent.push(m));
  show(bar, ['play', 'slower', 'faster', 'help', 'quit'], 1);
  const quit = doc.getElementById('proleak-playback-bar').children.find((c) => c.textContent === 'Quit');
  quit.listeners.mousedown({});
  assert.deepStrictEqual(sent, [{ op: 'playback.control', id: 'core/playback', button: 'quit' }]);
});

test('the bar is redrawn on each change and leaves when hidden', () => {
  const doc = fakeDocument();
  const bar = ProLeakPlaybar.create(doc, () => {});
  show(bar, ['pause', 'slower', 'faster', 'help'], 1);
  show(bar, ['play', 'slower', 'faster', 'help'], 1);
  assert.strictEqual(doc.body.children.length, 1);
  assert.strictEqual(doc.getElementById('proleak-playback-bar').children[0].textContent, 'Play');
  bar.set({ op: 'playback.bar', id: 'core/playback', show: false });
  assert.strictEqual(doc.getElementById('proleak-playback-bar'), null);
});

test('an unknown button is left out', () => {
  const doc = fakeDocument();
  const bar = ProLeakPlaybar.create(doc, () => {});
  show(bar, ['pause', 'eval'], 1);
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
