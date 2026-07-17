'use strict';
const test = require('node:test');
const assert = require('node:assert');
const CaveIcons = require('../caveicons.js');

function node(tag) {
  return {
    tagName: tag.toUpperCase(), className: '', id: '', attrs: {}, children: [], parentNode: null, textContent: '',
    get firstChild() { return this.children[0] || null; },
    setAttribute(k, v) { this.attrs[k] = String(v); },
    appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
  };
}

function page() {
  const body = node('body');
  const head = node('head');
  const main = body.appendChild(node('div'));
  main.id = 'main';
  main.appendChild(node('div'));                      // the game's own drawing
  const handlers = {};
  const unmounted = [];
  const doc = { body, head, createElement: node, getElementById: (id) => (id === 'main' ? main : null) };
  const engine = { on: (name, fn) => { handlers[name] = fn; } };
  return { doc, main, handlers, unmounted, reactDom: { unmountComponentAtNode: (n) => unmounted.push(n) } };
}

test('each kind of send shows once with its count, in the order each kind first came', () => {
  assert.deepStrictEqual(CaveIcons.group(['icons/Snail.png', 'icons/Brute.png', 'icons/Snail.png', 'icons/Snail.png', '../x.png', 7]),
    [{ icon: 'icons/Snail.png', count: 3 }, { icon: 'icons/Brute.png', count: 1 }]);
});

test('the page draws what the game sends: the mythium, then each kind with its count over the icon', () => {
  const p = page();
  assert.ok(CaveIcons.install(p.doc, { on: (n, fn) => { p.handlers[n] = fn; } }, p.reactDom));
  assert.deepStrictEqual(p.unmounted, [p.main]);
  p.handlers.updateMercenaryIcons(['icons/Snail.png', 'icons/Snail.png', 'icons/KingAttack.png'], 120);
  const box = p.main.children[0];
  assert.strictEqual(p.main.children.length, 1);
  assert.strictEqual(box.id, 'MercenaryCaveIcons');
  assert.strictEqual(box.children[0].className, 'mythium-text');
  const sent = box.children.slice(1);
  assert.deepStrictEqual(sent.map((s) => [s.children[0].attrs.src, s.children[1].textContent]),
    [['hud/img/icons/Snail.png', '2'], ['hud/img/icons/KingAttack.png', '1']]);
  // Nothing sent: nothing drawn.
  p.handlers.updateMercenaryIcons([], 0);
  assert.strictEqual(p.main.children[0].children.length, 0);
});

test('a page without the game\'s root or engine is left alone', () => {
  const p = page();
  assert.strictEqual(CaveIcons.install({ getElementById: () => null }, { on() {} }, p.reactDom), false);
  assert.deepStrictEqual(p.unmounted, []);
});
