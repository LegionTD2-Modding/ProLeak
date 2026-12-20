'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakWaves = require('../waves.js');

function node(tag, className) {
  return {
    tagName: tag.toUpperCase(), className: className || '', id: '', style: {}, attrs: {}, children: [], parentNode: null, textContent: '',
    setAttribute(k, v) { this.attrs[k] = String(v); },
    appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
    // Where the bar draws it: its place in the bar, moved with the bar; a wave's icon, in its
    // container, as far down as the container sets it.
    getBoundingClientRect() {
      if (this.className === 'waves-bar-icon' && this.parentNode) {
        const r = this.parentNode.getBoundingClientRect();
        return Object.assign(r, { top: r.top + (this.parentNode.iconDrop || 0) });
      }
      const moved = this.parentNode ? parseFloat(this.parentNode.style.marginLeft || '0') : 0;
      return { left: 10 * this.index + moved, top: 5, width: 32, height: 32 };
    },
    querySelector(sel) { return sel === 'img.waves-bar-icon' ? this.children.find((c) => c.className === 'waves-bar-icon') || null : null; },
  };
}

const all = (n) => [n].concat(...n.children.map(all));
const texts = (root, cls) => byClass(root, cls).map((n) => n.textContent);
const byClass = (root, cls) => all(root).filter((n) => (' ' + n.className + ' ').indexOf(' ' + cls + ' ') >= 0);

// The game's top bar, drawn by the game's own function from the list it is given.
function page(wave) {
  const body = node('body');
  const masthead = body.appendChild(node('div'));
  masthead.id = 'Masthead';
  const bar = masthead.appendChild(node('div', 'waves-bar '));
  const drawn = [];
  const tips = [];
  const holder = {};
  holder.refreshMastheadWavesBar = function (waves) {
    drawn.push(waves.map((w) => w.waveNumber));
    tips.push(waves.map((w) => w.tooltipText));
    bar.children = [];
    waves.forEach((w, i) => {
      const c = bar.appendChild(node('span', 'waves-bar-icon-container'));
      c.index = i;
      c.iconDrop = holder.iconDrop || 0;
      const pic = c.appendChild(node('img', 'waves-bar-icon'));
      // An icon still loading, which says when it has.
      if (holder.loading) {
        pic.complete = false;
        pic.addEventListener = (name, fn) => { if (name === 'load') { holder.loading.push(fn); } };
      }
    });
  };
  const listeners = {};
  const doc = {
    body,
    createElement: (t) => node(t),
    getElementById: (id) => all(body).find((n) => n.id === id) || null,
    querySelectorAll: (sel) => (sel === '#Masthead .waves-bar .waves-bar-icon-container' ? bar.children.slice() : []),
    addEventListener(name, fn) { listeners[name] = fn; },
  };
  const seeks = [];
  const cheats = [];
  const w = ProLeakWaves.create(doc, holder, (to) => { seeks.push(to); return to !== 21; }, { after: () => {} }, wave, (to) => cheats.push(to));
  return { doc, holder, bar, drawn, tips, listeners, seeks, cheats, w };
}

// The game's icons take their width once loaded: every wave's icon loads, once, as the waves arrive.
test("every wave's icon loads out of sight as the waves arrive, once each", () => {
  const p = page();
  p.w.waves(WAVES);
  p.w.waves(WAVES);
  const box = p.doc.getElementById('proleak-waves-icons');
  assert.ok(box);
  assert.deepStrictEqual(box.children.map((i) => i.attrs.src), WAVES.waves.map((w) => 'hud/img/' + w.icon));
});

// An icon of the open bar still loading: once it loads, the bar is held again where it was.
test('an icon loaded after the bar opened holds the bar again', () => {
  const p = page();
  p.w.watching(true);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  const loads = [];
  p.holder.loading = loads;
  p.listeners.mouseover({ target: p.bar.children[0] });
  assert.strictEqual(loads.length, 21);
  // The layout moves as an icon loads: the bar moves back to keep the wave it kept in place.
  const kept = p.bar.children[2];
  const at = kept.getBoundingClientRect().left;
  kept.index += 3;
  loads[5]();
  assert.strictEqual(kept.getBoundingClientRect().left, at);
});

const WAVES = { waves: Array.from({ length: 21 }, (_, i) => ({ waveNumber: i + 1, icon: 'icons/W' + (i + 1) + '.png', tooltipText: 'Wave ' + (i + 1) })) };
const FIVE = [3, 4, 5, 6, 7].map((n) => ({ waveNumber: n, icon: 'icons/W' + n + '.png', mythiumReceived: -1, tooltipText: '' }));

test('the game shows its five waves until the mouse is on them; then every wave shows, until it leaves', () => {
  const p = page();
  p.w.watching(true);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  assert.deepStrictEqual(p.drawn.pop(), [3, 4, 5, 6, 7]);
  p.listeners.mouseover({ target: p.bar.children[1] });
  assert.strictEqual(p.drawn.pop().length, 21);
  assert.match(p.doc.body.className, /proleak-waves-open/);
  // The game draws its five again while the waves are open: every wave stays.
  p.holder.refreshMastheadWavesBar(FIVE);
  assert.strictEqual(p.drawn.pop().length, 21);
  p.listeners.mouseover({ target: p.doc.body });
  assert.deepStrictEqual(p.drawn.pop(), [3, 4, 5, 6, 7]);
  assert.doesNotMatch(p.doc.body.className, /proleak-waves-open/);
});

test('on a player, every wave shows with a green tick where they cleared, the percent in red where they leaked, and the mythium sent to them along its top', () => {
  const p = page();
  p.w.watching(true);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  p.w.focus(4, { 1: 0, 2: 45, 3: 90 }, { 2: 40, 4: 1250 });
  assert.strictEqual(p.drawn.pop().length, 21);
  const badges = byClass(p.doc.getElementById('proleak-waves-badges'), 'proleak-waves-badge');
  assert.strictEqual(badges.length, 4);
  assert.strictEqual(byClass(badges[0], 'proleak-waves-cleared')[0].attrs.src, 'hud/img/ui/accept-check.png');
  const leaks = byClass(badges[1], 'proleak-waves-leak').concat(byClass(badges[2], 'proleak-waves-leak'));
  assert.deepStrictEqual(leaks.map((l) => l.textContent), ['45%', '90%']);
  assert.deepStrictEqual(badges.map((b) => texts(b, 'proleak-waves-mythium').join()), ['', '40', '', '1.3k']);
  // Wave 3, first of the five shown before, stays where it was: wave 2 is one place to its left.
  assert.strictEqual(badges[1].style.left, '-10px');
  p.w.focus(0, {}, {});
  assert.deepStrictEqual(p.drawn.pop(), [3, 4, 5, 6, 7]);
  assert.strictEqual(p.doc.getElementById('proleak-waves-badges'), null);
});

test('the waves shown before stay where they were as every wave shows, and the bar goes back as it closes', () => {
  const p = page();
  p.w.watching(true);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  const left = (wave) => p.bar.children[p.drawn[p.drawn.length - 1].indexOf(wave)].getBoundingClientRect().left;
  const before = [3, 4, 5, 6, 7].map(left);
  p.listeners.mouseover({ target: p.bar.children[1] });
  assert.strictEqual(p.drawn[p.drawn.length - 1].length, 21);
  assert.deepStrictEqual([3, 4, 5, 6, 7].map(left), before);
  assert.ok(left(1) < before[0] && left(21) > before[4]);
  p.listeners.mouseover({ target: p.doc.body });
  assert.strictEqual(p.bar.style.marginLeft, '');
  assert.deepStrictEqual([3, 4, 5, 6, 7].map(left), before);
});

test('on a player the game draws no mythium of its own on the waves: the badges show theirs above', () => {
  const p = page();
  const lists = [];
  p.holder.refreshMastheadWavesBar = (waves) => lists.push(waves);
  p.w.watching(true);
  p.w.waves(WAVES);
  p.w.focus(4, {}, { 2: 40 });
  const list = lists.pop();
  assert.deepStrictEqual(list.slice(0, 3).map((w) => w.mythiumReceived), [-1, -1, -1]);
  assert.strictEqual(list[1].tooltipText, 'Wave 2');
});

test('Tab shows every wave; a click on a wave goes to its build phase in place of the game ping', () => {
  const p = page();
  p.w.watching(true);
  p.w.waves(WAVES);
  p.w.advanced(true);
  let stopped = 0;
  const click = (i) => p.listeners.mousedown({ button: 0, target: p.bar.children[i].children[0], stopPropagation() { stopped++; }, preventDefault() {} });
  click(4);
  click(20);
  assert.deepStrictEqual(p.seeks, [5, 21]);
  // Wave 21 could not be gone to: the game's own click goes on.
  assert.strictEqual(stopped, 1);
  p.listeners.mousedown({ button: 2, target: p.bar.children[3], stopPropagation() { stopped++; } });
  assert.deepStrictEqual(p.seeks, [5, 21]);
});

test('once the game is no longer watched, the game has its own waves back and clicks are its own', () => {
  const p = page();
  p.w.watching(true);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  p.w.advanced(true);
  p.w.watching(false);
  assert.deepStrictEqual(p.drawn.pop(), [3, 4, 5, 6, 7]);
  p.listeners.mousedown({ button: 0, target: p.bar.children[0], stopPropagation() {} });
  assert.deepStrictEqual(p.seeks, []);
});

test('in debug mode every wave shows under the mouse, and a click on one asks for it in place of the game ping', () => {
  const p = page(() => 5);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  p.listeners.mouseover({ target: p.bar.children[1] });
  assert.deepStrictEqual(p.drawn.pop(), [3, 4, 5, 6, 7]);
  p.w.debug(true);
  p.listeners.mouseover({ target: p.bar.children[1] });
  assert.strictEqual(p.drawn.pop().length, 21);
  let stopped = 0;
  const click = (i, button) => p.listeners.mousedown({ button: button || 0, target: p.bar.children[i].children[0], stopPropagation() { stopped++; }, preventDefault() {} });
  click(8);
  click(4);
  assert.deepStrictEqual([p.cheats, p.seeks, stopped], [[9, 5], [], 2]);
  // A right click locks the wave or unlocks it, in place of the game's ping; a middle click is the game's.
  click(2, 2);
  assert.deepStrictEqual([p.cheats, stopped], [[9, 5, 'lock'], 3]);
  click(2, 1);
  assert.deepStrictEqual([p.cheats, stopped], [[9, 5, 'lock'], 3]);
  p.listeners.mouseover({ target: p.doc.body });
  assert.deepStrictEqual(p.drawn.pop(), [3, 4, 5, 6, 7]);
});

test('in debug mode the game padlock sits on the current wave while it is locked', () => {
  const p = page(() => 5);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  const locks = () => byClass(p.doc.body, 'proleak-waves-lock').map((n) => [n.attrs.src, n.parentNode.style.left]);
  p.w.debug(true, false);
  assert.deepStrictEqual(locks(), []);
  p.w.debug(true, true);
  // Wave 5, the third of the game's five.
  assert.deepStrictEqual(locks(), [['hud/img/small-icons/lock.png', '20px']]);
  // Open, every wave shows and the padlock stays on wave 5.
  p.listeners.mouseover({ target: p.bar.children[1] });
  assert.deepStrictEqual(locks().map((l) => l[0]), ['hud/img/small-icons/lock.png']);
  assert.strictEqual(byClass(p.doc.body, 'proleak-waves-lock')[0].parentNode.style.left, p.bar.children[4].getBoundingClientRect().left + 'px');
  p.w.debug(true, false);
  assert.deepStrictEqual(locks(), []);
  // Debug mode off takes the lock with it.
  p.w.debug(true, true);
  p.w.debug(false, true);
  assert.deepStrictEqual(locks(), []);
});

test('out of debug mode, in a game not watched, the game keeps its waves and their clicks', () => {
  const p = page(() => 5);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  p.w.debug(true);
  p.w.debug(false);
  p.listeners.mouseover({ target: p.bar.children[1] });
  assert.deepStrictEqual(p.drawn.pop(), [3, 4, 5, 6, 7]);
  let stopped = 0;
  p.listeners.mousedown({ button: 0, target: p.bar.children[1].children[0], stopPropagation() { stopped++; }, preventDefault() {} });
  p.listeners.mousedown({ button: 2, target: p.bar.children[1].children[0], stopPropagation() { stopped++; }, preventDefault() {} });
  assert.deepStrictEqual([p.cheats, stopped], [[], 0]);
});

test('a watched game in debug mode keeps the watching clicks: a wave is gone to, never asked for', () => {
  const p = page(() => 5);
  p.w.watching(true);
  p.w.debug(true);
  p.w.waves(WAVES);
  p.w.advanced(true);
  p.listeners.mousedown({ button: 0, target: p.bar.children[4].children[0], stopPropagation() {}, preventDefault() {} });
  assert.deepStrictEqual([p.seeks, p.cheats], [[5], []]);
});

test('a plugin shows every wave in a game it plays, and puts its texts on waves, each plugin on its own line', () => {
  const p = page();
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  assert.deepStrictEqual(p.drawn.pop(), [3, 4, 5, 6, 7]);
  p.w.set({ id: 'tally/waves', expanded: true, labels: {} });
  assert.strictEqual(p.drawn.pop().length, 21);
  p.w.set({ id: 'tally/waves', expanded: false, labels: { 4: '+120', 99: 'x', abc: 'y' }, color: '#33ff33' });
  assert.deepStrictEqual(p.drawn.pop(), [3, 4, 5, 6, 7]);
  p.w.set({ id: 'coach/waves', expanded: false, labels: { 4: '<b>ok</b>' }, color: 'red; x' });
  const badges = byClass(p.doc.getElementById('proleak-waves-badges'), 'proleak-waves-badge');
  assert.strictEqual(badges.length, 1);
  const lines = byClass(badges[0], 'proleak-waves-label');
  assert.deepStrictEqual(lines.map((l) => l.textContent), ['<b>ok</b>', '+120']);
  assert.deepStrictEqual(lines.map((l) => l.style.color), [undefined, '#33ff33']);
  p.w.set({ id: 'tally/waves', expanded: false, labels: {} });
  p.w.set({ id: 'coach/waves', expanded: false, labels: {} });
  assert.strictEqual(p.doc.getElementById('proleak-waves-badges'), null);
});

test('leaving the game ends every plugin\'s wish: the game has its five waves back, with no text', () => {
  const p = page();
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  p.w.set({ id: 'a/waves', expanded: true, labels: { 3: 'x' } });
  assert.strictEqual(p.drawn[p.drawn.length - 1].length, 21);
  const drawn = p.drawn.length;
  p.w.waves({ waves: [] });
  assert.strictEqual(p.drawn.length, drawn + 1);
  assert.deepStrictEqual(p.drawn.pop(), [3, 4, 5, 6, 7]);
  assert.strictEqual(p.doc.getElementById('proleak-waves-badges'), null);
});

test('the waves the open bar adds to the game\'s five are marked, for autotab to fade them', () => {
  const p = page();
  p.w.watching(true);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  p.w.advanced(true);
  const extras = () => p.bar.children.map((c, i) => (/\bproleak-waves-extra\b/.test(c.className) ? i + 1 : 0)).filter((n) => n);
  assert.deepStrictEqual(extras(), [1, 2, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21]);
  p.w.advanced(false);
  assert.deepStrictEqual(extras(), []);
});

test('the waves Tab adds take the opacity autotab fades them to; the game\'s own five keep theirs', () => {
  const p = page();
  p.w.watching(true);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  p.w.advanced(true);
  p.w.fade(0.5);
  assert.deepStrictEqual([p.bar.children[0].style.opacity, p.bar.children[4].style.opacity], ['0.5', '']);
  p.w.fade(1);
  assert.strictEqual(p.bar.children[0].style.opacity, '1');
});

const gameFive = (at) => Array.from({ length: Math.min(21, Math.max(1, at - 2) + 4) - Math.max(1, at - 2) + 1 }, (_, i) => Math.max(1, at - 2) + i)
  .map((n) => ({ waveNumber: n, icon: 'icons/W' + n + '.png', mythiumReceived: -1, tooltipText: '' }));

test('while watching, the bar keeps its five places to the end: the places past wave 21 stay empty, unseen', () => {
  let at = 20;
  const p = page(() => at);
  p.w.watching(true);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(gameFive(at));
  // The game gives 18 to 21; the bar keeps 18 to 21 in the first four places and leaves the fifth empty.
  assert.deepStrictEqual(p.drawn.pop().slice(0, 4), [18, 19, 20, 21]);
  assert.strictEqual(p.bar.children.length, 5);
  assert.deepStrictEqual(p.bar.children.map((c) => c.style.visibility), ['', '', '', '', 'hidden']);
  at = 21;
  p.holder.refreshMastheadWavesBar(gameFive(at));
  assert.deepStrictEqual(p.bar.children.map((c) => c.style.visibility), ['', '', '', 'hidden', 'hidden']);
  // A click on an empty place goes nowhere.
  let stopped = 0;
  p.listeners.mousedown({ target: p.bar.children[4], which: 1, stopPropagation() { stopped++; } });
  assert.deepStrictEqual([p.seeks, stopped], [[], 1]);
});

test('a replay shows every sudden death as a wave 21 from the start; the one playing is the current wave', () => {
  const p = page(() => 21);
  p.w.watching(true);
  p.w.waves(WAVES);
  p.w.suddenDeath(1, 3);
  p.holder.refreshMastheadWavesBar(gameFive(21));
  // Wave 20, wave 21 played, the first sudden death (current), then the two to come.
  assert.deepStrictEqual(p.drawn.pop(), [20, 20, 21, 22, 22]);
  assert.deepStrictEqual(p.bar.children.map((c) => c.style.visibility), ['', '', '', '', '']);
  // Every wave on the mouse: the 21 waves and the three sudden deaths.
  p.listeners.mouseover({ target: p.bar.children[1] });
  assert.strictEqual(p.drawn.pop().length, 24);
  // A sudden death's wave goes nowhere on a click.
  p.listeners.mousedown({ target: p.bar.children[22], which: 1, stopPropagation() {} });
  assert.deepStrictEqual(p.seeks, []);
});

// The game's header counts on through the sudden deaths (wave 22, 23): each one's tooltip names
// it so, the rest of it wave 21's, whose units it sends.
test('each sudden death\'s tooltip names it as the header counts on: wave 22, 23, 24', () => {
  const p = page(() => 21);
  p.w.watching(true);
  const styled = { waveNumber: 21, icon: 'icons/W21.png', tooltipText: '<span style="color:#ff2121">Wave 21</span><br>21 per spawn' };
  p.w.waves({ waves: WAVES.waves.slice(0, 20).concat([styled]) });
  p.w.suddenDeath(1, 3);
  p.holder.refreshMastheadWavesBar(gameFive(21));
  p.listeners.mouseover({ target: p.bar.children[1] });
  assert.deepStrictEqual(p.tips.pop().slice(19), ['Wave 20', styled.tooltipText,
    '<span style="color:#ff2121">Wave 22</span><br>21 per spawn', '<span style="color:#ff2121">Wave 23</span><br>21 per spawn',
    '<span style="color:#ff2121">Wave 24</span><br>21 per spawn']);
});

test('a game watched live adds a wave 21 as each sudden death comes', () => {
  const p = page(() => 21);
  p.w.watching(true);
  p.w.waves(WAVES);
  p.w.suddenDeath(0, null);
  p.holder.refreshMastheadWavesBar(gameFive(21));
  assert.deepStrictEqual(p.drawn.pop().slice(0, 3), [19, 20, 21]);
  p.w.suddenDeath(1, null);
  // Wave 20, wave 21 played, the sudden death playing; nothing known after it yet.
  assert.deepStrictEqual(p.drawn.pop().slice(0, 3), [20, 20, 21]);
  assert.deepStrictEqual(p.bar.children.map((c) => c.style.visibility), ['', '', '', 'hidden', 'hidden']);
});

test('a wave\'s badges stand inside its icon: the mythium with its top on the icon\'s top, the tick and the percent raised off its foot', () => {
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const rule = (cls) => css.match(new RegExp('\\.' + cls + ' \\{[^}]*\\}'))[0];
  assert.match(rule('proleak-waves-mythium'), /top: 0;/);
  assert.doesNotMatch(rule('proleak-waves-mythium'), /bottom: 100%/);
  assert.match(rule('proleak-waves-cleared'), /bottom: 0.3125rem;/);
  assert.match(rule('proleak-waves-leak'), /bottom: 0.375rem;/);
});

test('the waves\' badges, signals, timer types and tooltip chart scale with the game\'s HUD: their sizes are in rem', () => {
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const rules = css.split('\n').filter((l) => /^\.proleak-(waves?|wave-vote|wave-signal|wave-notice|wave-timer|wave-type)/.test(l));
  assert.ok(rules.length > 30);
  // Hairlines and the icon row kept off screen stay in px.
  const fixed = rules.join('\n').match(/-?\d+(\.\d+)?px/g).filter((v) => !['1px', '-1px', '-10000px'].includes(v));
  assert.deepStrictEqual(fixed, []);
});

test('a wave\'s badges lie on its icon, where its container holds more than the icon', () => {
  const p = page();
  // The game's container sets its icon 4 pixels down.
  p.holder.iconDrop = 4;
  p.w.watching(true);
  p.w.waves(WAVES);
  p.holder.refreshMastheadWavesBar(FIVE);
  p.w.focus(4, { 1: 0 }, { 1: 40 });
  const badge = byClass(p.doc.getElementById('proleak-waves-badges'), 'proleak-waves-badge')[0];
  assert.deepStrictEqual([badge.style.top, badge.style.height], ['9px', '32px']);
});
