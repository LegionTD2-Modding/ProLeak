'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakLogo = require('../logo.js');

// Just enough of a document: elements with children, ids, classes and attributes.
function fakeDocument() {
  function el(tag) {
    return {
      tagName: tag.toUpperCase(), children: [], attrs: {}, className: '', id: '', parentNode: null, style: {},
      setAttribute(k, v) { this.attrs[k] = String(v); },
      appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
      removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
    };
  }
  const body = el('body');
  return { body, createElement: el, getElementById: (id) => body.children.find((c) => c.id === id) || null };
}

function fakeTimers() {
  const t = { ticks: [], cleared: [] };
  t.setInterval = (fn) => { t.ticks.push(fn); return t.ticks.length; };
  t.clearInterval = (id) => { t.cleared.push(id); };
  return t;
}

test('the logo stacks a still base and one layer per part, each fading in turn', () => {
  const doc = fakeDocument();
  const logo = ProLeakLogo.create(doc, fakeTimers());
  logo.show('mods');
  const box = doc.getElementById('proleak-logo');
  assert.ok(box);
  assert.deepStrictEqual(box.children.map((i) => i.attrs.src),
    ['proleak/logo-base.svg', 'proleak/logo-a.svg', 'proleak/logo-b.svg', 'proleak/logo-c.svg']);
  assert.deepStrictEqual(box.children.map((i) => i.className),
    ['proleak-logo-base', 'proleak-logo-part proleak-logo-a', 'proleak-logo-part proleak-logo-b', 'proleak-logo-part proleak-logo-c']);
});

test('the logo shows once for any number of reasons and leaves with the last', () => {
  const doc = fakeDocument();
  const logo = ProLeakLogo.create(doc, fakeTimers());
  logo.show('mods');
  logo.show('loading');
  logo.show('mods');
  assert.strictEqual(doc.body.children.length, 1);
  logo.hide('mods');
  assert.ok(doc.getElementById('proleak-logo'));
  logo.hide('loading');
  assert.strictEqual(doc.getElementById('proleak-logo'), null);
  logo.hide('loading');
  assert.strictEqual(doc.body.children.length, 0);
});

test('the loading screen gets its own placement', () => {
  const doc = fakeDocument();
  const logo = ProLeakLogo.create(doc, fakeTimers());
  logo.show('loading');
  assert.strictEqual(doc.getElementById('proleak-logo').className, 'proleak-logo proleak-logo-loading');
  logo.show('mods');
  assert.strictEqual(doc.getElementById('proleak-logo').className, 'proleak-logo');
});

// A loading screen with bot stickers: images the game draws, with their place on screen.
function loadingScreen(doc, stickers) {
  const imgs = stickers.map(([src, left, top, size]) => ({
    getAttribute: (k) => (k === 'src' ? src : null),
    getBoundingClientRect: () => ({ left, top, width: size, height: size }),
  }));
  doc.querySelectorAll = (sel) => (sel === 'img' ? imgs : []);
  return imgs;
}


test('a bot sticker on the loading screen gets the helmet parts fading over it', () => {
  const doc = fakeDocument();
  const timers = fakeTimers();
  loadingScreen(doc, [['hud/img/../../proleak/bot-base.svg', 100, 40, 64], ['hud/img/icons/DefaultAvatar.png', 300, 40, 64],
    ['hud/img/../../proleak/bot-base.svg', 500, 40, 64]]);
  const logo = ProLeakLogo.create(doc, timers);
  logo.show('loading');
  timers.ticks[0]();
  const helmets = doc.getElementById('proleak-bot-helmets');
  assert.strictEqual(helmets.children.length, 2);
  const first = helmets.children[0];
  assert.deepStrictEqual([first.style.left, first.style.top, first.style.width, first.style.height], ['100px', '40px', '64px', '64px']);
  assert.deepStrictEqual(first.children.map((i) => [i.attrs.src, i.className]),
    [['proleak/bot-a.svg', 'proleak-logo-part proleak-logo-a'], ['proleak/bot-b.svg', 'proleak-logo-part proleak-logo-b'],
      ['proleak/bot-c.svg', 'proleak-logo-part proleak-logo-c']]);
  assert.strictEqual(helmets.children[1].style.left, '500px');
});

test('the helmets follow their stickers and leave with the loading screen', () => {
  const doc = fakeDocument();
  const timers = fakeTimers();
  const logo = ProLeakLogo.create(doc, timers);
  loadingScreen(doc, [['hud/img/../../proleak/bot-base.svg', 100, 40, 64]]);
  logo.show('loading');
  timers.ticks[0]();
  loadingScreen(doc, [['hud/img/../../proleak/bot-base.svg', 120, 50, 64]]);
  timers.ticks[0]();
  const helmets = doc.getElementById('proleak-bot-helmets');
  assert.strictEqual(helmets.children.length, 1);
  assert.strictEqual(helmets.children[0].style.left, '120px');
  logo.hide('loading');
  assert.strictEqual(doc.getElementById('proleak-bot-helmets'), null);
  assert.deepStrictEqual(timers.cleared, [1]);
});

test('the Mods page alone shows no helmets', () => {
  const doc = fakeDocument();
  const timers = fakeTimers();
  ProLeakLogo.create(doc, timers).show('mods');
  assert.strictEqual(timers.ticks.length, 0);
});

test('the page timers are called as the page calls them', () => {
  // A browser refuses setInterval called on another object ("Illegal invocation").
  const realSet = global.setInterval;
  const realClear = global.clearInterval;
  const started = [];
  global.setInterval = function (fn) { if (this !== undefined && this !== global) { throw new TypeError('Illegal invocation'); } started.push(fn); return 7; };
  global.clearInterval = function () { if (this !== undefined && this !== global) { throw new TypeError('Illegal invocation'); } };
  try {
    const doc = fakeDocument();
    const logo = ProLeakLogo.create(doc);
    logo.show('loading');
    assert.ok(doc.getElementById('proleak-logo'));
    assert.strictEqual(started.length, 1);
    logo.hide('loading');
  } finally {
    global.setInterval = realSet;
    global.clearInterval = realClear;
  }
});
