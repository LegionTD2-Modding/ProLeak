'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakStickers = require('../stickers.js');

function node(tag, className, text) {
  return {
    tagName: tag.toUpperCase(), className: className || '', id: '', style: {}, attrs: {}, children: [], parentNode: null, textContent: text || '',
    setAttribute(k, v) { this.attrs[k] = String(v); },
    appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
    querySelector(sel) { return all(this).find((n) => n !== this && ('.' + n.className) === sel) || null; },
    getBoundingClientRect() { return { left: 40, top: 300, width: 420, height: 120 }; },
  };
}

const all = (n) => [n].concat(...n.children.map(all));

// A name card as the game draws it: the flag (with its country in a tooltip), then the name.
function card(name) {
  const sticker = node('div', 'loadingSticker');
  const line = sticker.appendChild(node('div', 'loadingStickerName'));
  line.appendChild(node('span', 'flag-icon', 'France'));
  line.appendChild(node('span', '', name));
  return sticker;
}

function page(names) {
  const body = node('body');
  const cards = names.map((n) => body.appendChild(card(n)));
  const followed = [];
  const doc = {
    body,
    createElement: (t) => node(t),
    getElementById: (id) => all(body).find((n) => n.id === id) || null,
    querySelectorAll: () => all(body).filter((n) => n.className === 'loadingSticker'),
  };
  const redraw = () => followed.forEach((f) => f.fn());
  return { doc, cards, followed, redraw, stickers: ProLeakStickers.create(doc, { after: (names, fn) => followed.push({ names, fn }) }) };
}

const DONORS = [{ name: 'Kidev', animation: 'buttonSS.webm' }, { name: 'Ann', animation: 'buttonPE.webm' }];

test('a donor name card wears their animation, over the card', () => {
  const p = page(['Bob', 'Kidev ', 'Kidevil', 'Ann']);
  p.stickers.donors(DONORS);
  const shines = p.doc.getElementById('proleak-sticker-shines').children;
  assert.deepStrictEqual(shines.map((v) => v.attrs.src), ['hud/videos/animations/buttonSS.webm', 'hud/videos/animations/buttonPE.webm']);
  assert.strictEqual(shines[0].muted, true);
  assert.deepStrictEqual([shines[0].style.left, shines[0].style.top, shines[0].style.width], ['40px', '300px', '420px']);
});

test('until the donors file is read, no card wears anything', () => {
  const p = page(['Kidev']);
  p.stickers.changed();
  assert.strictEqual(p.doc.getElementById('proleak-sticker-shines'), null);
});

test('only a bare file of the game\'s animations is played', () => {
  const p = page(['Far', 'Up', 'Gif', 'Kidev']);
  p.stickers.donors([{ name: 'Far', animation: 'https://example.org/x.webm' }, { name: 'Up', animation: '../x.webm' },
    { name: 'Gif', animation: 'x.gif' }, { name: 'Kidev', animation: 'buttonSS.webm' }]);
  const shines = p.doc.getElementById('proleak-sticker-shines').children;
  assert.deepStrictEqual(shines.map((v) => v.attrs.src), ['hud/videos/animations/buttonSS.webm']);
});

test('the animation goes with the loading screen', () => {
  const p = page(['Kidev']);
  p.stickers.donors(DONORS);
  assert.deepStrictEqual(p.followed[0].names, ['LoadingView', 'LoadingSticker', 'LoadingStickerSpectator']);
  p.doc.body.removeChild(p.cards[0]);
  p.redraw();
  assert.strictEqual(p.doc.getElementById('proleak-sticker-shines'), null);
});

test('no card of a donor, no animation; a name followed by a mark still is theirs', () => {
  const p = page(['Bob']);
  p.stickers.donors(DONORS);
  assert.strictEqual(p.doc.getElementById('proleak-sticker-shines'), null);
  assert.strictEqual(ProLeakStickers.nameOf(card('Kidev')), 'Kidev');
  assert.strictEqual(ProLeakStickers.shows('Kidev (Q)', 'Kidev'), true);
  assert.strictEqual(ProLeakStickers.shows('Kidevil', 'Kidev'), false);
});
