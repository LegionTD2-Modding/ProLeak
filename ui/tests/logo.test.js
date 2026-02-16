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
  return { body, createElement: el, getElementById: (id) => body.children.find((c) => c.id === id) || null, querySelectorAll: () => [] };
}


test('the logo stacks a still base and one layer per part, each fading in turn', () => {
  const doc = fakeDocument();
  const logo = ProLeakLogo.create(doc);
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
  const logo = ProLeakLogo.create(doc);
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

test('the loading logo fades in once, and the Mods page shows it at once', () => {
  const doc = fakeDocument();
  let now = 1000;
  const logo = ProLeakLogo.create(doc, () => now);
  assert.strictEqual(logo.settling(), 0);
  logo.show('loading');
  assert.match(doc.getElementById('proleak-logo').style.animation, /^proleak-logo-in 600ms /);
  assert.strictEqual(logo.settling(), 600);
  now = 1400;
  logo.show('loading');                                    // the map arrives: the fade goes on
  assert.strictEqual(logo.settling(), 200);
  now = 1700;
  assert.strictEqual(logo.settling(), 0);
  logo.hide('loading');
  now = 2000;
  logo.show('mods');
  assert.strictEqual(doc.getElementById('proleak-logo').style.animation, '');
  logo.show('loading');
  assert.strictEqual(logo.settling(), 0);
});

test('the loading screen gets its own placement', () => {
  const doc = fakeDocument();
  const logo = ProLeakLogo.create(doc);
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
  loadingScreen(doc, [['hud/img/../../proleak/bot-base.svg', 100, 40, 64], ['hud/img/icons/DefaultAvatar.png', 300, 40, 64],
    ['hud/img/../../proleak/bot-base.svg', 500, 40, 64]]);
  ProLeakLogo.create(doc).show('loading');
  const helmets = doc.getElementById('proleak-bot-helmets');
  assert.strictEqual(helmets.children.length, 2);
  const first = helmets.children[0];
  assert.deepStrictEqual([first.style.left, first.style.top, first.style.width, first.style.height], ['100px', '40px', '64px', '64px']);
  assert.deepStrictEqual(first.children.map((i) => [i.attrs.src, i.className]),
    [['proleak/bot-a.svg', 'proleak-logo-part proleak-logo-a'], ['proleak/bot-b.svg', 'proleak-logo-part proleak-logo-b'],
      ['proleak/bot-c.svg', 'proleak-logo-part proleak-logo-c']]);
  assert.strictEqual(helmets.children[1].style.left, '500px');
});

test('the helmets follow their stickers each time the game redraws them, and leave with the loading screen', () => {
  const doc = fakeDocument();
  loadingScreen(doc, []);
  const logo = ProLeakLogo.create(doc);
  logo.show('loading');
  assert.strictEqual(doc.getElementById('proleak-bot-helmets'), null);
  loadingScreen(doc, [['hud/img/../../proleak/bot-base.svg', 100, 40, 64]]);
  logo.stickersChanged();
  loadingScreen(doc, [['hud/img/../../proleak/bot-base.svg', 120, 50, 64]]);
  logo.stickersChanged();
  const helmets = doc.getElementById('proleak-bot-helmets');
  assert.strictEqual(helmets.children.length, 1);
  assert.strictEqual(helmets.children[0].style.left, '120px');
  logo.hide('loading');
  assert.strictEqual(doc.getElementById('proleak-bot-helmets'), null);
});

test('the Mods page alone shows no helmets, whatever the game redraws', () => {
  const doc = fakeDocument();
  loadingScreen(doc, [['hud/img/../../proleak/bot-base.svg', 100, 40, 64]]);
  const logo = ProLeakLogo.create(doc);
  logo.show('mods');
  logo.stickersChanged();
  assert.strictEqual(doc.getElementById('proleak-bot-helmets'), null);
});

test('a part follows proleak-logo.svg: orange from 15% to 35% of its 2.4 s, dark at the ends', () => {
  const level = ProLeakLogo.level;
  assert.strictEqual(level(0), 0);
  assert.strictEqual(level(360), 1);
  assert.strictEqual(level(600), 1);
  assert.strictEqual(level(840), 1);
  assert.ok(level(180) > 0 && level(180) < 1);
  assert.ok(level(1600) > 0 && level(1600) < level(1000));
  assert.ok(level(2399) < 0.001);
  assert.strictEqual(level(2400 + 360), 1);
});

test('every part on the page is lit from one clock, the middle 0.3 s and the bottom 0.6 s behind the top', () => {
  const parts = ['a', 'b', 'c', 'a'].map((p) => ({ attrs: { 'data-part': p }, style: {}, getAttribute(k) { return this.attrs[k]; } }));
  let now = 0;
  const logo = ProLeakLogo.create({ querySelectorAll: (sel) => (sel === '.proleak-logo-part' ? parts : []) }, () => now);
  // 0.5 s in: the top is lit, the middle rising, the bottom not yet.
  now = 500;
  logo.tick();
  assert.strictEqual(parts[0].style.opacity, '1');
  assert.ok(Number(parts[1].style.opacity) > 0 && Number(parts[1].style.opacity) < 1);
  assert.ok(Number(parts[2].style.opacity) < 0.05);
  // A second logo's top part (a helmet drawn later) matches the first's.
  assert.strictEqual(parts[3].style.opacity, parts[0].style.opacity);
  // 1 s in: all three lit, the top just starting to fade.
  now = 1000;
  logo.tick();
  assert.ok(Number(parts[0].style.opacity) > 0.9 && Number(parts[0].style.opacity) < 1);
  assert.deepStrictEqual([parts[1].style.opacity, parts[2].style.opacity], ['1', '1']);
});
