'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakGroundArt = require('../groundart.js');

function node(tag, className) {
  return {
    tagName: tag.toUpperCase(), className: className || '', style: {}, attrs: {}, children: [], textContent: '',
    setAttribute(k, v) { this.attrs[k] = String(v); },
    appendChild(c) { this.children.push(c); return c; },
  };
}
const all = (n) => [n].concat(...n.children.map(all));
const doc = { createElement: (t) => node(t) };

test('a leak reads LEAK over its percent, a pro leak the proleak emote over it, sized to the box', () => {
  const art = ProLeakGroundArt.create();
  const leak = art.leak(doc, { pro: false, percent: 42.4 }, 256, 160);
  assert.deepStrictEqual(leak.children.map((c) => c.textContent), ['LEAK', '42%']);
  assert.deepStrictEqual(leak.children.map((c) => c.style.fontSize), ['67px', '48px']);
  const pro = art.leak(doc, { pro: true, percent: 12 }, 256, 160);
  assert.match(pro.className, /\bpro\b/);
  assert.strictEqual(pro.children[0].attrs.src, 'hud/img/emotesbig/proleak.png');
});

test('a card is the loading screen card, every text as text, nothing from a recording as markup or a path out', () => {
  const art = ProLeakGroundArt.create({ ratingClass: () => 'rating-gold', border: (c) => 'hud/img/border_' + c + '.png', stacksClass: () => 'stacks' });
  const card = art.card(doc, { name: '<b>Kidev</b>', tagline: 'gg', image: 'icons/Avatar.png', countryCode: 'fr', color: '#ff0303',
    showRanks: true, lastSeasonRating: 1500 });
  assert.match(card.className, /\bloadingSticker\b.*\brating-gold\b/);
  const texts = all(card).map((n) => n.textContent).filter(Boolean);
  assert.ok(texts.includes(' <b>Kidev</b>') && texts.includes('gg'));
  assert.ok(all(card).some((n) => n.className === 'flag-icon flag-icon-fr'));
  assert.ok(all(card).some((n) => n.attrs.src === 'hud/img/border_rating-gold.png'));
  const bad = art.card(doc, { name: 'x', image: '"><script>', countryCode: 'f"r', color: 'red; x' });
  assert.ok(!all(bad).some((n) => n.tagName === 'IMG'));
  assert.ok(!all(bad).some((n) => /flag-icon/.test(n.className)));
});

test('swords wear the sender colour; a fighter fills its square, nothing drawn for a bad path', () => {
  const art = ProLeakGroundArt.create();
  assert.strictEqual(art.swords(doc, { color: '#20c000' }).style.backgroundColor, '#20c000');
  assert.strictEqual(art.swords(doc, { color: 'url(x)' }).style.backgroundColor, undefined);
  assert.strictEqual(art.fighter(doc, { image: 'icons/Crab.png' }).attrs.src, 'hud/img/icons/Crab.png');
  assert.strictEqual(art.fighter(doc, { image: '../../x"' }), null);
  assert.strictEqual(art.fighter(doc, { image: '../proleak/x.png' }), null);
});

test('a plugin\'s text is set as text at the box\'s size; a picture only from the game\'s images or ProLeak\'s copy; a board shares the box\'s height', () => {
  const art = ProLeakGroundArt.create();
  const text = art.text(doc, { text: '<b>hi</b>', color: '#ff0000', size: 0.5 }, 256, 64);
  assert.strictEqual(text.textContent, '<b>hi</b>');
  assert.strictEqual(text.style.fontSize, '21px');
  assert.strictEqual(text.style.color, '#ff0000');
  assert.strictEqual(art.image(doc, { src: 'hud/img/icons/Crab.png' }).attrs.src, 'hud/img/icons/Crab.png');
  assert.strictEqual(art.image(doc, { src: 'proleak/ground/tally/pic.png' }).attrs.src, 'proleak/ground/tally/pic.png');
  assert.strictEqual(art.image(doc, { src: 'proleak/ground/tally/../../x.png' }), null);
  assert.strictEqual(art.image(doc, { src: 'http://x/y.png' }), null);
  const board = art.board(doc, { columns: ['A', 'B'], rows: [['1', { text: 2, color: '#00ff00' }]] }, 512, 128);
  assert.deepStrictEqual(board.children.map((r) => r.style.height), ['64px', '64px']);
  assert.deepStrictEqual(all(board).filter((n) => n.tagName === 'TD').map((n) => n.textContent), ['A', 'B', '1', '2']);
});
