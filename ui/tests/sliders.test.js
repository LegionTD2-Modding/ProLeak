'use strict';
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const Sliders = require('../sliders.js');

// A page: elements with parents, sizes only while in the page, and listeners counted per name.
function page() {
  const listeners = (owner) => ({
    addEventListener(name, fn) { (owner.on[name] = owner.on[name] || []).push(fn); },
    removeEventListener(name, fn) { owner.on[name] = (owner.on[name] || []).filter((f) => f !== fn); },
  });
  const doc = { nodeType: 9, parentNode: null, on: {} };
  Object.assign(doc, listeners(doc));
  function inPage(el) {
    for (let n = el; n; n = n.parentNode) { if (n === doc) { return true; } }
    return false;
  }
  class El {
    constructor(tag) {
      Object.assign(this, { tagName: tag.toUpperCase(), children: [], parentNode: null, style: {}, className: '', attrs: {}, on: {} });
      Object.assign(this, listeners(this));
    }
    get offsetWidth() { return inPage(this) ? 200 : 0; }
    get offsetHeight() { return inPage(this) ? 20 : 0; }
    get nextSibling() { return null; }
    appendChild(c) { c.parentNode = this; this.children.push(c); return c; }
    insertBefore(c) { return this.appendChild(c); }
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; }
    setAttribute(k, v) { this.attrs[k] = String(v); }
    getAttribute(k) { return k in this.attrs ? this.attrs[k] : null; }
    dispatchEvent() { return true; }
  }
  const html = new El('html');
  html.parentNode = doc;
  doc.documentElement = html;
  doc.body = html.appendChild(new El('body'));
  doc.createElement = (tag) => new El(tag);
  doc.createEvent = () => ({ initCustomEvent() {} });
  const win = { on: {}, document: doc, El };
  Object.assign(win, listeners(win));
  return win;
}

// The game's settings: a panel of range inputs, each made a slider as the game's options do.
function settings(win, count) {
  const panel = win.document.body.appendChild(win.document.createElement('div'));
  for (let i = 0; i < count; i++) {
    const input = panel.appendChild(win.document.createElement('input'));
    input.setAttribute('type', 'range');
    win.rangeSlider.create(input, { polyfill: true, min: 0, max: 100, value: 50 });
  }
  return panel;
}

// The library's shape as the game ships it: create keeps one slider per input, each slider
// listens to the window's size and to presses on the page, and measuring a slider outside the
// page throws.
function library(win) {
  const doc = win.document;
  class Slider {
    constructor(el, options) {
      this.element = el;
      this.options = { startEvent: ['mousedown', 'touchstart', 'pointerdown'], ...options };
      this.range = doc.createElement('div');
      el.parentNode.appendChild(this.range);
      this.updates = 0;
      this._startEventListener = () => {};
      this._handleResize = () => this._update();
      this._init();
      win.addEventListener('resize', this._handleResize);
      this.options.startEvent.forEach((n) => doc.addEventListener(n, this._startEventListener));
    }
    _init() { this._update(); }
    _update() {
      let parent = this.range.parentNode;
      while (parent.offsetWidth === 0) { parent = parent.parentNode; }
      this.updates++;
    }
    destroy() {
      win.removeEventListener('resize', this._handleResize);
      delete this.element.rangeSlider;
      if (this.range) { this.range.parentNode.removeChild(this.range); }
    }
    static create(el, options) { if (!el.rangeSlider) { el.rangeSlider = new Slider(el, options); } }
  }
  return Slider;
}

function resize(win) {
  const errors = [];
  for (const fn of win.on.resize || []) {
    try { fn(); } catch (e) { errors.push(e.message); }
  }
  return errors;
}

const count = (owner, name) => (owner.on[name] || []).length;

test('a slider still in the page updates at a resize as the library makes it', () => {
  const win = page();
  win.rangeSlider = library(win);
  assert.strictEqual(Sliders.install(win), true);
  const panel = settings(win, 2);
  assert.deepStrictEqual(resize(win), []);
  for (const input of panel.children.filter((c) => c.tagName === 'INPUT')) {
    assert.strictEqual(input.rangeSlider.updates, 2);
  }
  assert.strictEqual(count(win, 'resize'), 2);
});

test('a slider of closed settings stops at the next resize instead of measuring itself', () => {
  const win = page();
  win.rangeSlider = library(win);
  Sliders.install(win);
  const panel = settings(win, 3);
  win.document.body.removeChild(panel);
  assert.deepStrictEqual(resize(win), []);
  assert.strictEqual(count(win, 'resize'), 0);
  assert.strictEqual(count(win.document, 'mousedown'), 0);
  assert.strictEqual(count(win.document, 'pointerdown'), 0);
  // Its input can be made a slider again.
  assert.strictEqual(panel.children.some((c) => c.rangeSlider), false);
});

test('opening the settings again stops the sliders of the closed ones', () => {
  const win = page();
  win.rangeSlider = library(win);
  Sliders.install(win);
  const first = settings(win, 4);
  win.document.body.removeChild(first);
  settings(win, 4);
  assert.strictEqual(count(win, 'resize'), 4);
  assert.strictEqual(count(win.document, 'touchstart'), 4);
});

test('a library of another shape is left as it is', () => {
  const win = page();
  const create = () => {};
  win.rangeSlider = { create };
  assert.strictEqual(Sliders.install(win), false);
  assert.strictEqual(win.rangeSlider.create, create);
  assert.strictEqual(Sliders.install(page()), false);
});

// The game's own library, from the game folder in GAME.
const shipped = path.join(process.env.GAME || '', 'Legion TD 2_Data', 'uiresources', 'AeonGT', 'lib', 'rangeslider', 'rangeslider.min.js');

function gameLibrary(win) {
  const saved = {};
  const stubs = { window: win, document: win.document, HTMLElement: win.El, setTimeout: (fn) => { fn(); return 0; }, clearTimeout: () => {} };
  for (const key of Object.keys(stubs)) {
    saved[key] = Object.getOwnPropertyDescriptor(global, key);
    Object.defineProperty(global, key, { value: stubs[key], configurable: true, writable: true });
  }
  delete require.cache[shipped];
  win.rangeSlider = require(shipped);
  return () => {
    for (const key of Object.keys(saved)) {
      if (saved[key]) { Object.defineProperty(global, key, saved[key]); } else { delete global[key]; }
    }
  };
}

test('the game\'s library throws at a resize for each slider of closed settings, and not once ProLeak installs', { skip: !fs.existsSync(shipped) && 'no game in GAME' }, () => {
  const bare = page();
  let restore = gameLibrary(bare);
  try {
    bare.document.body.removeChild(settings(bare, 16));
    // The library defers its update; the stubbed timers run it at once, inside the resize.
    const errors = resize(bare);
    assert.strictEqual(errors.length, 16);
    assert.ok(errors.every((m) => m.includes('offsetWidth')), errors[0]);
  } catch (e) {
    restore();
    throw e;
  }
  restore();

  const win = page();
  restore = gameLibrary(win);
  try {
    assert.strictEqual(Sliders.install(win), true);
    const kept = settings(win, 2);
    win.document.body.removeChild(settings(win, 16));
    assert.deepStrictEqual(resize(win), []);
    assert.strictEqual(count(win, 'resize'), 2);
    assert.strictEqual(count(win.document, 'mousedown'), 2);
    assert.ok(kept.children.some((c) => c.rangeSlider));
  } finally {
    restore();
  }
});
