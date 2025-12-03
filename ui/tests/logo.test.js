'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakLogo = require('../logo.js');

// Just enough of a document: elements with children, ids, classes and attributes.
function fakeDocument() {
  function el(tag) {
    return {
      tagName: tag.toUpperCase(), children: [], attrs: {}, className: '', id: '', parentNode: null,
      setAttribute(k, v) { this.attrs[k] = String(v); },
      appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
      removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
    };
  }
  const body = el('body');
  return { body, createElement: el, getElementById: (id) => body.children.find((c) => c.id === id) || null };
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

test('the loading screen gets its own placement', () => {
  const doc = fakeDocument();
  const logo = ProLeakLogo.create(doc);
  logo.show('loading');
  assert.strictEqual(doc.getElementById('proleak-logo').className, 'proleak-logo proleak-logo-loading');
  logo.show('mods');
  assert.strictEqual(doc.getElementById('proleak-logo').className, 'proleak-logo');
});
