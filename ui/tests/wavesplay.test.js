'use strict';
// The top bar's waves in a game played: signals to the team, the wave they lead to, the types
// beside the timer and in the tooltips, and the wave the mouse is on.
const test = require('node:test');
const assert = require('node:assert');
const ProLeakWaves = require('../waves.js');
const ProLeakWaveVotes = require('../wavevotes.js');
const ProLeakWaveTypes = require('../wavetypes.js');

function node(tag) {
  return {
    tagName: tag.toUpperCase(), className: '', id: '', style: {}, attrs: {}, children: [], parentNode: null, textContent: '',
    setAttribute(k, v) { this.attrs[k] = String(v); },
    appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
    get firstChild() { return this.children[0] || null; },
    getBoundingClientRect() { return { left: 40 * (this.parentNode && this.parentNode.index || this.index || 0), top: 5, width: 32, height: 32 }; },
    querySelector(sel) { return sel === 'img.waves-bar-icon' ? this.children.find((c) => c.className === 'waves-bar-icon') || null : null; },
  };
}

const all = (n) => [n].concat(...n.children.map(all));
const byClass = (root, cls) => all(root).filter((n) => (' ' + n.className + ' ').indexOf(' ' + cls + ' ') >= 0);

const LINES = "<img class='tooltip-icon' src='hud/img/icons/Impact.png' /> Impact<br /><img class='tooltip-icon' src='hud/img/icons/Arcane.png' /> Arcane";
const TYPES = {
  attack: 'Impact', armor: 'Arcane', lines: LINES,
  against: [{ type: 'Impact', percent: 15 }, { type: 'Pierce', percent: 15 }, { type: 'Pure', percent: 0 }, { type: 'Magic', percent: -25 }],
  under: [{ type: 'Swift', percent: 20 }, { type: 'Natural', percent: 10 }, { type: 'Immaterial', percent: 0 }, { type: 'Fortified', percent: -15 }, { type: 'Arcane', percent: -15 }],
};
const tooltip = (n) => 'Wave ' + n + '<br />Name<br /><br />' + LINES + '<br />250 Range';
const WAVES = { waves: Array.from({ length: 21 }, (_, i) => ({ waveNumber: i + 1, icon: 'icons/W' + (i + 1) + '.png', tooltipText: tooltip(i + 1), types: TYPES })) };
const five = (from) => [0, 1, 2, 3, 4].map((i) => ({ waveNumber: from + i, icon: 'icons/W' + (from + i) + '.png', mythiumReceived: -1, tooltipText: tooltip(from + i) }));
const LOOKS = { signals: true, hover: true, timer: true, chart: true, next: 5 };

// The game at wave 5: its bar shows waves 3 to 7.
function page() {
  const body = node('body');
  const bar = body.appendChild(node('div'));
  bar.className = 'waves-bar ';
  const panel = body.appendChild(node('div'));
  panel.className = 'waves-shield';
  const drawn = [];
  const holder = {
    refreshMastheadWavesBar(waves) {
      drawn.push(waves);
      bar.children = [];
      waves.forEach((w, i) => {
        const c = bar.appendChild(node('span'));
        c.className = 'waves-bar-icon-container';
        c.index = i;
        c.appendChild(node('img')).className = 'waves-bar-icon';
      });
    },
  };
  const listeners = {};
  const doc = {
    body,
    createElement: node,
    getElementById: (id) => all(body).find((n) => n.id === id) || null,
    querySelectorAll: (sel) => (sel === '#Masthead .waves-bar .waves-bar-icon-container' ? bar.children.slice() : []),
    querySelector: (sel) => (sel === '#Masthead .Wave .waves-shield' ? panel : null),
    addEventListener(name, fn) { listeners[name] = fn; },
  };
  const redraws = [];
  const redraw = { after: (names, fn) => redraws.push(fn) };
  const draw = (time) => redraws.forEach((fn) => fn({ state: { time } }));
  const signals = [];
  const hovers = [];
  const cheats = [];
  const timers = [];
  const w = ProLeakWaves.create(doc, holder, () => true, redraw, () => 5, (to) => cheats.push(to), {
    signal: (name, wave) => signals.push([name, wave]),
    hover: (wave) => hovers.push(wave),
    types: ProLeakWaveTypes.create(doc, redraw, () => 5),
    votes: ProLeakWaveVotes,
    later: (fn) => timers.push(fn),
  });
  w.waves(WAVES);
  holder.refreshMastheadWavesBar(five(3));
  const numbers = () => drawn[drawn.length - 1].map((x) => x.waveNumber);
  const click = (index, which) => {
    const e = { target: bar.children[index].children[0], which, stopped: false, stopPropagation() { this.stopped = true; }, preventDefault() {} };
    listeners.mousedown(e);
    return e.stopped;
  };
  return { doc, body, bar, panel, holder, drawn, numbers, listeners, draw, signals, hovers, cheats, timers, click, w };
}

const mark = (p, signal) => p.doc.getElementById('proleak-wave-vote-mark-' + signal);
const notices = (p) => byClass(p.body, 'proleak-wave-notice');
const vote = (wave, signal, votes, announce) => ({ wave, signal, votes: votes || 1, announce: !!announce });

test('a click on a wave to come signals it to the team, in place of the game\'s ping', () => {
  const p = page();
  p.w.looks(LOOKS);
  assert.deepStrictEqual([p.click(2, 1), p.click(3, 3), p.click(4, 2)], [true, true, true]);
  assert.deepStrictEqual(p.signals, [['send', 5], ['expect', 6], ['save', 7]]);
});

test('a wave already fought, and every wave with the signals off, keep the game\'s ping', () => {
  const p = page();
  p.w.looks(LOOKS);
  assert.strictEqual(p.click(1, 1), false);
  p.w.looks(Object.assign({}, LOOKS, { signals: false, next: 0 }));
  assert.strictEqual(p.click(3, 1), false);
  assert.deepStrictEqual(p.signals, []);
});

test('in debug mode a click sets the wave and signals nothing', () => {
  const p = page();
  p.w.looks(Object.assign({}, LOOKS, { signals: false, next: 0 }));
  p.w.debug(true, false);
  assert.strictEqual(p.click(3, 1), true);
  assert.deepStrictEqual(p.cheats, [6]);
  assert.deepStrictEqual(p.signals, []);
});

test('every wave shows while the mouse is on them, and ProLeak hears which one it is on', () => {
  const p = page();
  p.w.looks(LOOKS);
  p.listeners.mouseover({ target: p.bar.children[3].children[0] });
  assert.strictEqual(p.numbers().length, 21);
  // The mouse was on wave 6 of the five; the open bar has wave 12 twelfth.
  p.listeners.mouseover({ target: p.bar.children[11].children[0] });
  p.listeners.mouseover({ target: p.bar });
  p.listeners.mouseover({ target: p.body });
  assert.deepStrictEqual(p.hovers, [6, 12, 0]);
  assert.deepStrictEqual(p.numbers(), [3, 4, 5, 6, 7]);
});

test('with the signals and the hovered fighter off, the bar stays the game\'s own', () => {
  const p = page();
  p.w.looks(Object.assign({}, LOOKS, { signals: false, hover: false, next: 0 }));
  p.listeners.mouseover({ target: p.bar.children[3].children[0] });
  assert.deepStrictEqual(p.numbers(), [3, 4, 5, 6, 7]);
  assert.deepStrictEqual(p.hovers, []);
});

test('the wave the signals lead to is marked with its signal, over its icon', () => {
  const p = page();
  p.w.looks(LOOKS);
  p.w.vote({ votes: [vote(6, 'expect', 2)] });
  const m = mark(p, 'expect');
  assert.match(m.className, /proleak-wave-vote-expect proleak-wave-vote-0of1/);
  assert.strictEqual(m.style.left, '120px');
  assert.match(byClass(m, 'proleak-wave-signal-icon')[0].style.backgroundImage, /^url\("hud\/img\/ui\/defense_wht\.png"\)/);
  assert.strictEqual(byClass(m, 'proleak-wave-vote-count')[0].textContent, '2');
  assert.strictEqual(notices(p).length, 0);
  p.w.vote({ votes: [] });
  assert.strictEqual(mark(p, 'expect'), null);
});

test('a send, a send to expect and saving are marked at once, each on its wave', () => {
  const p = page();
  p.w.looks(LOOKS);
  p.w.vote({ votes: [vote(5, 'save'), vote(6, 'send'), vote(7, 'expect')] });
  assert.deepStrictEqual(['save', 'send', 'expect'].map((s) => mark(p, s).style.left), ['80px', '120px', '160px']);
  // One moving leaves the others as they are.
  const save = mark(p, 'save');
  const send = mark(p, 'send');
  p.w.vote({ votes: [vote(5, 'save'), vote(7, 'send'), vote(7, 'expect')] });
  assert.strictEqual(mark(p, 'save'), save);
  assert.notStrictEqual(mark(p, 'send'), send);
  assert.strictEqual(byClass(p.body, 'proleak-wave-vote').length, 3);
});

test('signals on one wave share it, the most voted first', () => {
  const p = page();
  p.w.looks(LOOKS);
  p.w.vote({ votes: [vote(6, 'save', 2), vote(6, 'send')] });
  assert.match(mark(p, 'save').className, /proleak-wave-vote-0of2/);
  assert.match(mark(p, 'send').className, /proleak-wave-vote-1of2/);
  p.w.vote({ votes: [vote(6, 'send')] });
  assert.match(mark(p, 'send').className, /proleak-wave-vote-0of1/);
});

test('the mark follows its wave without playing its animation again', () => {
  const p = page();
  p.w.looks(LOOKS);
  p.w.vote({ votes: [vote(6, 'send')] });
  const first = mark(p, 'send');
  p.holder.refreshMastheadWavesBar(five(4));
  p.draw(20);
  assert.strictEqual(mark(p, 'send'), first);
  assert.strictEqual(first.style.left, '80px');
  // A further vote draws it again, so it catches the eye.
  p.w.vote({ votes: [vote(6, 'send', 2)] });
  assert.notStrictEqual(mark(p, 'send'), first);
});

test('the marked waves past the game\'s five take further places until the bar reaches them', () => {
  const p = page();
  p.w.looks(LOOKS);
  p.w.vote({ votes: [vote(9, 'expect'), vote(12, 'save'), vote(12, 'send')] });
  assert.deepStrictEqual(p.numbers(), [3, 4, 5, 6, 7, 9, 12]);
  assert.match(p.body.className, /proleak-waves-far/);
  assert.deepStrictEqual(['expect', 'save', 'send'].map((s) => mark(p, s).style.left), ['200px', '240px', '240px']);
  p.holder.refreshMastheadWavesBar(five(8));
  assert.deepStrictEqual(p.numbers(), [8, 9, 10, 11, 12]);
  assert.doesNotMatch(p.body.className, /proleak-waves-far/);
  assert.strictEqual(mark(p, 'save').style.left, '160px');
});

test('the signal of the wave being built for shows in full, then leaves', () => {
  const texts = { send: 'Your team wants to send', expect: 'Your team wants to prepare to receive a send', save: 'Your team wants to save' };
  Object.keys(texts).forEach((signal) => {
    const p = page();
    p.w.vote({ votes: [vote(5, signal, 1, true)] });
    assert.strictEqual(byClass(notices(p)[0], 'proleak-wave-notice-text')[0].textContent, texts[signal]);
    assert.strictEqual(byClass(notices(p)[0], 'proleak-wave-signal-icon').length, 1);
    p.timers[0]();
    assert.strictEqual(notices(p).length, 0);
  });
});

test('two signals told at once show one under the other, each for its own time', () => {
  const p = page();
  p.w.vote({ votes: [vote(5, 'send', 1, true)] });
  p.w.vote({ votes: [vote(5, 'save', 1, true), vote(5, 'send')] });
  assert.strictEqual(notices(p).length, 2);
  p.timers[0]();
  assert.deepStrictEqual(notices(p).map((n) => /vote-(\w+)/.exec(n.className)[1]), ['save']);
});

test('a menu over the game hides the mark, which is back with the game', () => {
  const p = page();
  p.w.vote({ votes: [vote(6, 'send')] });
  const first = mark(p, 'send');
  p.w.waves({ waves: [] });
  assert.strictEqual(first.style.display, 'none');
  p.w.waves(WAVES);
  assert.strictEqual(mark(p, 'send'), first);
  assert.strictEqual(first.style.display, '');
});

test('no vote left takes the marks and the notices away', () => {
  const p = page();
  p.w.vote({ votes: [vote(5, 'send', 1, true), vote(6, 'save')] });
  p.w.vote({ votes: [] });
  assert.strictEqual(byClass(p.body, 'proleak-wave-vote').length, 0);
  assert.strictEqual(notices(p).length, 0);
});

test('the coming wave\'s types stand beside the running timer, once, and leave with it', () => {
  const p = page();
  p.w.looks(LOOKS);
  p.draw(30);
  p.draw(29);
  assert.strictEqual(p.panel.children.length, 1);
  assert.deepStrictEqual(p.panel.children[0].children.map((i) => [i.className, i.attrs.src]), [
    ['proleak-wave-timer-attack', 'hud/img/icons/Impact.png'], ['proleak-wave-timer-armor', 'hud/img/icons/Arcane.png']]);
  p.draw(0);
  assert.strictEqual(p.panel.children.length, 0);
  p.draw(30);
  p.w.looks(Object.assign({}, LOOKS, { timer: false }));
  assert.strictEqual(p.panel.children.length, 0);
});

test('a wave\'s tooltip shows its chart of types in place of their two lines', () => {
  const p = page();
  p.w.looks(LOOKS);
  const text = p.drawn[p.drawn.length - 1][0].tooltipText;
  assert.ok(text.startsWith('Wave 3<br />Name<br /><br /><div class=\'proleak-wave-types\'>'));
  assert.ok(text.endsWith('</div>250 Range'));
  assert.ok(text.indexOf(LINES) < 0);
  const types = [...text.matchAll(/proleak-wave-type-(good|even|bad)'>(.*?)<\/span><\/?/g)].map((m) => m[1]);
  assert.deepStrictEqual(types, ['good', 'good', 'even', 'bad', 'good', 'good', 'even', 'bad', 'bad']);
  assert.deepStrictEqual([...text.matchAll(/percent'>(\d+)</g)].map((m) => Number(m[1])), [15, 15, 0, 25, 20, 10, 0, 15, 15]);
  p.w.looks(Object.assign({}, LOOKS, { chart: false }));
  assert.strictEqual(p.drawn[p.drawn.length - 1][0].tooltipText, tooltip(3));
});

test('a tooltip without the two lines, or a wave without types, stays as the game has it', () => {
  const p = page();
  const other = five(3).map((w) => Object.assign(w, { tooltipText: 'Wave ' + w.waveNumber }));
  p.w.looks(LOOKS);
  p.holder.refreshMastheadWavesBar(other);
  assert.strictEqual(p.drawn[p.drawn.length - 1][0].tooltipText, 'Wave 3');
});
