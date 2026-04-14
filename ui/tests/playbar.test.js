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
      getBoundingClientRect() { return { left: 100, width: 600 }; },
    };
  }
  const body = el('body');
  let wave = null;
  if (withMasthead) {
    const masthead = body.appendChild(el('div'));
    masthead.id = 'Masthead';
    wave = masthead.appendChild(el('div'));
    wave.className = 'Wave';
  }
  const find = (node, id) => {
    for (const c of node.children) { if (c.id === id) { return c; } const f = find(c, id); if (f) { return f; } }
    return null;
  };
  return {
    body, wave, docListeners, createElement: el, getElementById: (id) => find(body, id),
    querySelector: (sel) => (sel === '#Masthead .Wave' ? wave : null),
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
    seconds: 90, length: 900, previous: true, next: true, marks: MARKS }, over || {});
}

function bar(withMasthead) {
  const doc = fakeDocument(withMasthead);
  const sent = [];
  return { doc, sent, bar: ProLeakPlaybar.create(doc, (m) => sent.push(m)) };
}

test('the bar sits in three rows: the waves and the timeline, the camera switch, the speed; Quit once the recording ran out', () => {
  const { doc, bar: b } = bar(true);
  b.set(shown());
  const box = doc.getElementById('proleak-playback-bar');
  assert.strictEqual(box.parentNode.id, 'Masthead');
  const rows = box.children.filter((c) => /proleak-playback-row/.test(c.className));
  assert.strictEqual(rows.length, 3);
  assert.deepStrictEqual(rows[0].children.map((c) => c.textContent), ['\u25C0 Wave', 'Timeline', 'Wave \u25B6']);
  assert.strictEqual(byClass(rows[1], 'proleak-view').length, 1);
  assert.strictEqual(byClass(rows[2], 'proleak-speed').length, 1);
  b.set(shown({ finished: true }));
  const first = doc.getElementById('proleak-playback-bar').children[0];
  assert.deepStrictEqual(first.children.map((c) => c.textContent), ['\u25C0 Wave', 'Timeline', 'Wave \u25B6', 'Quit']);
});

test('the camera switch names both views, lights the one in use, and a press changes to the other', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown());
  const sw = () => byClass(doc.getElementById('proleak-playback-bar'), 'proleak-view')[0];
  const lit = () => byClass(sw(), 'active').map((x) => x.textContent);
  assert.deepStrictEqual(sw().children.map((x) => x.textContent), ['Standard', 'Overview']);
  assert.deepStrictEqual(lit(), ['Standard']);
  press(sw());
  b.set(shown({ overview: true }));
  assert.deepStrictEqual(lit(), ['Overview']);
  press(sw());
  assert.deepStrictEqual(sent.map((m) => [m.button, m.value]), [['overview', 1], ['overview', 0]]);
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

test('a wave that cannot be gone to is greyed and asks for nothing', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown({ previous: false }));
  const box = doc.getElementById('proleak-playback-bar');
  const previous = byClass(box, 'proleak-playback-previous')[0];
  assert.match(previous.className, /proleak-disabled/);
  assert.strictEqual(previous.listeners.mousedown, undefined);
  press(byClass(box, 'proleak-playback-next')[0]);
  assert.deepStrictEqual(sent, [{ op: 'playback.control', id: 'core/playback', button: 'next' }]);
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

test('the timeline opens on its button, marks the time and the waves, and a click goes there', () => {
  const { doc, sent, bar: b } = bar(true);
  b.set(shown());
  press(byClass(doc.getElementById('proleak-playback-bar'), 'proleak-playback-timeline-button')[0]);
  const panel = doc.getElementById('proleak-playback-timeline');
  assert.ok(panel);
  assert.deepStrictEqual(byClass(panel, 'proleak-timeline-minute').map((t) => t.textContent), ['2mn', '4mn', '6mn', '8mn', '10mn', '12mn', '14mn']);
  assert.deepStrictEqual(byClass(panel, 'proleak-timeline-build').map((m) => m.style.left), ['0%', (136.6 / 900 * 100) + '%']);
  assert.strictEqual(byClass(panel, 'proleak-timeline-fight').length, 1);
  assert.strictEqual(byClass(panel, 'proleak-timeline-cursor')[0].style.left, '10%');
  // The line spans 100 to 700 for 900 seconds: wave 2's build phase (136.6 s) is at 191.07.
  press(byClass(panel, 'proleak-timeline-line')[0], 400);
  press(byClass(panel, 'proleak-timeline-build')[1]);
  assert.deepStrictEqual(sent.map((m) => [m.button, m.value]), [['seek', 450], ['seek', 137]]);
  // It stays as playback goes on, until it is no longer asked for.
  b.set(shown({ seconds: 95 }));
  assert.ok(doc.getElementById('proleak-playback-timeline'));
  press(byClass(doc.getElementById('proleak-playback-bar'), 'proleak-playback-timeline-button')[0]);
  assert.strictEqual(doc.getElementById('proleak-playback-timeline'), null);
});

test('hiding the bar takes it, the pause button and the timeline away', () => {
  const { doc, bar: b } = bar(true);
  b.set(shown());
  press(byClass(doc.getElementById('proleak-playback-bar'), 'proleak-playback-timeline-button')[0]);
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
