'use strict';
const test = require('node:test');
const assert = require('node:assert');

// The game page, reduced to what bootstrap.js touches. The game's own loadView listener is
// registered first, as on the real page, and records the credits menu it would render.
function loadBootstrap() {
  const listeners = {};
  const triggered = [];
  const sent = [];
  const rendered = [];
  global.window = global;
  global.engine = {
    on: (name, fn) => { (listeners[name] = listeners[name] || []).push(fn); },
    trigger: (name, ...args) => {
      triggered.push([name, ...args]);
      (listeners[name] || []).forEach((fn) => fn(...args));
    },
    call: (name, json) => sent.push(JSON.parse(json)),
  };
  const root = { style: {} };
  global.document = { createElement: () => root, body: { appendChild: () => {} } };
  global.React = { createElement: () => ({}) };
  global.ReactDOM = { render: (el, node) => rendered.push(node), unmountComponentAtNode: () => true };
  global.ProLeakRender = { page: () => ({}) };
  global.ProLeakMenu = require('../menu.js');
  global.ProLeakPanels = require('../panels.js');
  delete require.cache[require.resolve('../bootstrap.js')];
  require('../bootstrap.js');
  const toPage = (m) => engine.trigger('proleak', JSON.stringify(m));
  return { triggered, sent, rendered, root, toPage };
}

test('the page reports ready once loaded', () => {
  const b = loadBootstrap();
  assert.deepStrictEqual(b.sent[0], { op: 'ready' });
});

test('ClosingAnOpenPageOnUnload', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'page.set', id: 'a.b/p', title: 'P', tree: { type: 'column', children: [] } });
  b.toPage({ op: 'page.open', id: 'a.b/p' });
  assert.strictEqual(window.ProLeak.open, 'a.b/p');
  assert.strictEqual(b.root.style.display, 'block');

  b.toPage({ op: 'page.remove', id: 'a.b/p' });
  assert.strictEqual(window.ProLeak.open, null);
  assert.strictEqual(b.root.style.display, 'none');
  assert.deepStrictEqual(b.triggered[b.triggered.length - 1], ['loadView', 'launcher']);
  assert.ok(!('a.b/p' in window.ProLeak.pages));
  assert.ok(b.sent.some((m) => m.op === 'page.closed' && m.page === 'a.b/p'));
});

test('removing a page that is not open leaves the view alone', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'page.set', id: 'a.b/q', title: 'Q', tree: { type: 'column', children: [] } });
  const before = b.triggered.length;
  b.toPage({ op: 'page.remove', id: 'a.b/q' });
  assert.strictEqual(b.triggered.length, before + 1);   // only the 'proleak' message itself
});

test('a popup removed on unload is hidden only while it is the one showing', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'popup', id: 'a.b/popup/1', title: 't', text: 'x', buttons: ['OK'] });
  b.toPage({ op: 'popup.remove', id: 'a.b/popup/2' });
  assert.ok(!b.triggered.some((t) => t[0] === 'hidePopup'));
  b.toPage({ op: 'popup.remove', id: 'a.b/popup/1' });
  assert.ok(b.triggered.some((t) => t[0] === 'hidePopup'));
});
