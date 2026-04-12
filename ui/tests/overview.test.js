'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakOverview = require('../overview.js');

function el(cls, style) {
  const e = { className: cls, style: Object.assign({}, style), attrs: {}, parentNode: null, children: [],
    setAttribute(k, v) { this.attrs[k] = String(v); }, getAttribute(k) { return k in this.attrs ? this.attrs[k] : null; } };
  return e;
}

function page() {
  const header = el('header', { background: 'url(hud/img/victory/DefeatBG.png)' });
  const banner = el('defeat', { paddingTop: '35.18vh' });
  banner.parentNode = header;
  const row = el('defeat', {});                 // a match history row's result: not the banner
  const all = [banner, row];
  return { header, banner, row, doc: { querySelectorAll: () => all } };
}

test('while the overview shows, the end popup banner is hidden and the rest of the page is not', () => {
  const p = page();
  let looking = null;
  const o = ProLeakOverview.create(p.doc, (fn) => { looking = fn; return 1; });
  o.set(true);
  assert.strictEqual(p.banner.style.visibility, 'hidden');
  assert.strictEqual(p.header.style.background, 'none');
  assert.strictEqual(p.row.style.visibility, undefined);
  assert.ok(looking, 'it keeps looking for a banner the game draws later');
});

test('when the overview stops, the banner comes back as it was', () => {
  const p = page();
  const o = ProLeakOverview.create(p.doc, () => 1);
  o.set(true);
  o.set(false);
  assert.strictEqual(p.banner.style.visibility, '');
  assert.strictEqual(p.header.style.background, 'url(hud/img/victory/DefeatBG.png)');
});
