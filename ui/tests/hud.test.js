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
    attrs: {},
    setAttribute(name, value) { this.attrs = Object.assign({}, this.attrs, { [name]: value }); },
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
  const listeners = {};
  const doc = {
    body, head, listeners,
    addEventListener: (name, fn) => { listeners[name] = fn; },
    createElement: (tag) => node(tag),
    getElementById: (id) => all(body).concat(all(head)).find((n) => n.id === id) || null,
    querySelector: (sel) => (sel === '.postgame-main .gameresult' ? all(body).find((n) => n.className === 'gameresult') || null : null),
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

const barLine = (t) => all(t.body).find((n) => n.style.cssText && n.style.cssText.indexOf('height: 6px') >= 0);

test('a king bar sits under its king and fills from its own side', () => {
  const t = hud();
  t.h.kingBar({ id: 'a.b/kingbar/west', side: 'west', value: 0.25 });
  const line = barLine(t);
  assert.ok(line);
  const outer = line.parentNode;
  assert.strictEqual(outer.style.left, '100px');
  assert.strictEqual(outer.style.width, '200px');
  assert.strictEqual(line.children[0].style.width, '25%');
  assert.ok(line.children[0].style.cssText.indexOf('right: 0') >= 0);
  assert.ok(line.children[0].style.backgroundImage.indexOf('lifebar_gold') >= 0);
  assert.deepStrictEqual(t.followed[0].names, ['Masthead', 'Kings', 'Wave']);
  // The game drew the kings again without it: the bar is put back with the redraw.
  outer.parentNode.removeChild(outer);
  t.redraw();
  assert.ok(outer.parentNode);
  t.h.kingBar({ id: 'a.b/kingbar/west', side: 'west', value: null });
  assert.strictEqual(outer.parentNode, null);
});

test('king bar hover shows tooltip', () => {
  const t = hud();
  t.h.kingBar({ id: 'a.b/kingbar/east', side: 'east', value: 0.5, tooltip: '430 / 900' });
  const outer = barLine(t).parentNode;
  assert.strictEqual(outer.className, 'simple-tooltip tab-tooltip-below');
  assert.strictEqual(outer.style.pointerEvents, 'auto');
  const tip = outer.children[1];
  assert.strictEqual(tip.className, 'tooltiptext');
  assert.strictEqual(tip.textContent, '430 / 900');
  t.h.kingBar({ id: 'a.b/kingbar/east', side: 'east', value: 0.4, tooltip: '360 / 900' });
  assert.strictEqual(outer.children.length, 2);
  assert.strictEqual(outer.children[1].textContent, '360 / 900');
});

test('tooltip None removes it', () => {
  const t = hud();
  t.h.kingBar({ id: 'a.b/kingbar/east', side: 'east', value: 0.5, tooltip: '430 / 900' });
  t.h.kingBar({ id: 'a.b/kingbar/east', side: 'east', value: 0.5, tooltip: null });
  const outer = barLine(t).parentNode;
  assert.strictEqual(outer.children.length, 1);
  assert.strictEqual(outer.className, '');
  assert.strictEqual(outer.style.pointerEvents, 'none');
});

// The game shows a king's tooltip while the mouse is anywhere in the king's part of the top bar.
test('a king bar and the pixels around it stand outside the king\'s part', () => {
  const t = hud();
  t.h.kingBar({ id: 'a.b/kingbar/west', side: 'west', value: 0.5, tooltip: '430 / 900' });
  const line = barLine(t);
  const outer = line.parentNode;
  assert.strictEqual(outer.parentNode, t.masthead);
  // The bar is at 26 to 32, and the mouse is on it from 21 to 37.
  assert.deepStrictEqual([outer.style.top, outer.style.height, line.style.top], ['21px', '16px', '5px']);
  // A second plugin's bar follows without a gap or an overlap.
  t.h.kingBar({ id: 'c.d/kingbar/west', side: 'west', value: 0.5, tooltip: '1 / 2' });
  assert.deepStrictEqual([outer.style.top, outer.style.height], ['21px', '12px']);
  const second = t.masthead.children[t.masthead.children.length - 1];
  assert.deepStrictEqual([second.style.top, second.style.height], ['33px', '11px']);
});

test('a hidden king leaves the top bar with its plugin bar until the game is left', () => {
  const t = hud();
  const king = (cover) => t.doc.getElementById(cover).parentNode;
  t.h.hide({ id: 'a.b/hide', parts: ['east_king'] });
  assert.strictEqual(king('RightKingGlowCover').style.display, 'none');
  assert.ok(!king('LeftKingGlowCover').style.display);
  // The game draws the king again.
  king('RightKingGlowCover').style.display = '';
  t.redraw();
  assert.strictEqual(king('RightKingGlowCover').style.display, 'none');
  t.h.left();
  assert.strictEqual(king('RightKingGlowCover').style.display, '');
});

// The game's end screen: its result block with the title and the subtitle.
function endScreen(t) {
  const main = t.body.appendChild(node('div'));
  main.className = 'postgame-main';
  const result = main.appendChild(node('div'));
  result.className = 'gameresult';
  return result;
}

test('End_LineShown', () => {
  const t = hud();
  t.h.endLine({ id: 'b.p/endline', text: 'Second' });
  t.h.endLine({ id: 'a.p/endline', text: '12:34 held' });
  // The game left: the end screen comes after, and draws with the lines.
  t.h.left();
  const result = endScreen(t);
  t.followed.find((f) => f.names[0] === 'PostGameOverview').fn();
  const shown = t.doc.getElementById('proleak-end-line');
  assert.strictEqual(shown.parentNode, result);
  assert.strictEqual(shown.className, 'subtitle');
  assert.deepStrictEqual(shown.children.map((c) => c.textContent), ['12:34 held', 'Second']);
  t.h.endLine({ id: 'b.p/endline', text: null });
  assert.deepStrictEqual(shown.children.map((c) => c.textContent), ['12:34 held']);
  // The next game loads: the line goes.
  t.h.view('launcher');
  assert.ok(t.doc.getElementById('proleak-end-line'));
  t.h.view('loading');
  assert.strictEqual(t.doc.getElementById('proleak-end-line'), null);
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
  // The game's debug links stay hidden by the same rule.
  assert.ok(rule.textContent.indexOf('#ReadyButton') < 0 && rule.textContent.indexOf('.debug-link') >= 0);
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
  assert.ok(t.head.children.every((n) => n.textContent.indexOf('#ReadyButton') < 0));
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

test('the game\'s debug links stay hidden and the plugins\' buttons stand under the top bar', () => {
  const t = hud();
  // The game's row, as its debug mode draws it: in the Wave view's root, left of the top bar.
  const wave = t.masthead.appendChild(node('div'));
  wave.appendChild(node('div')).className = 'Wave';
  const row = wave.appendChild(node('div'));
  row.rect = { left: 0, top: 0, bottom: 30, width: 300, height: 30 };
  for (const label of ['Start', 'Clear', 'Lock']) {
    const link = row.appendChild(node('span'));
    link.className = 'debug-link ';
    link.textContent = label;
  }
  t.redraw();
  assert.strictEqual(row.style.display, 'none');
  assert.ok(all(t.head).some((n) => n.tagName === 'STYLE' && n.textContent.indexOf('#Masthead .debug-link { display: none') >= 0));
  t.h.buttons({ id: 'a.b/buttons', buttons: [{ key: 'start', label: 'Start wave' }] });
  assert.strictEqual(t.doc.getElementById('proleak-hud-buttons').style.marginTop, '2px');
  assert.ok(!all(t.head).concat(all(t.body)).some((n) => n.tagName === 'STYLE' && n.textContent.indexOf('#ReadyButton') >= 0));
});

// A game in debug mode: the top bar ends at 200, the Wave view (the pause button at its foot) from
// 20 to 120, the game's debug links in its root.
function sandbox() {
  const calls = [];
  const t = hud({ engine: { call: (...a) => calls.push(a) } });
  t.h.debug({ on: true, locked: false, rate: 1, rates: [] });
  t.masthead.rect = { left: 0, top: 0, bottom: 200, width: 800 };
  const root = t.masthead.appendChild(node('div'));
  const waves = root.appendChild(node('div'));
  waves.className = 'Wave';
  waves.rect = { left: 300, top: 20, bottom: 120, width: 164 };
  const row = root.appendChild(node('div'));
  for (const label of ['Start', 'Clear', 'Lock', '+', '-', '?']) {
    const link = row.appendChild(node('span'));
    link.className = 'debug-link ';
    link.textContent = label;
  }
  t.doc.querySelector = (sel) => (sel === '#Masthead .Wave' ? waves : null);
  return Object.assign(t, { calls, root, waves, row });
}

const RATES = [0.5, 1, 2, 4, 8, 15];
const byClass = (n, cls) => all(n).filter((c) => (' ' + c.className + ' ').indexOf(' ' + cls + ' ') >= 0);

test('in debug mode five buttons stand in place of the pause button, outside the game\'s Wave view', () => {
  const t = sandbox();
  t.redraw();
  assert.strictEqual(t.row.style.display, 'none');
  const bar = t.doc.getElementById('proleak-sandbox-buttons');
  // In the top bar, not in the Wave view whose hover opens the wave's tooltip, on the pause button's line.
  assert.strictEqual(bar.parentNode, t.masthead);
  // The game has not drawn its pause button: where it stands at the smallest UI scale.
  assert.strictEqual(bar.style.top, (120 + 3 - 19) + 'px');
  assert.deepStrictEqual(bar.children.map((b) => b.className), ['proleak-sandbox-button proleak-sandbox-start',
    'proleak-sandbox-button proleak-sandbox-clear', 'proleak-sandbox-button proleak-sandbox-pause',
    'proleak-sandbox-button proleak-sandbox-unlock', 'proleak-sandbox-button proleak-sandbox-help']);
  // Start, Clear, Lock and Help go through ProLeak (no line in the chat), Pause is the game's own.
  const stopped = [];
  for (const i of [0, 1, 2, 3, 4]) { bar.children[i].listeners.mousedown({ stopPropagation: () => stopped.push(i) }); }
  assert.deepStrictEqual(t.sent.filter((m) => m.op === 'waves.cheat'), [{ op: 'waves.cheat', id: 'core/waves', command: 'start' },
    { op: 'waves.cheat', id: 'core/waves', command: 'clear' }, { op: 'waves.cheat', id: 'core/waves', lock: true },
    { op: 'waves.cheat', id: 'core/waves', command: 'help' }]);
  assert.deepStrictEqual(t.calls, [['OnTogglePauseGame']]);
  assert.deepStrictEqual(stopped, [0, 1, 2, 3, 4]);
  // Lock and Pause show toggled while the wave is locked or the game paused (speed 0).
  t.h.debug({ on: true, locked: true, rate: 0, rates: RATES });
  assert.strictEqual(bar.children[2].className, 'proleak-sandbox-button proleak-sandbox-pause-on');
  assert.strictEqual(bar.children[3].className, 'proleak-sandbox-button proleak-sandbox-lock');
  t.h.debug({ on: true, locked: false, rate: 1, rates: RATES });
  assert.strictEqual(bar.children[2].className, 'proleak-sandbox-button proleak-sandbox-pause');
  assert.strictEqual(bar.children[3].className, 'proleak-sandbox-button proleak-sandbox-unlock');
  // The game drew its top bar again without them: they are put back.
  t.masthead.removeChild(bar);
  t.redraw();
  assert.strictEqual(t.doc.getElementById('proleak-sandbox-buttons').parentNode, t.masthead);
  // The Ready button stays shown.
  assert.ok(!all(t.head).concat(all(t.body)).some((n) => n.tagName === 'STYLE' && n.textContent.indexOf('#ReadyButton') >= 0));
  // Debug mode off: the tiles go, and the game's links stay hidden.
  t.h.debug({ on: false, locked: false, rate: 1, rates: RATES });
  assert.strictEqual(t.doc.getElementById('proleak-sandbox-buttons'), null);
  t.redraw();
  assert.strictEqual(t.row.style.display, 'none');
});

test('in debug mode the buttons stand on the game\'s pause button, at its size, which grows with the UI scale', () => {
  const t = sandbox();
  const pause = t.waves.appendChild(node('img'));
  pause.className = 'pause';
  pause.rect = { left: 362, top: 88, bottom: 126, width: 40, height: 38 };
  t.waves.querySelector = (sel) => (sel === 'img.pause' ? pause : null);
  t.redraw();
  const bar = t.doc.getElementById('proleak-sandbox-buttons');
  assert.strictEqual(bar.style.top, '88px');
  assert.strictEqual(bar.style.height, '38px');
  for (const tile of bar.children) {
    assert.deepStrictEqual([tile.style.width, tile.style.height, tile.style.backgroundSize, tile.style.marginLeft], ['40px', '38px', '40px 38px', '6px']);
  }
  // The game's pause button keeps its place, unseen, for the buttons to stand on.
  assert.ok(all(t.head).concat(all(t.body)).some((n) => n.tagName === 'STYLE' && n.textContent.indexOf('img.pause { visibility: hidden') >= 0));
});

// The first game would draw the tiles as they load: every tile loads out of sight as the page opens.
test('every debug tile, hover looks included, loads out of sight as the page opens, once', () => {
  const t = hud();
  const box = t.doc.getElementById('proleak-sandbox-tiles');
  assert.strictEqual(box.parentNode, t.body);
  const loaded = box.children.map((i) => i.attrs.src);
  assert.strictEqual(loaded.length, 14);
  // Each tile the style sheet draws is among them.
  const css = require('fs').readFileSync(require('path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const drawn = (css.match(/debug\/sandbox-[a-z-]+\.png/g) || []).map((u) => 'proleak/' + u);
  assert.strictEqual(new Set(drawn).size, 14);
  assert.deepStrictEqual([...new Set(drawn)].sort(), loaded.slice().sort());
  // A second HUD on the same page loads none again.
  ProLeakHud.create(t.doc, {}, () => {}, null);
  assert.strictEqual(t.body.children.filter((n) => n.id === 'proleak-sandbox-tiles').length, 1);
});

test('in debug mode the buttons stand by the pause button before the game draws its debug links', () => {
  const t = sandbox();
  t.root.removeChild(t.row);
  t.redraw();
  assert.strictEqual(t.doc.getElementById('proleak-sandbox-buttons').parentNode, t.masthead);
});

test('in debug mode the Ready button stands under the speed slider', () => {
  const t = sandbox();
  const ready = t.body.appendChild(node('div', 'ReadyButton'));
  // The game puts it at 130, its own margin aside.
  ready.getBoundingClientRect = () => ({ left: 0, top: 130 + (parseFloat(ready.style.marginTop) || 0), bottom: 170, width: 125 });
  t.h.debug({ on: true, locked: false, rate: 1, rates: RATES });
  const speed = t.doc.getElementById('proleak-sandbox-speed');
  speed.rect = { left: 300, top: 120, bottom: 150, width: 164 };
  t.redraw();
  assert.strictEqual(ready.style.marginTop, '22px');
  // Drawn again, it keeps its place.
  t.redraw();
  assert.strictEqual(ready.style.marginTop, '22px');
  // With debug mode off it goes back where the game puts it.
  t.h.debug({ on: false, locked: false, rate: 1, rates: RATES });
  assert.strictEqual(ready.style.marginTop, '');
});

test('the game\'s log says what debug mode ProLeak told and whether the debug tiles stand', () => {
  const logged = [];
  const t = hud({ engine: { call: () => {} }, console: { log: (line) => logged.push(line) } });
  t.h.debug({ on: false, locked: false, rate: 0, rates: [] });
  t.h.debug({ on: true, locked: false, rate: 1, rates: [] });
  t.h.debug({ on: true, locked: true, rate: 1, rates: [] });
  t.h.debug({ on: false, locked: false, rate: 1, rates: [] });
  assert.deepStrictEqual(logged, ['ProLeak debug mode: off', 'ProLeak debug mode: on', 'ProLeak debug tiles: no top bar wave view',
    'ProLeak debug mode: on, wave locked', 'ProLeak debug mode: off', 'ProLeak debug tiles: hidden']);
});

test('a style keeps the game\'s debug links hidden, and the pause button while debug mode is on, however the game draws them', () => {
  const t = sandbox();
  const links = () => all(t.head).some((n) => n.tagName === 'STYLE' && n.textContent.indexOf('.debug-link') >= 0);
  const pause = () => all(t.head).some((n) => n.tagName === 'STYLE' && n.textContent.indexOf('img.pause') >= 0);
  assert.ok(links() && pause());
  t.h.debug({ on: false, locked: false, rate: 1, rates: RATES });
  assert.ok(links() && !pause());
  t.h.debug({ on: true, locked: false, rate: 1, rates: RATES });
  assert.ok(links() && pause());
});

// The game turns its own debug mode on in any custom game with one player, whatever the server
// allows: the tiles follow ProLeak's debug mode, and the links never show.
test('with debug mode off the game\'s links stay hidden and no tiles stand by the pause button', () => {
  const t = sandbox();
  t.h.debug({ on: false, locked: false, rate: 1, rates: RATES });
  t.redraw();
  assert.strictEqual(t.row.style.display, 'none');
  assert.strictEqual(t.doc.getElementById('proleak-sandbox-buttons'), null);
  assert.strictEqual(t.doc.getElementById('proleak-sandbox-speed'), null);
});

// The debug_controls setting off: the game played keeps its own debug links, and none of
// ProLeak's tiles, slider or styles show.
test('with ProLeak\'s debug controls off the game keeps its own debug links', () => {
  const t = sandbox();
  t.h.debug({ on: false, locked: false, rate: 1, rates: RATES, controls: false });
  t.redraw();
  assert.strictEqual(t.row.style.display, '');
  assert.strictEqual(t.doc.getElementById('proleak-sandbox-buttons'), null);
  assert.strictEqual(t.doc.getElementById('proleak-sandbox-speed'), null);
  assert.ok(!all(t.head).some((n) => n.tagName === 'STYLE' && (n.textContent.indexOf('.debug-link') >= 0 || n.textContent.indexOf('img.pause') >= 0)));
  // Turned on again, the links hide and the tiles come back.
  t.h.debug({ on: true, locked: false, rate: 1, rates: RATES, controls: true });
  t.redraw();
  assert.strictEqual(t.row.style.display, 'none');
  assert.notStrictEqual(t.doc.getElementById('proleak-sandbox-buttons'), null);
});

test('in debug mode the speed slider stands under the pause button, its knob on the game\'s speed', () => {
  const t = sandbox();
  t.redraw();
  // No speeds known yet: no slider.
  assert.strictEqual(t.doc.getElementById('proleak-sandbox-speed'), null);
  // The battle's 1.3 reads as 1.
  t.h.debug({ on: true, locked: false, rate: 1.3, rates: RATES });
  const speed = t.doc.getElementById('proleak-sandbox-speed');
  assert.strictEqual(speed.parentNode, t.masthead);
  assert.strictEqual(speed.style.top, '120px');
  assert.deepStrictEqual(byClass(speed, 'proleak-speed-label').map((l) => l.textContent), ['\u00BD', '1', '2', '4', '8', '15']);
  const knob = () => byClass(t.doc.getElementById('proleak-sandbox-speed'), 'proleak-speed-knob')[0];
  assert.strictEqual(parseFloat(knob().style.left), 1 / 5 * 100);
  // Paused (0): the knob stays.
  t.h.debug({ on: true, locked: false, rate: 0, rates: RATES });
  assert.strictEqual(parseFloat(knob().style.left), 1 / 5 * 100);
  // A drag from 1 to 4 asks for 4 once let go.
  const track = byClass(speed, 'proleak-speed-track')[0];
  track.rect = { left: 100, top: 130, bottom: 134, width: 500 };
  track.listeners.mousedown({ clientX: 200, stopPropagation() {} });
  t.doc.listeners.mousemove({ clientX: 400 });
  assert.strictEqual(parseFloat(knob().style.left), 3 / 5 * 100);
  assert.deepStrictEqual(t.sent, []);
  t.doc.listeners.mouseup({});
  assert.deepStrictEqual(t.sent, [{ op: 'waves.cheat', id: 'core/waves', rate: 4 }]);
  // The game goes at 4: the knob is drawn there.
  t.h.debug({ on: true, locked: false, rate: 4, rates: RATES });
  assert.strictEqual(parseFloat(knob().style.left), 3 / 5 * 100);
  // Let go on the speed the game already has: nothing is asked.
  const again = byClass(t.doc.getElementById('proleak-sandbox-speed'), 'proleak-speed-track')[0];
  again.rect = track.rect;
  again.listeners.mousedown({ clientX: 400, stopPropagation() {} });
  t.doc.listeners.mouseup({});
  assert.strictEqual(t.sent.length, 1);
  // The plugins' buttons go under the slider.
  t.doc.getElementById('proleak-sandbox-speed').rect = { left: 0, top: 120, bottom: 230, width: 200 };
  t.h.buttons({ id: 'a.b/buttons', buttons: [{ key: 'go', label: 'Go' }] });
  assert.strictEqual(t.doc.getElementById('proleak-hud-buttons').style.marginTop, '32px');
  // Leaving the game takes the slider away.
  t.h.left();
  assert.strictEqual(t.doc.getElementById('proleak-sandbox-speed'), null);
  assert.strictEqual(t.doc.getElementById('proleak-sandbox-buttons'), null);
});

// The build bar's buttons, as the game draws them: an Action item holding its icon.
function action(t, image, under) {
  const li = (under || t.body).appendChild(node('li'));
  li.className = 'Action';
  const img = li.appendChild(node('img'));
  img.className = 'big icon';
  img.src = 'hud/img/' + image;
  return li;
}

function cooling(t) {
  t.doc.getElementsByClassName = (name) => all(t.body).filter((n) => (' ' + n.className + ' ').indexOf(' ' + name + ' ') >= 0);
  t.doc.getElementById = (id) => all(t.body).find((n) => n.id === id) || null;
}

function clocked() {
  const win = { now: 0, ticks: [], performance: { now: () => win.now } };
  win.setInterval = (fn) => { win.ticks.push(fn); return win.ticks.length; };
  win.clearInterval = (id) => { win.ticks[id - 1] = null; };
  win.tick = (ms) => { win.now += ms; win.ticks.forEach((fn) => fn && fn()); };
  return win;
}

const told = (lines, rate) => ({ id: 'core/cooldowns', data: JSON.stringify({ lines, rate: rate === undefined ? 1 : rate }) });
const overlay = (li) => li.children.find((c) => c.className === 'proleak-cooldown') || null;

// What a canvas was last asked to draw: its last arc, as the share of the circle.
function ringing(t) {
  const create = t.doc.createElement;
  t.doc.createElement = (tag) => {
    const n = create(tag);
    if (tag === 'canvas') {
      const ctx = {
        clearRect() {}, beginPath() {}, fill() {}, stroke() { n.lineWidth = ctx.lineWidth; },
        arc(x, y, r, from, to) { n.arc = { x, y, r, from, to }; n.share = (to - from) / (2 * Math.PI); },
      };
      n.getContext = () => ctx;
    }
    return n;
  };
}

test('a cooling button is grayed with the seconds left in a ring that loses its arc', () => {
  const win = clocked();
  const t = hud(win);
  cooling(t);
  const bar = t.body.appendChild(node('div', 'DashboardWindow'));
  ringing(t);
  const warrior = action(t, 'Icons/BoneWarrior.png', bar);
  const other = action(t, 'Icons/Proton.png', bar);
  t.h.cooldowns(told([{ line: 'bone_warrior_unit_id', icons: ['Icons/BoneWarrior.png', 'Icons/BoneCrusher.png'], left: 7500, length: 10000, upgrade: true }]));
  const shown = overlay(warrior);
  assert.ok(shown);
  assert.strictEqual(shown.children[0].share.toFixed(2), '0.75');
  assert.strictEqual(warrior.className, 'Action proleak-cooling');
  assert.strictEqual(other.className, 'Action');
  assert.strictEqual(shown.children[1].textContent, '8');
  assert.strictEqual(overlay(other), null);
  win.tick(2600);
  assert.strictEqual(overlay(warrior).children[1].textContent, '5');
  assert.strictEqual(overlay(warrior).children[0].share.toFixed(2), '0.49');
});

test('the ring is a canvas of the size it shows at, whole and centered on the icon', () => {
  const win = clocked();
  const t = hud(win);
  cooling(t);
  const bar = t.body.appendChild(node('div', 'DashboardWindow'));
  ringing(t);
  const warrior = action(t, 'Icons/BoneWarrior.png', bar);
  const img = warrior.children[0];
  Object.assign(img, { offsetLeft: 2, offsetTop: 3, offsetWidth: 60, offsetHeight: 60 });
  t.h.cooldowns(told([{ line: 'bone_warrior_unit_id', icons: ['Icons/BoneWarrior.png'], left: 10000, length: 10000, upgrade: true }]));
  const ring = overlay(warrior).children[0];
  assert.strictEqual(ring.width, 48);
  assert.strictEqual(ring.height, 48);
  assert.deepStrictEqual([ring.style.width, ring.style.height, ring.style.left, ring.style.top], ['48px', '48px', '6px', '6px']);
  // Whole inside the canvas, around its middle, ending at the top.
  assert.deepStrictEqual([ring.arc.x, ring.arc.y], [24, 24]);
  assert.ok(ring.arc.r + ring.lineWidth / 2 <= 24);
  assert.strictEqual(ring.arc.to, 1.5 * Math.PI);
  // A change of the HUD's size resizes it.
  Object.assign(img, { offsetWidth: 90, offsetHeight: 90 });
  win.tick(100);
  assert.strictEqual(ring.width, 72);
  assert.strictEqual(ring.arc.x, 36);
});

test('the ring and the gray go at zero', () => {
  const win = clocked();
  const t = hud(win);
  cooling(t);
  const bar = t.body.appendChild(node('div', 'DashboardWindow'));
  const warrior = action(t, 'Icons/BoneWarrior.png', bar);
  t.h.cooldowns(told([{ line: 'bone_warrior_unit_id', icons: ['Icons/BoneWarrior.png'], left: 1000, length: 10000, upgrade: true }]));
  win.tick(1000);
  assert.strictEqual(overlay(warrior), null);
  assert.strictEqual(warrior.className, 'Action');
  assert.ok(win.ticks.every((fn) => fn === null));
});

test('a paused cooldown stands still and an upgrade button cools only when upgrades wait', () => {
  const win = clocked();
  const t = hud(win);
  cooling(t);
  const bar = t.body.appendChild(node('div', 'DashboardWindow'));
  const warrior = action(t, 'Icons/BoneWarrior.png', bar);
  const upgrade = action(t, 'Icons/BoneCrusher.png');
  t.h.cooldowns(told([{ line: 'bone_warrior_unit_id', icons: ['Icons/BoneWarrior.png', 'Icons/BoneCrusher.png'], left: 4000, length: 10000, upgrade: false }], 0));
  win.tick(3000);
  assert.strictEqual(overlay(warrior).children[1].textContent, '4');
  assert.strictEqual(overlay(upgrade), null);
  t.h.cooldowns(told([]));
  assert.strictEqual(overlay(warrior), null);
});

// The game's announcer: what it was told, by its own two functions.
function announcing() {
  const win = clocked();
  const told = [];
  const timers = [];
  win.setTimeout = (fn, ms) => timers.push({ fn, ms });
  win.clearTimeout = (id) => { if (timers[id - 1]) { timers[id - 1].fn = null; } };
  win.bindings = {
    refreshAnnouncement: (text, preset) => told.push([text, preset]),
    refreshAnnouncementEnabled: (enabled) => told.push(enabled),
  };
  const t = hud(win);
  t.redraw();
  return Object.assign(t, { win, told, timers });
}

test('an announcement shows in the game\'s announcer, over the game\'s own', () => {
  const t = announcing();
  t.h.announce({ id: 'a.b/announce', text: 'WAVE <3>', look: 'battle', seconds: 2 });
  assert.deepStrictEqual(t.told, [['WAVE &lt;3&gt;', 'battle'], true]);
  t.win.bindings.refreshAnnouncement('FIGHT', 'battle');
  t.win.bindings.refreshAnnouncementEnabled(false);
  assert.strictEqual(t.told.length, 2);
  assert.strictEqual(t.timers[0].ms, 2000);
  t.timers[0].fn();
  assert.strictEqual(t.told[2], false);
  // Afterwards the game's own show again.
  t.win.bindings.refreshAnnouncement('BUILD', 'defend');
  assert.deepStrictEqual(t.told[3], ['BUILD', 'defend']);
});

test('hidden announcements silence the game and keep a plugin\'s', () => {
  const t = announcing();
  t.win.bindings.refreshAnnouncementEnabled(true);
  t.h.hide({ id: 'a.b/hide', parts: ['announcements'] });
  assert.deepStrictEqual(t.told, [true, false]);
  t.win.bindings.refreshAnnouncement('FIGHT', 'battle');
  t.win.bindings.refreshAnnouncementEnabled(true);
  assert.strictEqual(t.told.length, 2);
  t.h.announce({ id: 'a.b/announce', text: 'GET READY', look: 'defend' });
  assert.deepStrictEqual(t.told.slice(2), [['GET READY', 'defend'], true]);
  t.h.announce({ id: 'c.d/announce', text: null });
  assert.strictEqual(t.told.length, 4);
  t.h.left();
  assert.strictEqual(t.told[4], false);
  t.win.bindings.refreshAnnouncement('FIGHT', 'battle');
  assert.deepStrictEqual(t.told[5], ['FIGHT', 'battle']);
});

// The announcer's box as the game draws it: its picture above the text, then the text, then the other.
function withBox(t) {
  const box = t.body.appendChild(node('div', 'Announcement'));
  const top = box.appendChild(node('div')).appendChild(node('img'));
  box.appendChild(node('div')).appendChild(node('img'));
  box.getElementsByTagName = (tag) => all(box).filter((n) => n.tagName === tag.toUpperCase());
  top.setAttribute('src', 'hud/img/announcement/battle/top.png');
  return top;
}

test('an announcement takes its own top picture, and the next one has the game\'s again', () => {
  const t = announcing();
  const top = withBox(t);
  t.h.announce({ id: 'a.b/announce', text: 'NEW RECORD: 34', look: 'battle', top: 'proleak/modes/a.b/win-top.png' });
  assert.strictEqual(top.attrs.src, 'proleak/modes/a.b/win-top.png');
  // It stays while the text fades out.
  t.timers[0].fn();
  assert.strictEqual(top.attrs.src, 'proleak/modes/a.b/win-top.png');
  t.win.bindings.refreshAnnouncement('FIGHT', 'battle');
  assert.strictEqual(top.attrs.src, 'hud/img/announcement/battle/top.png');
});

test('a plugin\'s announcement without a picture has the game\'s after one with its own', () => {
  const t = announcing();
  const top = withBox(t);
  t.h.announce({ id: 'a.b/announce', text: 'A', look: 'battle', top: 'proleak/modes/a.b/win-top.png' });
  t.h.announce({ id: 'a.b/announce', text: 'B', look: 'battle' });
  assert.strictEqual(top.attrs.src, 'hud/img/announcement/battle/top.png');
});

test('an image popup is the game\'s, with the plugin\'s picture and plain texts', () => {
  const shown = [];
  const t = hud({ engine: { trigger: (name, props) => shown.push([name, props]) } });
  t.h.imagePopup({ id: 'a.b/popup', image: 'proleak/modes/a.b/won.png', title: 'Revenge', header: '<b>Won</b>', text: '34 & 27' });
  assert.strictEqual(shown.length, 1);
  assert.strictEqual(shown[0][0], 'showImagePopup');
  assert.strictEqual(shown[0][1].image, '../../proleak/modes/a.b/won.png');
  assert.strictEqual(shown[0][1].title, 'Revenge');
  assert.ok(shown[0][1].header.indexOf('&lt;b&gt;Won') > 0);
  assert.strictEqual(shown[0][1].description, '34 &amp; 27');
  t.h.imagePopup({ id: 'a.b/popup' });
  assert.strictEqual(shown.length, 1);
});

test('an announcer the game draws again is followed', () => {
  const t = announcing();
  const again = [];
  t.win.bindings.refreshAnnouncement = (text) => again.push(text);
  t.win.bindings.refreshAnnouncementEnabled = (enabled) => again.push(enabled);
  t.redraw();
  t.h.hide({ id: 'a.b/hide', parts: ['announcements'] });
  again.length = 0;
  t.win.bindings.refreshAnnouncement('FIGHT', 'battle');
  assert.deepStrictEqual(again, []);
  t.h.announce({ id: 'a.b/announce', text: 'NOW' });
  assert.deepStrictEqual(again, ['NOW', true]);
});

test('continuous play keeps the build bar\'s build phase look until the game is left', () => {
  const t = hud();
  const rule = t.head.children[0];
  assert.ok(rule.textContent.indexOf('.inactive') < 0);
  t.h.continuous();
  assert.ok(rule.textContent.indexOf('#DashboardWindow.inactive img.icon:not(.grayed-out) { -webkit-filter: none;') >= 0);
  assert.ok(rule.textContent.indexOf('#LeftboxWindow.inactive img.icon') >= 0);
  t.h.left();
  assert.ok(rule.textContent.indexOf('.inactive') < 0);
});

// The selected unit's spells as the server tells them.
const spells = (unit, list, own) => ({ id: 'core/unit_spells', data: JSON.stringify({ unit, own: own !== false, spells: list }) });
const HEAL = { key: 'health', title: 'Full <health>', text: 'Restores all health.', image: 'icons/Stimpack.png', gold: 50, ready: true };
const MANA = { key: 'mana', title: 'Full mana', text: 'Restores all mana.', image: 'icons/Booster.png', gold: 25, ready: false };

test('the selected unit\'s spells stand on the bottom bar with their price and tooltip', () => {
  const t = hud();
  const bar = t.body.appendChild(node('div', 'DashboardWindow'));
  t.h.unitSpells(spells(7, [HEAL, MANA]));
  const row = t.doc.getElementById('proleak-unit-spells');
  assert.strictEqual(row.parentNode, bar);
  const [heal, mana] = row.children;
  assert.match(heal.innerHTML, /hud\/img\/icons\/Stimpack\.png/);
  assert.match(heal.innerHTML, /proleak-unit-spell-price">50<img src="hud\/img\/icons\/Gold\.png">/);
  assert.match(heal.innerHTML, /<div class="header">Full &lt;health&gt;<\/div>/);
  assert.ok(heal.innerHTML.indexOf('grayed-out') < 0 && mana.innerHTML.indexOf('grayed-out') >= 0);
});

// The bar with a selected fighter's own buttons, at the game's places for them.
function fighterBar(t, places, scale) {
  t.doc.getElementsByClassName = (name) => all(t.body).filter((n) => n.className === name);
  const bar = t.body.appendChild(node('div', 'DashboardWindow'));
  places.forEach((p) => { action(t, 'Icons/X.png', bar).style.left = Math.round((24 + 71 * (p - 1)) * (scale || 1)) + 'px'; });
  return bar;
}

const lefts = (t) => t.doc.getElementById('proleak-unit-spells').children.map((c) => c.style.left);

test('the spells take the last places the fighter\'s own buttons leave free, at any UI scale', () => {
  const t = hud();
  fighterBar(t, [1, 2, 6]);
  t.h.unitSpells(spells(7, [HEAL, MANA]));
  assert.deepStrictEqual(lefts(t), ['213px', '284px']);
  const wide = hud({ getUiScale: () => 1.25 });
  fighterBar(wide, [1, 5, 6], 1.25);
  wide.h.unitSpells(spells(7, [HEAL, MANA]));
  assert.deepStrictEqual(lefts(wide), ['178px', '266px']);
});

test('spells without room on the bar stand over it', () => {
  const t = hud();
  fighterBar(t, [1, 2, 3, 5, 6]);
  t.h.unitSpells(spells(7, [HEAL, MANA]));
  assert.strictEqual(t.doc.getElementById('proleak-unit-spells').className, 'over');
});

test('a teammate\'s fighter has its spells in place of the build buttons', () => {
  const t = hud();
  fighterBar(t, [1, 2, 3, 4, 5, 6]);
  const rule = t.head.children[0];
  t.h.unitSpells(spells(7, [HEAL, MANA], false));
  assert.deepStrictEqual(lefts(t), ['0px', '71px']);
  assert.ok(rule.textContent.indexOf('#DashboardWindow ul { visibility: hidden') >= 0);
  t.h.unitSpells(spells(-1, []));
  assert.ok(rule.textContent.indexOf('#DashboardWindow ul') < 0);
});

test('a click casts a ready spell on the unit it was shown for, and a gray one casts nothing', () => {
  const t = hud();
  t.body.appendChild(node('div', 'DashboardWindow'));
  t.h.unitSpells(spells(7, [HEAL, MANA]));
  const [heal, mana] = t.doc.getElementById('proleak-unit-spells').children;
  const before = t.sent.length;
  mana.listeners.mousedown({});
  assert.strictEqual(t.sent.length, before);
  heal.listeners.mousedown({ button: 2 });
  assert.strictEqual(t.sent.length, before);
  heal.listeners.mousedown({ button: 0 });
  assert.deepStrictEqual(t.sent.slice(before), [{ op: 'hud.spell', id: 'core/unit_spells', key: 'health', unit: 7 }]);
});

test('the spells come back when the game redraws its bar, and go with the selection and the game', () => {
  const t = hud();
  const bar = t.body.appendChild(node('div', 'DashboardWindow'));
  t.h.unitSpells(spells(7, [HEAL]));
  bar.removeChild(t.doc.getElementById('proleak-unit-spells'));
  t.redraw();
  assert.ok(t.doc.getElementById('proleak-unit-spells'));
  t.h.unitSpells(spells(-1, []));
  assert.strictEqual(t.doc.getElementById('proleak-unit-spells'), null);
  t.h.unitSpells(spells(7, [HEAL]));
  t.h.left();
  t.redraw();
  assert.strictEqual(t.doc.getElementById('proleak-unit-spells'), null);
});

// The game's popup at the end of a game: its header holds the title.
function victory(t) {
  const header = t.body.appendChild(node('div'));
  header.className = 'header';
  const title = header.appendChild(node('h1')).appendChild(node('div'));
  title.className = 'victory';
  title.textContent = 'Victory!';
  t.doc.querySelectorAll = () => [title];
  return { header, title };
}

test('an end banner keeps its line breaks', () => {
  const t = hud();
  t.h.endBanner({ id: 'a.b/endbanner', text: 'WAVE 8\n4:46', color: '#ff0000' });
  const { title } = victory(t);
  t.redraw();
  assert.deepStrictEqual([title.textContent, title.style.whiteSpace], ['WAVE 8\n4:46', 'pre-line']);
});

test('an end banner takes the place of Victory and of its emblem until the next game loads', () => {
  const t = hud();
  t.h.endBanner({ id: 'a.b/endbanner', text: '12:34', image: 'proleak/modes/a.b/time.png', color: '#ff0000' });
  t.h.left();
  const { header, title } = victory(t);
  t.redraw();
  assert.strictEqual(title.textContent, '12:34');
  assert.match(header.style.background, /^url\("proleak\/modes\/a\.b\/time\.png"\) no-repeat, radial-gradient\(.*rgba\(255, 0, 0, 0\.7\)/);
  t.h.view('loading');
  title.textContent = 'Victory!';
  t.redraw();
  assert.strictEqual(title.textContent, 'Victory!');
});

test('without a banner the game keeps its own', () => {
  const t = hud();
  const { header, title } = victory(t);
  t.redraw();
  assert.deepStrictEqual([title.textContent, header.style.background], ['Victory!', undefined]);
  t.h.endBanner({ id: 'a.b/endbanner', text: null });
  assert.strictEqual(title.textContent, 'Victory!');
});
