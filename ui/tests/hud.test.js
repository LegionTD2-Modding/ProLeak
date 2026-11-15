'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakHud = require('../hud.js');

function node(tag, id) {
  return {
    tagName: tag.toUpperCase(), id: id || '', className: '', style: {}, children: [], parentNode: null, textContent: '', listeners: {},
    appendChild(c) { if (c.parentNode) { c.parentNode.removeChild(c); } c.parentNode = this; this.children.push(c); return c; },
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
    addEventListener(name, fn) { this.listeners[name] = fn; },
    getBoundingClientRect() { return this.rect || { left: 0, top: 0, bottom: 0, width: 0 }; },
    querySelector(sel) { return sel === '.progress-container' ? this.children.find((c) => c.className === 'progress-container') || null : null; },
  };
}

const all = (n) => [n].concat(...n.children.map(all));

// The game's top bar: the masthead, each king's bar beside its glow cover.
function page() {
  const body = node('body');
  const head = node('head');
  const masthead = body.appendChild(node('div', 'Masthead'));
  for (const [cover, left] of [['LeftKingGlowCover', 100], ['RightKingGlowCover', 600]]) {
    const holder = masthead.appendChild(node('div'));
    holder.appendChild(node('div', cover));
    const bar = holder.appendChild(node('div'));
    bar.className = 'progress-container';
    bar.rect = { left, top: 10, bottom: 30, width: 200 };
  }
  const doc = {
    body, head,
    createElement: (tag) => node(tag),
    getElementById: (id) => all(body).concat(all(head)).find((n) => n.id === id) || null,
  };
  return { doc, body, head, masthead };
}

// The game's redraws, as ProLeakRedraw runs them: each function with the views it follows.
function hud(win) {
  const p = page();
  const sent = [];
  const followed = [];
  const h = ProLeakHud.create(p.doc, win || {}, (m) => sent.push(m), { after: (names, fn) => followed.push({ names, fn }) });
  const redraw = () => followed.forEach((f) => f.fn());
  return Object.assign(p, { h, sent, followed, redraw });
}

test('a king bar sits under its king and fills from its own side', () => {
  const t = hud();
  t.h.kingBar({ id: 'a.b/kingbar/west', side: 'west', value: 0.25 });
  const outer = all(t.body).find((n) => n.style.cssText && n.style.cssText.indexOf('height: 6px') >= 0);
  assert.ok(outer);
  assert.strictEqual(outer.style.left, '100px');
  assert.strictEqual(outer.style.width, '200px');
  assert.strictEqual(outer.children[0].style.width, '25%');
  assert.ok(outer.children[0].style.cssText.indexOf('right: 0') >= 0);
  assert.ok(outer.children[0].style.backgroundImage.indexOf('lifebar_gold') >= 0);
  assert.deepStrictEqual(t.followed[0].names, ['Masthead', 'Kings', 'Wave']);
  // The game drew the kings again without it: the bar is put back with the redraw.
  outer.parentNode.removeChild(outer);
  t.redraw();
  assert.ok(outer.parentNode);
  t.h.kingBar({ id: 'a.b/kingbar/west', side: 'west', value: null });
  assert.strictEqual(outer.parentNode, null);
});

test('buttons stand in the top bar and a click goes back to its plugin', () => {
  const t = hud();
  t.h.buttons({ id: 'a.b/buttons', buttons: [{ key: 'start', label: 'Start' }] });
  const box = t.doc.getElementById('proleak-hud-buttons');
  assert.strictEqual(box.parentNode, t.masthead);
  const span = box.children[0];
  assert.strictEqual(span.className, 'debug-link');
  assert.strictEqual(span.textContent, 'Start');
  span.listeners.mousedown({});
  assert.deepStrictEqual(t.sent, [{ op: 'hud.click', id: 'a.b/buttons', key: 'start' }]);
  // The game drew its top bar again without them: the redraw puts them back.
  t.masthead.removeChild(box);
  t.redraw();
  assert.strictEqual(box.parentNode, t.masthead);
  t.h.buttons({ id: 'a.b/buttons', buttons: [] });
  assert.strictEqual(t.doc.getElementById('proleak-hud-buttons'), null);
});

test('a hidden part stays hidden while any plugin asks', () => {
  const t = hud();
  t.h.hide({ id: 'a.b/hide', parts: ['ready_button', 'nothing'] });
  t.h.hide({ id: 'c.d/hide', parts: ['ready_button', 'fighter_buttons'] });
  const rule = t.head.children[0];
  assert.ok(rule.textContent.indexOf('#ReadyButton') >= 0 && rule.textContent.indexOf('#DashboardWindow') >= 0);
  t.h.hide({ id: 'c.d/hide', parts: [] });
  assert.ok(rule.textContent.indexOf('#ReadyButton') >= 0 && rule.textContent.indexOf('#DashboardWindow') < 0);
  t.h.hide({ id: 'a.b/hide', parts: [] });
  assert.strictEqual(t.head.children.length, 0);
});

test('a screen button is drawn by the screen and a click goes back to its plugin', () => {
  const React = {
    Children: { toArray: (c) => [].concat(c || []) },
    createElement: (type, props, child) => ({ type, props: Object.assign({}, props, { children: child }) }),
    cloneElement: (el, props, children) => ({ type: el.type, props: Object.assign({}, el.props, props, { children }) }),
  };
  function WeeklyChallengeView() {}
  WeeklyChallengeView.prototype.render = function () { return React.createElement('div', {}, ['board']); };
  function EmphasizedMenuButton() {}
  const t = hud({ React, WeeklyChallengeView, EmphasizedMenuButton });
  t.h.screen({ id: 'a.b/screen/weekly_challenge', screen: 'weekly_challenge', label: 'Weekly Revenge' });
  const shown = new WeeklyChallengeView().render();
  // The game's own emphasized button, as the screen's Start Challenge, at the bottom middle.
  const holder = shown.props.children[1];
  assert.strictEqual(holder.props.className, 'mission-select');
  assert.strictEqual(holder.props.style.position, 'absolute');
  const button = holder.props.children;
  assert.strictEqual(button.type, EmphasizedMenuButton);
  assert.strictEqual(button.props.displayName, 'Weekly Revenge');
  button.props.behavior();
  assert.deepStrictEqual(t.sent, [{ op: 'hud.click', id: 'a.b/screen/weekly_challenge', key: 'screen' }]);
  // The game's button writes its displayName as HTML: a label shows as the text it is.
  t.h.screen({ id: 'a.b/screen/weekly_challenge', screen: 'weekly_challenge', label: '<img src=x onerror="go()">' });
  assert.strictEqual(new WeeklyChallengeView().render().props.children[1].props.children.props.displayName,
    '&lt;img src=x onerror=&quot;go()&quot;&gt;');
  t.h.screen({ id: 'a.b/screen/weekly_challenge', screen: 'weekly_challenge', label: null });
  assert.strictEqual(new WeeklyChallengeView().render().props.children.length, 1);
});

test('leaving the game takes the bars, the buttons and the hidden parts away, and keeps the screens\' buttons', () => {
  function WeeklyChallengeView() {}
  const React = {
    Children: { toArray: (c) => [].concat(c || []) },
    createElement: (type, props, child) => ({ type, props: Object.assign({}, props, { children: child }) }),
    cloneElement: (el, props, children) => ({ type: el.type, props: Object.assign({}, el.props, props, { children }) }),
  };
  WeeklyChallengeView.prototype.render = function () { return React.createElement('div', {}, ['board']); };
  const t = hud({ React, WeeklyChallengeView });
  t.h.kingBar({ id: 'a.b/kingbar/west', side: 'west', value: 0.5 });
  t.h.buttons({ id: 'a.b/buttons', buttons: [{ key: '0', label: 'Start' }] });
  t.h.hide({ id: 'a.b/hide', parts: ['ready_button'] });
  t.h.screen({ id: 'a.b/screen/weekly_challenge', screen: 'weekly_challenge', label: 'Go' });
  t.h.left();
  assert.strictEqual(all(t.body).filter((n) => n.style.cssText && n.style.cssText.indexOf('height: 6px') >= 0).length, 0);
  assert.strictEqual(t.doc.getElementById('proleak-hud-buttons'), null);
  assert.strictEqual(t.head.children.length, 0);
  t.redraw();
  assert.strictEqual(all(t.body).filter((n) => n.style.cssText && n.style.cssText.indexOf('height: 6px') >= 0).length, 0);
  assert.strictEqual(new WeeklyChallengeView().render().props.children.length, 2);
});
