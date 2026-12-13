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

// The game's Objectives panel: its bindings, the engine it hears and calls through, and the view
// the panel draws (its state holds the list shown).
function objectivesGame() {
  const handlers = {};
  const called = [];
  const timers = [];
  const panel = { state: { objectives: [] } };
  const win = {
    bindings: { refreshObjectives: (list) => { panel.state = { objectives: list }; } },
    engine: {
      on: (name, fn) => { (handlers[name] = handlers[name] || []).push(fn); },
      call: (...args) => { called.push(args); return 'game'; },
    },
    setTimeout: (fn) => { timers.push(fn); },
  };
  // The game's own handler comes first, as the game registers it at load.
  win.engine.on('refreshObjectives', (list) => win.bindings.refreshObjectives(list));
  const trigger = (name, ...args) => (handlers[name] || []).forEach((fn) => fn(...args));
  const flush = () => { while (timers.length) { timers.shift()(); } };
  return { win, panel, called, trigger, flush };
}

test('objectives follow the game\'s own, as lines and buttons in the panel\'s own looks', () => {
  const g = objectivesGame();
  const t = hud(g.win);
  g.trigger('refreshObjectives', [{ key: 0, name: 'Score hint', current: 0, total: -1, actionString: '' }]);
  t.h.objectives({ id: 'a.b/objectives', items: [{ key: '0', text: 'Best: <3>' }, { key: '1', text: 'Reset wave', button: true }] });
  const shown = g.panel.state.objectives;
  assert.deepStrictEqual(shown.map((o) => [o.name, o.total]), [['Score hint', -1], ['Best: &lt;3&gt;', -1], ['Reset wave', -2]]);
  assert.strictEqual(shown[2].actionString, 'proleak:["a.b/objectives","1"]');
  // The game sends its list again: the plugin's items follow it.
  g.trigger('refreshObjectives', [{ key: 0, name: 'New hint', current: 0, total: -1, actionString: '' }]);
  assert.deepStrictEqual(g.panel.state.objectives.map((o) => o.name), ['New hint', 'Best: &lt;3&gt;', 'Reset wave']);
  t.h.objectives({ id: 'a.b/objectives', items: [] });
  assert.deepStrictEqual(g.panel.state.objectives.map((o) => o.name), ['New hint']);
});

test('a plugin\'s objective button goes to the plugin and stays; the game\'s go to the game', () => {
  const g = objectivesGame();
  const t = hud(g.win);
  t.h.objectives({ id: 'a.b/objectives', items: [{ key: '1', text: 'Reset wave', button: true }] });
  const button = g.panel.state.objectives[0];
  assert.strictEqual(g.win.engine.call('OnClickObjectivesButton', button.actionString), undefined);
  assert.deepStrictEqual(t.sent, [{ op: 'hud.click', id: 'a.b/objectives', key: '1' }]);
  assert.deepStrictEqual(g.called, []);
  // The panel takes its buttons away on a click (Objectives.removeButton); the plugin's comes back.
  g.panel.state = { objectives: [] };
  g.flush();
  assert.deepStrictEqual(g.panel.state.objectives.map((o) => o.name), ['Reset wave']);
  assert.strictEqual(g.win.engine.call('OnClickObjectivesButton', 'skip'), 'game');
  assert.strictEqual(g.win.engine.call('OnTryShowPostGameStats'), 'game');
  assert.deepStrictEqual(g.called, [['OnClickObjectivesButton', 'skip'], ['OnTryShowPostGameStats']]);
  // A button left over from a plugin that took its items away does nothing.
  t.h.objectives({ id: 'a.b/objectives', items: [] });
  g.win.engine.call('OnClickObjectivesButton', button.actionString);
  assert.strictEqual(t.sent.length, 1);
});

test('the panel drawn without the plugin\'s objectives gets them; leaving the game takes them away', () => {
  const g = objectivesGame();
  const t = hud(g.win);
  t.h.objectives({ id: 'a.b/objectives', items: [{ key: '0', text: 'Best: 3' }] });
  const follow = t.followed.find((f) => f.names.indexOf('Objectives') >= 0);
  assert.ok(follow);
  const fresh = { state: { objectives: [] } };
  follow.fn(fresh);
  assert.deepStrictEqual(g.panel.state.objectives.map((o) => o.name), ['Best: 3']);
  t.h.left();
  assert.deepStrictEqual(g.panel.state.objectives, []);
});

// The game's Ready button (ReadyButton): its bindings set the view's state, and a press calls the game.
function readyGame() {
  const called = [];
  const timers = [];
  const view = { state: { enabled: false, active: false, text: '', totalPlayers: 0 } };
  const set = (s) => { view.state = Object.assign({}, view.state, s); };
  const win = {
    bindings: {
      showReadyButton: (text) => set({ enabled: true, active: false, text }),
      hideReadyButton: () => set({ enabled: false, active: false }),
      updateReadyPlayers: (m) => set({ active: m.active, readyPlayers: m.readyPlayers, totalPlayers: m.totalPlayers }),
    },
    engine: { on: () => {}, call: (...args) => { called.push(args); return 'game'; } },
    setTimeout: (fn) => { timers.push(fn); },
  };
  // The button's own press, as its onMouseDown does it.
  const press = () => {
    const name = view.state.active ? 'OnReadyCancel' : 'OnReady';
    set({ active: !view.state.active });
    return win.engine.call(name);
  };
  const flush = () => { while (timers.length) { timers.shift()(); } };
  return { win, view, called, press, flush, set };
}

test('a plugin\'s Ready button is the game\'s, and a press goes to the plugin, never to the game', () => {
  const g = readyGame();
  const t = hud(g.win);
  t.h.ready({ id: 'a.b/ready', text: 'Start <the> wave' });
  assert.deepStrictEqual([g.view.state.enabled, g.view.state.text, g.view.state.totalPlayers], [true, 'Start &lt;the&gt; wave', 1]);
  assert.strictEqual(g.press(), undefined);
  assert.deepStrictEqual(t.sent, [{ op: 'hud.click', id: 'a.b/ready', key: 'ready' }]);
  assert.deepStrictEqual(g.called, []);
  // It stands up again for the next press.
  g.flush();
  assert.deepStrictEqual([g.view.state.enabled, g.view.state.active], [true, false]);
  g.press();
  assert.strictEqual(t.sent.length, 2);
});

test('the game taking a plugin\'s Ready button away brings it back; a plugin taking it away gives it to the game', () => {
  const g = readyGame();
  const t = hud(g.win);
  t.h.ready({ id: 'a.b/ready', text: 'Go' });
  const follow = t.followed.find((f) => f.names.indexOf('ReadyButton') >= 0);
  assert.ok(follow);
  g.win.bindings.hideReadyButton();
  follow.fn(g.view);
  g.flush();
  assert.strictEqual(g.view.state.enabled, true);
  t.h.ready({ id: 'a.b/ready', text: null });
  assert.strictEqual(g.view.state.enabled, false);
  follow.fn(g.view);
  g.flush();
  assert.strictEqual(g.view.state.enabled, false);
  assert.strictEqual(g.press(), 'game');
  assert.deepStrictEqual(g.called, [['OnReady']]);
  assert.deepStrictEqual(t.sent, []);
});

test('leaving the game takes a plugin\'s Ready button away', () => {
  const g = readyGame();
  const t = hud(g.win);
  t.h.ready({ id: 'a.b/ready', text: 'Go' });
  t.h.left();
  assert.strictEqual(g.view.state.enabled, false);
  assert.strictEqual(g.press(), 'game');
});

test('the game\'s debug links stand in a row under the top bar, the plugins\' buttons under them', () => {
  const t = hud();
  // The game's row, as its debug mode draws it: left of the top bar.
  const row = t.masthead.appendChild(node('div'));
  row.style.left = '-90px';
  row.rect = { left: 0, top: 0, bottom: 30, width: 300, height: 30 };
  for (const label of ['Start', 'Clear', 'Lock']) {
    const link = row.appendChild(node('span'));
    link.className = 'debug-link ';
    link.textContent = label;
  }
  t.redraw();
  assert.strictEqual(row.style.left, '50%');
  assert.strictEqual(row.style.top, '100%');
  assert.strictEqual(row.children[0].style.display, 'inline-block');
  t.h.buttons({ id: 'a.b/buttons', buttons: [{ key: 'start', label: 'Start wave' }] });
  assert.strictEqual(t.doc.getElementById('proleak-hud-buttons').style.marginTop, '34px');
  // Debug mode off: the game takes its row away, and the buttons go up under the top bar.
  t.masthead.removeChild(row);
  t.redraw();
  assert.strictEqual(t.doc.getElementById('proleak-hud-buttons').style.marginTop, '2px');
});
