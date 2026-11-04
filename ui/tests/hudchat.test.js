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

function page(withButtons, send) {
  const body = node('body');
  const buttons = withButtons ? [node('div', 'hud-button', { left: 1880, top: 900, width: 32, height: 32 }),
    node('div', 'hud-button', { left: 1880, top: 860, width: 32, height: 32 }), node('div', 'hud-button', { left: 1880, top: 0, width: 0, height: 0 })] : [];
  const doc = {
    body,
    createElement: (t) => node(t),
    getElementById: (id) => all(body).find((n) => n.id === id) || null,
    querySelectorAll: (sel) => (sel === '.Module.menubuttons .hud-button' ? buttons : []),
  };
  return { doc, chat: ProLeakHudChat.create(doc, { after: () => {} }, send) };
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

test('while the chat is hidden, the damage tracker and wave guide buttons hide in place, and the switch sits on the gear', () => {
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
  const chat = ProLeakHudChat.create(doc, { after: () => {} });
  chat.set(true, false);
  const button = doc.getElementById('proleak-chat-switch');
  assert.strictEqual(button.style.top, '780px');
  button.listeners.mousedown({ stopPropagation() {} });
  assert.deepStrictEqual(buttons.map((b) => b.style.visibility), ['hidden', 'hidden', undefined]);
  // The gear stays where it is; the switch comes down onto it, as far apart as the buttons stand.
  assert.deepStrictEqual(buttons.map((b) => b.style.display), [undefined, undefined, undefined]);
  assert.strictEqual(button.style.top, '860px');
  button.listeners.mousedown({ stopPropagation() {} });
  assert.deepStrictEqual(buttons.map((b) => b.style.visibility), ['', '', undefined]);
  assert.strictEqual(button.style.top, '780px');
  button.listeners.mousedown({ stopPropagation() {} });
  // Leaving the watched game brings them back.
  chat.set(false, false);
  assert.deepStrictEqual(buttons.map((b) => b.style.visibility), ['', '', undefined]);
});

test('the overview hides the chat until the switch is used once; from then on it stays as left', () => {
  const sent = [];
  const { doc, chat } = page(false, (m) => sent.push(m));
  chat.set(true, false);
  assert.doesNotMatch(doc.body.className, /proleak-chat-muted/);
  chat.set(true, true);
  assert.match(doc.body.className, /proleak-chat-muted/);
  chat.set(true, false);
  assert.doesNotMatch(doc.body.className, /proleak-chat-muted/);
  chat.set(true, true);
  doc.getElementById('proleak-chat-switch').listeners.mousedown({ stopPropagation() {} });
  assert.doesNotMatch(doc.body.className, /proleak-chat-muted/);
  chat.set(true, false);
  chat.set(true, true);
  assert.doesNotMatch(doc.body.className, /proleak-chat-muted/);
  // The game hears whether the chat is hidden, each time that changes.
  assert.deepStrictEqual(sent.map((m) => m.muted), [true, false, true, false]);
  assert.deepStrictEqual(sent[0], { op: 'chat.muted', id: 'core/chat', muted: true });
});

test('with the menu buttons at the top of the screen, the switch goes under the lowest one', () => {
  const at = (top) => ({ left: 1880, top: top, width: 32, height: 32 });
  const { doc, chat } = page(false);
  const buttons = [node('div', 'hud-button', at(20)), node('div', 'hud-button', at(60))];
  doc.querySelectorAll = (sel) => (sel === '.Module.menubuttons .hud-button' ? buttons : []);
  chat.set(true, false);
  assert.strictEqual(doc.getElementById('proleak-chat-switch').style.top, '100px');
});

test('hiding the chat empties it; showing it again leaves it as it is', () => {
  let cleared = 0;
  const { doc } = page(false);
  const chat = ProLeakHudChat.create(doc, { after: () => {} }, () => {}, () => { cleared++; });
  chat.set(true, true);
  assert.strictEqual(cleared, 1);
  doc.getElementById('proleak-chat-switch').listeners.mousedown({ stopPropagation() {} });
  assert.strictEqual(cleared, 1);
  doc.getElementById('proleak-chat-switch').listeners.mousedown({ stopPropagation() {} });
  assert.strictEqual(cleared, 2);
});

test('the switch is named for what it does: Hide interface, then Show interface', () => {
  const { doc, chat } = page(false);
  chat.set(true);
  const button = doc.getElementById('proleak-chat-switch');
  assert.strictEqual(button.attrs.title, 'Hide interface');
  button.listeners.mousedown({ stopPropagation() {} });
  assert.strictEqual(button.attrs.title, 'Show interface');
});

test('a replay starts with the interface as its setting says, whatever the overview, until the switch is used', () => {
  const { doc, chat } = page(false);
  chat.start(false);
  chat.set(true, true);
  assert.doesNotMatch(doc.body.className, /proleak-chat-muted/);
  chat.start(true);
  chat.set(true, false);
  assert.match(doc.body.className, /proleak-chat-muted/);
  doc.getElementById('proleak-chat-switch').listeners.mousedown({ stopPropagation() {} });
  assert.doesNotMatch(doc.body.className, /proleak-chat-muted/);
  chat.start(true);
  assert.match(doc.body.className, /proleak-chat-muted/);
});
