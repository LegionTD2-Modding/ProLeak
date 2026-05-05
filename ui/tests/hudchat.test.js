'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakHudChat = require('../hudchat.js');

function node(tag, className, rect) {
  return {
    tagName: tag.toUpperCase(), className: className || '', id: '', style: {}, attrs: {}, children: [], parentNode: null, listeners: {},
    setAttribute(k, v) { this.attrs[k] = String(v); },
    appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
    addEventListener(name, fn) { this.listeners[name] = fn; },
    getBoundingClientRect() { return rect || { left: 0, top: 0, width: 0, height: 0 }; },
  };
}

const all = (n) => [n].concat(...n.children.map(all));

function page(withButtons) {
  const body = node('body');
  const buttons = withButtons ? [node('div', 'hud-button', { left: 1880, top: 900, width: 32, height: 32 }),
    node('div', 'hud-button', { left: 1880, top: 860, width: 32, height: 32 }), node('div', 'hud-button', { left: 1880, top: 0, width: 0, height: 0 })] : [];
  const doc = {
    body,
    createElement: (t) => node(t),
    getElementById: (id) => all(body).find((n) => n.id === id) || null,
    querySelectorAll: (sel) => (sel === '.Module.menubuttons .hud-button' ? buttons : []),
  };
  return { doc, chat: ProLeakHudChat.create(doc, () => 1, () => {}) };
}

test('while a game is watched the chat icon is one of the game\'s HUD buttons, above the highest menu button, as far as they stand apart', () => {
  const { doc, chat } = page(true);
  chat.set(true);
  const button = doc.getElementById('proleak-chat-switch');
  assert.match(button.className, /\bhud-button\b/);
  assert.strictEqual(button.style.backgroundImage, 'url(hud/img/scoreboard/name-chat.png)');
  assert.deepStrictEqual([button.style.left, button.style.top], ['1880px', '820px']);
  chat.set(false);
  assert.strictEqual(doc.getElementById('proleak-chat-switch'), null);
});

test('a click hides the chat and the game messages, with the muted icon; another brings them back', () => {
  const { doc, chat } = page(false);
  chat.set(true);
  const button = doc.getElementById('proleak-chat-switch');
  assert.strictEqual(button.style.bottom, '226px');
  button.listeners.mousedown({ stopPropagation() {} });
  assert.match(doc.body.className, /proleak-chat-muted/);
  assert.strictEqual(button.style.backgroundImage, 'url(hud/img/scoreboard/name-chat-muted.png)');
  // Leaving the watched game shows the chat again; the next one starts hidden as left.
  chat.set(false);
  assert.doesNotMatch(doc.body.className, /proleak-chat-muted/);
  chat.set(true);
  assert.match(doc.body.className, /proleak-chat-muted/);
  doc.getElementById('proleak-chat-switch').listeners.mousedown({ stopPropagation() {} });
  assert.doesNotMatch(doc.body.className, /proleak-chat-muted/);
});

test('while the chat is hidden, so are the damage tracker and wave guide buttons; the others stay', () => {
  const body = node('body');
  const at = (top) => ({ left: 1880, top: top, width: 32, height: 32 });
  const tracker = node('div', 'hud-button', at(820));
  tracker.style.background = 'url(hud/img/small-icons/stats.png)';
  const guide = node('div', 'hud-button', at(860));
  guide.style.background = 'url(hud/img/small-icons/guide.png)';
  const options = node('div', 'hud-button', at(900));
  options.style.background = 'url(hud/img/small-icons/options.png)';
  const buttons = [tracker, guide, options];
  const doc = {
    body,
    createElement: (t) => node(t),
    getElementById: (id) => all(body).find((n) => n.id === id) || null,
    querySelectorAll: (sel) => (sel === '.Module.menubuttons .hud-button' ? buttons : []),
  };
  const chat = ProLeakHudChat.create(doc, () => 1, () => {});
  chat.set(true);
  const button = doc.getElementById('proleak-chat-switch');
  button.listeners.mousedown({ stopPropagation() {} });
  assert.deepStrictEqual(buttons.map((b) => b.style.display), ['none', 'none', undefined]);
  button.listeners.mousedown({ stopPropagation() {} });
  assert.deepStrictEqual(buttons.map((b) => b.style.display), ['', '', undefined]);
  button.listeners.mousedown({ stopPropagation() {} });
  // Leaving the watched game brings them back.
  chat.set(false);
  assert.deepStrictEqual(buttons.map((b) => b.style.display), ['', '', undefined]);
});
