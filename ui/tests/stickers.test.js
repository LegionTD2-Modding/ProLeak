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
  const timers = [];
  const doc = {
    body,
    createElement: (t) => node(t),
    getElementById: (id) => all(body).find((n) => n.id === id) || null,
    querySelectorAll: () => all(body).filter((n) => n.className === 'loadingSticker'),
  };
  return { doc, cards, timers, stickers: ProLeakStickers.create(doc, (fn) => { timers.push(fn); return timers.length; }, () => timers.pop()) };
}

test('the author name card wears the Standard Essence shine, over the card', () => {
  const p = page(['Bob', 'Kidev ', 'Kidevil']);
  p.stickers.changed();
  const shines = p.doc.getElementById('proleak-sticker-shines').children;
  assert.strictEqual(shines.length, 1);
  assert.strictEqual(shines[0].attrs.src, 'hud/videos/animations/buttonSS.webm');
  assert.strictEqual(shines[0].muted, true);
  assert.deepStrictEqual([shines[0].style.left, shines[0].style.top, shines[0].style.width], ['40px', '300px', '420px']);
});

test('the shine goes with the loading screen', () => {
  const p = page(['Kidev']);
  p.stickers.changed();
  assert.strictEqual(p.timers.length, 1);
  p.doc.body.removeChild(p.cards[0]);
  p.timers[0]();
  assert.strictEqual(p.doc.getElementById('proleak-sticker-shines'), null);
  assert.strictEqual(p.timers.length, 0);
});

test('no card of the author, no shine', () => {
  const p = page(['Bob']);
  p.stickers.changed();
  assert.strictEqual(p.doc.getElementById('proleak-sticker-shines'), null);
  assert.strictEqual(ProLeakStickers.nameOf(card('Kidev')), 'Kidev');
});
