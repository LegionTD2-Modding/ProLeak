'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakPlaybar = require('../playbar.js');

function fakeDocument(withMasthead) {
  const docListeners = {};
  function el(tag) {
    return {
      tagName: tag.toUpperCase(), children: [], attrs: {}, className: '', id: '', parentNode: null, style: {}, textContent: '', listeners: {},
      setAttribute(k, v) { this.attrs[k] = String(v); },
      appendChild(c) { if (c.parentNode) { c.parentNode.removeChild(c); } c.parentNode = this; this.children.push(c); return c; },
      removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
      addEventListener(name, fn) { this.listeners[name] = fn; },
      getBoundingClientRect() { return { left: 100, width: 600, top: this.id === 'Masthead' ? 0 : 600, height: 100 }; },
    };
  }
  const body = el('body');
  let wave = null;
  let waves = null;
  if (withMasthead) {
    const masthead = body.appendChild(el('div'));
    masthead.id = 'Masthead';
    wave = masthead.appendChild(el('div'));
    wave.className = 'Wave';
    // The row of waves above the top bar: its foot 44 pixels down.
    waves = masthead.appendChild(el('div'));
    waves.className = 'waves-bar';
    waves.getBoundingClientRect = () => ({ left: 400, width: 210, top: 8, height: 36 });
  }
  const find = (node, id) => {
    for (const c of node.children) { if (c.id === id) { return c; } const f = find(c, id); if (f) { return f; } }
    return null;
  };
  return {
    body, wave, waves, docListeners, createElement: el, getElementById: (id) => find(body, id),
    querySelector: (sel) => (sel === '#Masthead .Wave' ? wave : sel === '#Masthead .waves-bar' ? waves : null),
    addEventListener: (name, fn) => { docListeners[name] = fn; },
  };
}

const all = (node, pred) => [].concat(pred(node) ? [node] : [], ...node.children.map((c) => all(c, pred)));
const byClass = (node, cls) => all(node, (n) => (' ' + n.className + ' ').indexOf(' ' + cls + ' ') >= 0);
const press = (node, x) => node.listeners.mousedown({ clientX: x, stopPropagation() {} });
const RATES = [0.125, 0.25, 0.5, 1, 2, 4, 8];
const MARKS = [{ seconds: 0, wave: 1, fight: false, icon: 'hud/img/icons/Crab.png' }, { seconds: 78, wave: 1, fight: true },
  { seconds: 136.6, wave: 2, fight: false, icon: 'hud/img/icons/Wale.png' }];

function shown(over) {
  return Object.assign({ op: 'playback.bar', id: 'core/playback', show: true, paused: false, finished: false, rate: 1, rates: RATES,
    seconds: 90, length: 900, marks: MARKS }, over || {});
}

// Runs the held settle time a landed jump waits before the next one may go out.
function settled(waiting) {
  for (let i = waiting.length - 1; i >= 0; i--) {
    if (waiting[i].ms === 750) { waiting.splice(i, 1)[0].fn(); }
  }
}

function bar(withMasthead) {
  const doc = fakeDocument(withMasthead);
  const sent = [];
    // Each delayed step at once: the spinner's own steps are tested with a held clock.
  return { doc, sent, bar: ProLeakPlaybar.create(doc, (m) => sent.push(m), (fn, ms) => { if (ms < 1000) { fn(); } }) };
}

test('the bar is the speed slider right under the pause button, and no Quit once the recording ran out', () => {
  const { doc, bar: b } = bar(true);
  b.set(shown());
  const box = doc.getElementById('proleak-playback-bar');
  // Beside the game's waves, not in them (the game shows the wave tooltip over anything inside),
  // right under the pause button at the waves' foot.
  assert.strictEqual(box.parentNode.id, 'Masthead');
  assert.strictEqual(box.style.top, '700px');
  const rows = box.children.filter((c) => /proleak-playback-row/.test(c.className));
  assert.strictEqual(rows.length, 1);
  assert.strictEqual(byClass(rows[0], 'proleak-speed').length, 1);
  assert.strictEqual(byClass(box, 'debug-link').length, 0);
  b.set(shown({ finished: true }));
  assert.strictEqual(byClass(doc.getElementById('proleak-playback-bar'), 'debug-link').length, 0);
});

test('a recording that ran out before its end screen shows Continue in the middle, which leaves; one that reached it shows none', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown({ finished: false }));
  assert.strictEqual(doc.getElementById('proleak-playback-continue'), null);
  b.set(shown({ finished: true, ended: true }));
  assert.strictEqual(doc.getElementById('proleak-playback-continue'), null);
  b.set(shown({ finished: true, ended: false }));
  const button = byClass(doc.getElementById('proleak-playback-continue'), 'proleak-playback-continue-button')[0];
  assert.strictEqual(button.textContent, 'Continue');
  press(button, 0);
  assert.deepStrictEqual(sent.filter((m) => m.op === 'playback.control').map((m) => m.button), ['quit']);
  b.set({ op: 'playback.bar', show: false });
  assert.strictEqual(doc.getElementById('proleak-playback-continue'), null);
});

test('pause is the game own pause button on the top bar, and its press pauses or plays', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown());
  const img = doc.getElementById('proleak-playback-pause');
  assert.strictEqual(img.parentNode, doc.wave);
  assert.match(img.className, /\bpause\b/);
  assert.strictEqual(img.attrs.src, 'hud/img/small-icons/pause.png');
  img.listeners.mousedown({});
  b.set(shown({ paused: true }));
  assert.strictEqual(img.attrs.src, 'hud/img/small-icons/unpause.png');
  img.listeners.mousedown({});
  assert.deepStrictEqual(sent.map((m) => m.button), ['pause', 'play']);
});

test('the speed knob sits on its notch and lands on the notch it is let go on', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown({ rate: 2 }));
  const box = doc.getElementById('proleak-playback-bar');
  assert.deepStrictEqual(byClass(box, 'proleak-speed-label').map((l) => l.textContent), ['\u215B', '\u00BC', '\u00BD', '1', '2', '4', '8']);
  const knob = byClass(box, 'proleak-speed-knob')[0];
  assert.strictEqual(parseFloat(knob.style.left), 4 / 6 * 100);
  // The track spans 100 to 700: a press near its start, a drag to its far end, then the release.
  press(byClass(box, 'proleak-speed-track')[0], 120);
  assert.strictEqual(parseFloat(knob.style.left), 0);
  doc.docListeners.mousemove({ clientX: 690 });
  assert.strictEqual(parseFloat(knob.style.left), 100);
  assert.deepStrictEqual(sent, []);
  doc.docListeners.mouseup({});
  assert.deepStrictEqual(sent, [{ op: 'playback.control', id: 'core/playback', button: 'rate', value: 8 }]);
});

test('the timeline shows while asked for: the time, a tick at each phase start, each build phase as a shield under its wave and fight as swords, where playback is', () => {
  const { doc, bar: b } = bar(true);
  b.set(shown());
  assert.strictEqual(doc.getElementById('proleak-playback-timeline'), null);
  b.set(shown({ timeline: true }));
  const panel = doc.getElementById('proleak-playback-timeline');
  // 900 seconds: the time every other minute, but beside wave 2's icon (2mn16); a short tick only
  // where each phase starts, none at the times.
  const ticks = byClass(panel, 'proleak-timeline-division');
  assert.ok(ticks.length > 0 && ticks.every((d) => (' ' + d.className + ' ').indexOf(' proleak-timeline-half ') >= 0));
  assert.deepStrictEqual(ticks.map((d) => d.style.left), byClass(panel, 'proleak-timeline-mark').map((m) => m.style.left));
  assert.deepStrictEqual(byClass(panel, 'proleak-timeline-minute').map((t) => t.textContent), ['4mn', '6mn', '8mn', '10mn', '12mn', '14mn']);
  assert.deepStrictEqual(byClass(panel, 'proleak-timeline-build').map((m) => m.style.left), ['0%', (136.6 / 900 * 100) + '%']);
  // Each build phase holds its wave's icon (above the line) and the shield (under it); a fight, the swords.
  assert.deepStrictEqual(byClass(panel, 'proleak-timeline-mark').map((m) => m.children.map((i) => i.attrs.src)),
    [['hud/img/icons/Crab.png', 'proleak/solid/ui/defense_wht.png'], ['proleak/solid/ui/attack_wht.png'], ['hud/img/icons/Wale.png', 'proleak/solid/ui/defense_wht.png']]);
  const cursor = byClass(panel, 'proleak-timeline-cursor')[0];
  assert.strictEqual(cursor.style.left, '10%');
  assert.strictEqual(byClass(cursor, 'proleak-timeline-knob').length, 1);
  // It stays as playback goes on, until it is no longer asked for.
  b.set(shown({ seconds: 95, timeline: true }));
  assert.ok(doc.getElementById('proleak-playback-timeline'));
  b.set(shown({ timeline: false }));
  assert.strictEqual(doc.getElementById('proleak-playback-timeline'), null);
});

test('the game shows its pointing cursor while the mouse is on the timeline line, and its own again once off it or once the timeline goes', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown({ timeline: true }));
  const points = () => sent.filter((m) => m.op === 'cursor.point').map((m) => [m.id, m.on]);
  const panel = doc.getElementById('proleak-playback-timeline');
  const line = byClass(panel, 'proleak-timeline-line')[0];
  doc.docListeners.mouseover({ target: panel });
  assert.deepStrictEqual(points(), []);
  doc.docListeners.mouseover({ target: line });
  doc.docListeners.mouseover({ target: byClass(panel, 'proleak-timeline-phase')[0] });
  assert.deepStrictEqual(points(), [['core/playback', true]]);
  doc.docListeners.mouseover({ target: doc.body });
  assert.deepStrictEqual(points(), [['core/playback', true], ['core/playback', false]]);
  doc.docListeners.mouseover({ target: byClass(doc.getElementById('proleak-playback-timeline'), 'proleak-timeline-line')[0] });
  b.set(shown({ timeline: false }));
  assert.deepStrictEqual(points().slice(2), [['core/playback', true], ['core/playback', false]]);
  // Nothing on a line that is gone.
  doc.docListeners.mouseover({ target: line });
  assert.strictEqual(points().length, 4);
});

test('a click on the timeline goes there; a few pixels from the start of a phase, or on its icon, to that start exactly', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown({ timeline: true }));
  const panel = () => doc.getElementById('proleak-playback-timeline');
  const line = () => byClass(panel(), 'proleak-timeline-line')[0];
  // Each seek lands before the next press (one goes out at a time).
  const land = () => b.set(shown({ timeline: true, seconds: sent[sent.length - 1].value }));
  // The line spans 100 to 700 for 900 seconds: wave 2's build phase (136.6 s) is at 191.07.
  press(line(), 400);
  land();
  press(line(), 196);
  land();
  press(line(), 210);
  land();
  press(byClass(panel(), 'proleak-timeline-fight')[0]);
  assert.deepStrictEqual(sent.map((m) => [m.button, m.value]), [['seek', 450], ['seek', 136.6], ['seek', 165], ['seek', 78]]);
});

test('the bar and its timeline leave with the match view, and come back as they were', () => {
  const { doc, bar: b } = bar(true);
  b.set(shown({ timeline: true }));
  assert.ok(doc.getElementById('proleak-playback-bar'));
  // The game's menu, its end screen, its loading screen: none of the bar stays.
  for (const view of ['gamemenu', 'postgame', 'loading']) {
    b.view(view);
    assert.strictEqual(doc.getElementById('proleak-playback-bar'), null);
    assert.strictEqual(doc.getElementById('proleak-playback-timeline'), null);
  }
  // What the host sends meanwhile waits: nothing shows until the match does.
  b.set(shown({ timeline: true, seconds: 120 }));
  assert.strictEqual(doc.getElementById('proleak-playback-bar'), null);
  b.view('game');
  assert.ok(doc.getElementById('proleak-playback-bar'));
  assert.ok(doc.getElementById('proleak-playback-timeline'));
});

test('once the game is over, only the Continue is left', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown({ timeline: true }));
  // The recording stopped before the end screen: ProLeak's Continue, and no control at all.
  b.set(shown({ timeline: true, finished: true, ended: false, over: true }));
  assert.strictEqual(doc.getElementById('proleak-playback-bar'), null);
  assert.strictEqual(doc.getElementById('proleak-playback-timeline'), null);
  assert.strictEqual(doc.getElementById('proleak-playback-pause'), null);
  assert.ok(doc.getElementById('proleak-playback-continue'));
  // The game's own end screen: its Continue, none of ProLeak's.
  b.set(shown({ timeline: true, finished: true, ended: true, over: true }));
  assert.strictEqual(doc.getElementById('proleak-playback-continue'), null);
  assert.strictEqual(doc.getElementById('proleak-playback-bar'), null);
  assert.strictEqual(sent.length, 0);
});

test('the timeline stays put unless the game lets its HUD be moved', () => {
  const { doc, bar: b } = bar(true);
  b.set(shown({ timeline: true }));
  const panel = doc.getElementById('proleak-playback-timeline');
  panel.listeners.mousedown({ clientX: 120, clientY: 610, stopPropagation() {} });
  doc.docListeners.mousemove({ clientX: 320, clientY: 210 });
  doc.docListeners.mouseup({});
  assert.strictEqual(panel.style.left, undefined);
  assert.doesNotMatch(panel.className, /draggable-border/);
  // Let go mid-drag: it stops where it is.
  b.draggable(true);
  assert.match(doc.getElementById('proleak-playback-timeline').className, /draggable-border/);
  panel.listeners.mousedown({ clientX: 120, clientY: 610, stopPropagation() {} });
  b.draggable(false);
  doc.docListeners.mousemove({ clientX: 320, clientY: 210 });
  assert.strictEqual(panel.style.left, undefined);
  assert.doesNotMatch(doc.getElementById('proleak-playback-timeline').className, /draggable-border/);
});

test('while the game lets its HUD be moved, the timeline is dragged from anywhere on it but its line, keeps its width, and stays where it was left', () => {
  const { doc, bar: b } = bar(true);
  b.draggable(true);
  b.set(shown({ timeline: true }));
  const panel = doc.getElementById('proleak-playback-timeline');
  // The panel's corner is at (100, 600), 600 wide: the mouse takes it there plus 20, 10.
  panel.listeners.mousedown({ clientX: 120, clientY: 610, stopPropagation() {} });
  doc.docListeners.mousemove({ clientX: 320, clientY: 210 });
  doc.docListeners.mouseup({});
  assert.deepStrictEqual([panel.style.left, panel.style.top, panel.style.width], ['300px', '200px', '600px']);
  b.set(shown({ timeline: true, seconds: 120 }));
  const again = doc.getElementById('proleak-playback-timeline');
  assert.deepStrictEqual([again.style.left, again.style.top, again.style.width], ['300px', '200px', '600px']);
});

test('the timeline starts over the row of waves, as tall as the band above the top bar, and hides the waves until dragged away', () => {
  const { doc, bar: b } = bar(true);
  b.set(shown({ timeline: true }));
  // A band 44 pixels tall: the timeline keeps its least height (48), room for its icons.
  const panel = doc.getElementById('proleak-playback-timeline');
  assert.strictEqual(panel.style.height, '48px');
  assert.match(doc.body.className, /\bproleak-timeline-top\b/);
  // Hidden, the waves come back.
  b.set(shown({ timeline: false }));
  assert.doesNotMatch(doc.body.className, /\bproleak-timeline-top\b/);
  b.set(shown({ timeline: true }));
  assert.match(doc.body.className, /\bproleak-timeline-top\b/);
  // Dragged away (the game's move key held), the waves come back, and stay while it is where it was left.
  b.draggable(true);
  const again = doc.getElementById('proleak-playback-timeline');
  again.listeners.mousedown({ clientX: 120, clientY: 610, stopPropagation() {} });
  doc.docListeners.mousemove({ clientX: 320, clientY: 210 });
  doc.docListeners.mouseup({});
  assert.doesNotMatch(doc.body.className, /\bproleak-timeline-top\b/);
  b.set(shown({ timeline: true, seconds: 120 }));
  assert.doesNotMatch(doc.body.className, /\bproleak-timeline-top\b/);
  assert.strictEqual(doc.getElementById('proleak-playback-timeline').style.left, '300px');
  // Hidden then shown again, it is back over the waves, where and as it started.
  b.set(shown({ timeline: false }));
  b.set(shown({ timeline: true }));
  assert.match(doc.body.className, /\bproleak-timeline-top\b/);
  assert.strictEqual(doc.getElementById('proleak-playback-timeline').style.left, undefined);
  assert.strictEqual(doc.getElementById('proleak-playback-timeline').style.height, '48px');
  // The bar gone, so is the class.
  b.set({ show: false });
  assert.doesNotMatch(doc.body.className, /\bproleak-timeline-top\b/);
});

test('over a short band the timeline keeps its least height', () => {
  const { doc, bar: b } = bar(true);
  doc.waves.getBoundingClientRect = () => ({ left: 400, width: 210, top: -36, height: 36 });
  b.set(shown({ timeline: true }));
  assert.strictEqual(doc.getElementById('proleak-playback-timeline').style.height, '48px');
});

test('over a tall band the timeline is as tall as the band', () => {
  const { doc, bar: b } = bar(true);
  doc.waves.getBoundingClientRect = () => ({ left: 400, width: 210, top: 0, height: 60 });
  b.set(shown({ timeline: true }));
  assert.strictEqual(doc.getElementById('proleak-playback-timeline').style.height, '60px');
});

test('a wave is gone to at its build phase, when the recording holds it', () => {
  const { sent, bar: b } = bar(true);
  assert.strictEqual(b.seekWave(2), false);
  b.set(shown());
  assert.strictEqual(b.seekWave(2), true);
  assert.strictEqual(b.seekWave(9), false);
  assert.deepStrictEqual(sent, [{ op: 'playback.control', id: 'core/playback', button: 'seek', value: 136.6 }]);
});

test('a wave clicked again goes from its build phase to its fight, and from its fight back to its build phase', () => {
  const { sent, bar: b } = bar(true);
  const seeks = () => sent.map((m) => m.value);
  // Wave 1 builds from 0 and fights from 78; wave 2 builds from 136.6. Each seek arrives.
  b.set(shown({ seconds: 30 }));
  b.seekWave(1);
  b.set(shown({ seconds: 78 }));
  b.seekWave(1);
  b.set(shown({ seconds: 0 }));
  b.seekWave(1);
  b.set(shown({ seconds: 78 }));
  b.set(shown({ seconds: 140 }));
  b.seekWave(1);
  b.set(shown({ seconds: 0 }));
  b.seekWave(2);
  assert.deepStrictEqual(seeks(), [78, 0, 78, 0, 136.6]);
});

test('while playback goes somewhere the game spinner shows, drawn before the seek goes out, until playback is there', () => {
  const doc = fakeDocument(true);
  const sent = [];
  const waiting = [];
  const b = ProLeakPlaybar.create(doc, (m) => sent.push(m), (fn, ms) => waiting.push({ fn, ms }));
  b.set(shown({ seconds: 30 }));
  b.seekWave(2);
  const spin = doc.getElementById('proleak-playback-seeking');
  assert.strictEqual(spin.attrs.src, 'hud/img/ui/loading.gif');
  assert.strictEqual(sent.length, 0);
  waiting.shift().fn();
  assert.deepStrictEqual(sent.map((m) => m.value), [136.6]);
  b.set(shown({ seconds: 31 }));
  assert.ok(doc.getElementById('proleak-playback-seeking'));
  b.set(shown({ seconds: 136 }));
  assert.strictEqual(doc.getElementById('proleak-playback-seeking'), null);
  settled(waiting);
  // A seek that never arrives gives the spinner up.
  waiting.length = 0;
  b.seekWave(1);
  waiting[0].fn();
  assert.ok(doc.getElementById('proleak-playback-seeking'));
  assert.strictEqual(waiting[1].ms, 15000);
  waiting[1].fn();
  assert.strictEqual(doc.getElementById('proleak-playback-seeking'), null);
});

test('the screen behind the spinner darkens before the seek goes out and brightens again once playback is there', () => {
  const doc = fakeDocument(true);
  const sent = [];
  const waiting = [];
  const b = ProLeakPlaybar.create(doc, (m) => sent.push(m), (fn, ms) => waiting.push({ fn, ms }));
  const shade = () => doc.getElementById('proleak-playback-dim');
  b.set(shown({ seconds: 30 }));
  assert.strictEqual(shade(), null);
  b.seekWave(2);
  // Darkening, under the spinner: the seek goes out once it has darkened.
  assert.strictEqual(shade().className, 'proleak-playback-dim');
  assert.strictEqual(shade().parentNode, doc.body);
  assert.strictEqual(waiting[0].ms, 150);
  waiting.shift().fn();
  assert.deepStrictEqual(sent.map((m) => m.value), [136.6]);
  b.set(shown({ seconds: 136, loading: true }));
  assert.strictEqual(shade().className, 'proleak-playback-dim');
  // Landed: it brightens, and goes once it has.
  b.set(shown({ seconds: 136 }));
  assert.strictEqual(doc.getElementById('proleak-playback-seeking'), null);
  assert.strictEqual(shade().className, 'proleak-playback-dim proleak-playback-dim-out');
  const gone = waiting.filter((w) => w.ms === 300);
  assert.strictEqual(gone.length, 1);
  // Another jump loading meanwhile darkens it again, and the brightening's end leaves it.
  b.set(shown({ seconds: 136, loading: true }));
  assert.strictEqual(shade().className, 'proleak-playback-dim');
  gone[0].fn();
  assert.ok(shade());
  b.set(shown({ seconds: 200 }));
  waiting.filter((w) => w.ms === 300).slice(-1)[0].fn();
  assert.strictEqual(shade(), null);
});

test('hiding the bar takes it, the pause button and the timeline away', () => {
  const { doc, bar: b } = bar(true);
  b.set(shown({ timeline: true }));
  b.set({ op: 'playback.bar', id: 'core/playback', show: false });
  ['proleak-playback-bar', 'proleak-playback-pause', 'proleak-playback-timeline'].forEach((id) => assert.strictEqual(doc.getElementById(id), null));
});

test('without the top bar the pause button joins the bar', () => {
  const { doc, bar: b } = bar(false);
  b.set(shown());
  b.set(shown({ paused: true }));
  const img = doc.getElementById('proleak-playback-pause');
  assert.strictEqual(img.parentNode, doc.getElementById('proleak-playback-bar'));
});

test('time marks come at steps that suit the length, at most eight of them', () => {
  assert.strictEqual(ProLeakPlaybar.markStep(100), 30);
  assert.strictEqual(ProLeakPlaybar.markStep(480), 60);
  assert.strictEqual(ProLeakPlaybar.markStep(900), 120);
  assert.strictEqual(ProLeakPlaybar.markStep(1850), 300);
  assert.strictEqual(ProLeakPlaybar.markStep(5000), 900);
  assert.deepStrictEqual([30, 60, 90, 600].map(ProLeakPlaybar.markLabel), ['30s', '1mn', '1mn30', '10mn']);
});

test('a right click on the top bar wave number shows or hides the timeline, before the game takes it as a ping', () => {
  const { doc, sent, bar: b } = bar(true);
  const shield = doc.createElement('div');
  shield.className = 'waves-shield';
  const number = shield.appendChild(doc.createElement('div'));
  doc.body.appendChild(shield);
  let stopped = 0;
  const click = (button, target) => doc.docListeners.mousedown({ button, target, stopPropagation() { stopped++; } });
  // Out of a replay, and a left click or a right click elsewhere, ask nothing.
  click(2, number);
  b.set(shown());
  click(0, number);
  click(2, doc.body);
  assert.strictEqual(sent.filter((m) => m.button === 'timeline').length, 0);
  click(2, number);
  assert.deepStrictEqual(sent.pop(), { op: 'playback.control', id: 'core/playback', button: 'timeline' });
  assert.strictEqual(stopped, 1);
  // The game's page names the right button by which (3), as the game's own wave shield reads it.
  doc.docListeners.mousedown({ which: 3, button: 0, target: number, stopPropagation() { stopped++; } });
  assert.deepStrictEqual(sent.pop(), { op: 'playback.control', id: 'core/playback', button: 'timeline' });
  doc.docListeners.mousedown({ which: 1, button: 0, target: number, stopPropagation() { stopped++; } });
  assert.strictEqual(sent.filter((m) => m.button === 'timeline').length, 0);
});

test('a right click on the timeline hides it; a left click on it does not', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown({ timeline: true }));
  const line = byClass(doc.getElementById('proleak-playback-timeline'), 'proleak-timeline-line')[0];
  doc.docListeners.mousedown({ which: 1, button: 0, target: line, stopPropagation() {} });
  assert.strictEqual(sent.filter((m) => m.button === 'timeline').length, 0);
  doc.docListeners.mousedown({ which: 3, button: 0, target: line, stopPropagation() {}, preventDefault() {} });
  assert.deepStrictEqual(sent.pop(), { op: 'playback.control', id: 'core/playback', button: 'timeline' });
});

test('on the line a pale cursor follows the mouse where a click would go, and under the time the bar reads its time, wave, phase and distance from now', () => {
  const { doc, bar: b } = bar(true);
  b.set(shown({ timeline: true }));
  const panel = () => doc.getElementById('proleak-playback-timeline');
  const line = () => byClass(panel(), 'proleak-timeline-line')[0];
  const ghost = () => byClass(panel(), 'proleak-timeline-ghost')[0];
  const read = () => all(byClass(panel(), 'proleak-timeline-peek')[0], (n) => n.tagName === 'SPAN').map((n) => n.textContent);
  assert.strictEqual(ghost().style.display, 'none');
  assert.deepStrictEqual(read(), []);
  // 400 is halfway: 450 s, in wave 2's build phase (from 136.6 s), 6:00 after playback (90 s).
  doc.docListeners.mouseover({ target: line() });
  line().listeners.mousemove({ clientX: 400 });
  assert.strictEqual(ghost().style.display, 'block');
  assert.strictEqual(ghost().style.left, '50%');
  assert.deepStrictEqual(read(), ['7:30', 'W2 build', '+6:00']);
  // Near the start of a phase it stands where a click goes: wave 1's fight, 0:12 before now.
  line().listeners.mousemove({ clientX: 154 });
  assert.deepStrictEqual(read(), ['1:18', 'W1 fight', '-0:12']);
  assert.strictEqual(byClass(panel(), 'proleak-timeline-peek-icon')[0].attrs.src, 'proleak/solid/ui/attack_wht.png');
  // Drawn again as playback goes on, it stays, its distance from now following.
  b.set(shown({ seconds: 100, timeline: true }));
  assert.strictEqual(ghost().style.display, 'block');
  assert.deepStrictEqual(read(), ['1:18', 'W1 fight', '-0:22']);
  // Off the line, it goes.
  doc.docListeners.mouseover({ target: doc.body });
  assert.strictEqual(ghost().style.display, 'none');
  assert.deepStrictEqual(read(), []);
  b.set(shown({ seconds: 101, timeline: true }));
  assert.strictEqual(ghost().style.display, 'none');
});

test('a point before the first build phase reads as the start; the distance from now is signed', () => {
  assert.strictEqual(ProLeakPlaybar.phaseAt(MARKS, -1), null);
  assert.deepStrictEqual(ProLeakPlaybar.phaseAt(MARKS, 100), MARKS[1]);
  assert.deepStrictEqual(ProLeakPlaybar.phaseAt(MARKS, 136.6), MARKS[2]);
  assert.strictEqual(ProLeakPlaybar.offset(30, 95), '-1:05');
  assert.strictEqual(ProLeakPlaybar.offset(95, 95), '+0:00');
});

test('the timeline is opaque', () => {
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const rule = css.match(/\.proleak-timeline \{[^}]*\}/)[0];
  assert.match(rule, /background: rgb\(8, 10, 14\);/);
});

test('the time and what the point under the mouse is take a box as wide whatever they read', () => {
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const rule = /\.proleak-timeline-clock \{([^}]*)\}/.exec(css)[1];
  assert.match(rule, /(^|[ ;])width: \d+px;/);
  assert.match(rule, /overflow: hidden;/);
  assert.doesNotMatch(rule, /min-width/);
});

test('under the time, the controls: previous wave, the wave playing, next wave, loop, then the other phase, and under them what the mouse points at', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown({ timeline: true, seconds: 20 }));
  const box = byClass(doc.body, 'proleak-timeline-clock')[0];
  assert.deepStrictEqual(box.children.map((c) => c.className), ['proleak-timeline-now', 'proleak-timeline-controls', 'proleak-timeline-peek']);
  const steps = () => byClass(doc.body, 'proleak-timeline-step');
  assert.deepStrictEqual(steps().map((s) => s.attrs.title), ['Previous wave', 'Next wave', "Loop this wave's fight", "This wave's fight"]);
  assert.strictEqual(byClass(doc.body, 'proleak-timeline-wave-now')[0].textContent, 'W1');
  // In the build phase the phase button shows the swords; in the fight, the shield.
  // The arrows, swords and shield are ProLeak's solid copies of the game's; the loop is the game's own.
  assert.deepStrictEqual(steps().map((s) => s.attrs.src), ['proleak/solid/small-icons/left-arrow.png',
    'proleak/solid/small-icons/right-arrow.png', 'hud/img/small-icons/cycle.png', 'proleak/solid/ui/attack_wht.png']);
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.doesNotMatch(css, /\.proleak-timeline-step[^{]*\{[^}]*filter/);
  // One at a time: each press is answered (here refused) before the next.
  [0, 1, 2, 3].forEach((i) => {
    press(steps()[i], 0);
    b.set(shown({ timeline: true, seconds: 20, refused: true }));
  });
  assert.deepStrictEqual(sent.filter((m) => m.op === 'playback.control').map((m) => m.button), ['previous', 'next', 'loop', 'phase']);
  b.set(shown({ timeline: true, seconds: 90, loop: 1 }));
  assert.strictEqual(steps()[3].attrs.src, 'proleak/solid/ui/defense_wht.png');
  assert.strictEqual(steps()[3].attrs.title, "This wave's build phase");
  assert.match(steps()[2].className, /proleak-timeline-on/);
  b.set(shown({ timeline: true, seconds: 140 }));
  assert.strictEqual(byClass(doc.body, 'proleak-timeline-wave-now')[0].textContent, 'W2');
  assert.doesNotMatch(steps()[2].className, /proleak-timeline-on/);
});

test('a wave button shows the spinner until the time moves, and a refused press lets it go', () => {
  const doc = fakeDocument(true);
  const waiting = [];
  const b = ProLeakPlaybar.create(doc, () => {}, (fn, ms) => waiting.push({ fn, ms }));
  b.set(shown({ timeline: true, seconds: 90, paused: true }));
  press(byClass(doc.body, 'proleak-timeline-step')[3], 0);
  waiting.shift().fn();
  b.set(shown({ timeline: true, seconds: 90, paused: true }));
  assert.ok(doc.getElementById('proleak-playback-seeking'));
  b.set(shown({ timeline: true, seconds: 136, paused: true }));
  assert.strictEqual(doc.getElementById('proleak-playback-seeking'), null);
  settled(waiting);
  press(byClass(doc.body, 'proleak-timeline-step')[1], 0);
  assert.ok(doc.getElementById('proleak-playback-seeking'));
  b.set(shown({ timeline: true, seconds: 136, paused: true, refused: true }));
  assert.strictEqual(doc.getElementById('proleak-playback-seeking'), null);
});

test('while a jump loads, the spinner shows and no press moves playback; once loaded, presses go again', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown({ timeline: true, seconds: 20 }));
  press(byClass(doc.body, 'proleak-timeline-step')[1], 0);
  assert.deepStrictEqual(sent.map((m) => m.button), ['next']);
  // Landed where it went, still filing its towers: loading.
  b.set(shown({ timeline: true, seconds: 136, loading: true }));
  assert.ok(doc.getElementById('proleak-playback-seeking'));
  press(byClass(doc.body, 'proleak-timeline-step')[0], 0);
  press(byClass(doc.body, 'proleak-timeline-step')[2], 0);
  press(doc.getElementById('proleak-playback-pause'), 0);
  press(byClass(doc.body, 'proleak-timeline-line')[0], 400);
  assert.strictEqual(b.seekWave(1), true);
  assert.deepStrictEqual(sent.map((m) => m.button), ['next']);
  b.set(shown({ timeline: true, seconds: 136, loading: false }));
  assert.strictEqual(doc.getElementById('proleak-playback-seeking'), null);
  press(doc.getElementById('proleak-playback-pause'), 0);
  assert.deepStrictEqual(sent.map((m) => m.button), ['next', 'pause']);
});

test('a jump the bar did not send shows the spinner while it loads, and no press goes out meanwhile', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown({ seconds: 20, loading: true }));
  assert.ok(doc.getElementById('proleak-playback-seeking'));
  press(doc.getElementById('proleak-playback-pause'), 0);
  assert.deepStrictEqual(sent, []);
  b.set(shown({ seconds: 80 }));
  assert.strictEqual(doc.getElementById('proleak-playback-seeking'), null);
});

test('a jump that just landed holds the next one a moment; pause and speed go at once', () => {
  const doc = fakeDocument(true);
  const sent = [];
  const waiting = [];
  const b = ProLeakPlaybar.create(doc, (m) => sent.push(m), (fn, ms) => waiting.push({ fn, ms }));
  b.set(shown({ timeline: true, seconds: 20 }));
  press(byClass(doc.body, 'proleak-timeline-line')[0], 400);
  waiting.shift().fn();
  b.set(shown({ timeline: true, seconds: 450, loading: true }));
  b.set(shown({ timeline: true, seconds: 450 }));
  assert.strictEqual(doc.getElementById('proleak-playback-seeking'), null);
  press(byClass(doc.body, 'proleak-timeline-line')[0], 200);
  press(byClass(doc.body, 'proleak-timeline-step')[1], 0);
  assert.strictEqual(b.seekWave(1), true);
  press(doc.getElementById('proleak-playback-pause'), 0);
  assert.deepStrictEqual(sent.map((m) => m.button), ['seek', 'pause']);
  settled(waiting);
  press(byClass(doc.body, 'proleak-timeline-step')[1], 0);
  assert.deepStrictEqual(sent.map((m) => m.button), ['seek', 'pause']);
  waiting.filter((w) => w.ms === 150).forEach((w) => w.fn());
  assert.deepStrictEqual(sent.map((m) => m.button), ['seek', 'pause', 'next']);
});

test('a click on the line where playback already is goes nowhere', () => {
  const { doc, sent, bar: b } = bar(true);
  // 900 s over 600 px from x 100: x 160 is 90 s, where playback is.
  b.set(shown({ timeline: true, seconds: 90, marks: [] }));
  press(byClass(doc.body, 'proleak-timeline-line')[0], 160);
  assert.deepStrictEqual(sent, []);
});

test('while the game lets its HUD be moved, a press on the line moves the timeline and goes nowhere', () => {
  const { doc, sent, bar: b } = bar(true);
  b.draggable(true);
  b.set(shown({ timeline: true, seconds: 20 }));
  const line = byClass(doc.body, 'proleak-timeline-line')[0];
  let stopped = false;
  line.listeners.mousedown({ clientX: 400, clientY: 620, stopPropagation() { stopped = true; } });
  assert.strictEqual(stopped, false);
  assert.deepStrictEqual(sent.filter((m) => m.button === 'seek'), []);
  assert.strictEqual(doc.getElementById('proleak-playback-seeking'), null);
});
