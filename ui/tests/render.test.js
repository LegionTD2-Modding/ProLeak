'use strict';
const test = require('node:test');
const assert = require('node:assert');
const { page } = require('../render.js');

// Minimal React stand-in: elements are plain objects a test can walk.
const React = {
  createElement(type, props, ...children) {
    return { type, props: props || {}, children: children.flat().filter((c) => c !== null && c !== undefined && c !== false) };
  },
};
function find(el, pred) {
  if (!el || typeof el !== 'object') return null;
  if (pred(el)) return el;
  for (const c of el.children || []) { const f = find(c, pred); if (f) return f; }
  return null;
}

test('a button uses the game component when it exists', () => {
  const Std = function Std() {};
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'button', wid: 'a.b/p/1', props: { label: 'Go', style: 'standard' } } },
    (m) => sent.push(m), React, { StandardMenuButton: Std });
  const btn = find(el, (e) => e.type === Std);
  assert.ok(btn);
  assert.strictEqual(btn.props.displayName, 'Go');
  btn.props.behavior();
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'a.b/p', wid: 'a.b/p/1', kind: 'click' }]);
});

test('a button falls back to ProLeak markup without the game component', () => {
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'button', wid: 'a.b/p/1', props: { label: 'Go' } } },
    (m) => sent.push(m), React, {});
  const btn = find(el, (e) => e.props && e.props.className && e.props.className.indexOf('proleak-button') >= 0);
  btn.props.onClick();
  assert.strictEqual(sent.length, 1);
});

function press(el, which) { el.props.onMouseDown({ nativeEvent: { which: which || 1 } }); }
const field = (cls) => (e) => e.props && typeof e.props.className === 'string' && e.props.className.split(' ').indexOf(cls) >= 0;

test('the page uses the game options layout and leaves the title to the game frame', () => {
  const el = page({ id: 'a.b/p', title: 'Smoke check', tree: { type: 'column', wid: 'a.b/p/0', props: {}, children: [
    { type: 'text', wid: 'a.b/p/1', props: { text: 'hello' } }] } }, () => {}, React, {});
  assert.strictEqual(el.type, 'ul');
  assert.ok(field('options-container')(el));
  assert.ok(!find(el, (e) => e.children && e.children[0] === 'Smoke check'));
});

test('a toggle is a game toggle button that flips its value', () => {
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'toggle', wid: 'a.b/p/2', props: { label: 'Hints', value: true } } },
    (m) => sent.push(m), React, {});
  assert.ok(find(el, (e) => field('description')(e) && e.children[0] === 'Hints'));
  const btn = find(el, field('toggle-button'));
  assert.deepStrictEqual(btn.children, ['On']);
  press(btn);
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'a.b/p', wid: 'a.b/p/2', kind: 'change', value: false }]);
});

test('tabs show the first tab and switch locally', () => {
  const pg = { id: 'a.b/p', title: 'T', tree: { type: 'tabs', wid: 'a.b/p/3', props: {}, children: [
    { type: 'tab', wid: 'a.b/p/4', props: { label: 'One' }, children: [{ type: 'text', wid: 'a.b/p/5', props: { text: 'first' } }] },
    { type: 'tab', wid: 'a.b/p/6', props: { label: 'Two' }, children: [{ type: 'text', wid: 'a.b/p/7', props: { text: 'second' } }] },
  ] } };
  let redraws = 0;
  pg.redraw = () => { redraws++; };
  let el = page(pg, () => {}, React, {});
  assert.ok(find(el, (e) => e.children && e.children[0] === 'first'));
  assert.ok(!find(el, (e) => e.children && e.children[0] === 'second'));
  find(el, (e) => e.props && e.props['data-tab'] === 1).props.onClick();
  assert.strictEqual(redraws, 1);
  el = page(pg, () => {}, React, {});
  assert.ok(find(el, (e) => e.children && e.children[0] === 'second'));
});

test('an unavailable tab is greyed out with its tooltip and never opens', () => {
  const pg = { id: 'core/mods', title: 'Mods', tree: { type: 'tabs', wid: 'core/mods/1', props: {}, children: [
    { type: 'tab', wid: 'core/mods/2', props: { label: 'Mods' }, children: [{ type: 'text', wid: 'core/mods/3', props: { text: 'mods' } }] },
    { type: 'tab', wid: 'core/mods/4', props: { label: 'Multiplayer', unavailable: 'Coming soon' },
      children: [{ type: 'text', wid: 'core/mods/5', props: { text: 'friends' } }] },
  ] } };
  pg.redraw = () => {};
  pg.tabs = { tabs0: 'Multiplayer' };
  const el = page(pg, () => {}, React, {});
  const soon = find(el, (e) => e.props && e.props['data-tab'] === 1);
  assert.strictEqual(soon.props.className, 'proleak-tab proleak-tab-unavailable simple-tooltip');
  assert.strictEqual(soon.props.onClick, undefined);
  assert.ok(find(soon, (e) => e.props && e.props.className === 'tooltiptext' && e.children[0] === 'Coming soon'));
  assert.ok(find(el, (e) => e.children && e.children[0] === 'mods'));
  assert.ok(!find(el, (e) => e.children && e.children[0] === 'friends'));
});

test('a logo tab is the logo layers at the end of the bar, its label its tooltip', () => {
  global.ProLeakLogo = require('../logo.js');
  const pg = { id: 'core/mods', title: 'Mods', tree: { type: 'tabs', wid: 'core/mods/1', props: {}, children: [
    { type: 'tab', wid: 'core/mods/2', props: { label: 'Mods' }, children: [{ type: 'text', wid: 'core/mods/3', props: { text: 'mods' } }] },
    { type: 'tab', wid: 'core/mods/4', props: { label: 'About', logo: true }, children: [{ type: 'text', wid: 'core/mods/5', props: { text: 'about' } }] },
  ] } };
  pg.redraw = () => {};
  let el = page(pg, () => {}, React, {});
  const logo = find(el, (e) => e.props && e.props['data-tab'] === 1);
  assert.deepStrictEqual([logo.props.className, logo.props.title], ['proleak-tab proleak-tab-logo', 'About']);
  const box = logo.children[0];
  assert.strictEqual(box.props.className, 'proleak-tab-logo-box');
  assert.deepStrictEqual(box.children.map((i) => [i.props.src, i.props['data-part']]), [['proleak/logo-base.svg', 'base'],
    ['proleak/logo-a.svg', 'a'], ['proleak/logo-b.svg', 'b'], ['proleak/logo-c.svg', 'c']]);
  logo.props.onClick();
  el = page(pg, () => {}, React, {});
  assert.ok(find(el, (e) => e.children && e.children[0] === 'about'));
  delete global.ProLeakLogo;
});

test('the logo widget is the whole logo, its layers stacked', () => {
  global.ProLeakLogo = require('../logo.js');
  const el = page({ id: 'core/mods', title: 'Mods', tree: { type: 'logo', wid: 'core/mods/9', props: {} } }, () => {}, React, {});
  const box = find(el, (e) => e.props && e.props.className === 'proleak-about-logo');
  assert.deepStrictEqual(box.children.map((i) => [i.props.src, i.props['data-part']]), [['proleak/logo-base.svg', 'base'],
    ['proleak/logo-a.svg', 'a'], ['proleak/logo-b.svg', 'b'], ['proleak/logo-c.svg', 'c']]);
  delete global.ProLeakLogo;
});

test('unknown widget types render as a visible error, never throw', () => {
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'marquee', wid: 'a.b/p/1', props: {} } }, () => {}, React, {});
  assert.ok(find(el, (e) => e.props && e.props.className === 'proleak-error'));
});

test('a group is one framed row and a small button is a compact game button', () => {
  const sent = [];
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'group', wid: 'a.b/p/1', props: {}, children: [
    { type: 'button', wid: 'a.b/p/2', props: { label: 'Reload', style: 'small' } }] } },
  (m) => sent.push(m), React, { StandardMenuButton: function Std() {} });
  const group = find(el, field('proleak-group'));
  assert.strictEqual(group.type, 'li');
  const btn = find(group, field('proleak-small'));
  assert.ok(field('button')(btn));
  btn.props.onMouseDown({ nativeEvent: { which: 1 } });
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'a.b/p', wid: 'a.b/p/2', kind: 'click' }]);
});

test('an entry with an icon shows it framed on its left, and an empty frame without one', () => {
  const tree = (icon) => ({ type: 'group', wid: 'a.b/p/1', props: { icon }, children: [
    { type: 'heading', wid: 'a.b/p/2', props: { text: 'Unit view' } }] });
  const el = page({ id: 'a.b/p', title: 'T', tree: tree('proleak/icons/a/icon.png') }, () => {}, React, {});
  const group = find(el, field('proleak-group-with-icon'));
  assert.strictEqual(group.children[0].type, 'img');
  assert.strictEqual(group.children[0].props.src, 'proleak/icons/a/icon.png');
  assert.ok(find(group.children[1], field('proleak-heading')), 'the entry itself sits beside the icon');
  const empty = find(page({ id: 'a.b/p', title: 'T', tree: tree('') }, () => {}, React, {}), field('proleak-group-with-icon'));
  assert.strictEqual(empty.children[0].type, 'div');
  assert.strictEqual(find(page({ id: 'a.b/p', title: 'T', tree: { type: 'group', wid: 'x', props: {}, children: [] } }, () => {}, React, {}),
    field('proleak-group-with-icon')), null);
});

test('the color plane and hue strip pick a color, sent once on release', () => {
  const sent = [];
  const pg = { id: 'a.b/p', title: 'T', tree: { type: 'color', wid: 'a.b/p/1',
    props: { label: 'Tag', value: '#ff0000' } } };
  let redraws = 0;
  pg.redraw = () => { redraws++; };
  const box = { getBoundingClientRect: () => ({ left: 0, top: 0, width: 100, height: 100 }) };
  const at = (x, y) => ({ clientX: x, clientY: y, currentTarget: box, nativeEvent: { which: 1 } });
  pg.popup = 'a.b/p/1';
  let el = page(pg, (m) => sent.push(m), React, {});
  const plane = find(el, field('proleak-sv-hit'));
  plane.props.onMouseDown(at(50, 0));
  plane.props.onMouseMove(at(50, 0));
  assert.deepStrictEqual(sent, []);                 // dragging only previews
  assert.ok(redraws >= 1);
  el = page(pg, (m) => sent.push(m), React, {});
  assert.ok(find(el, (e) => field('proleak-color-preview')(e) && e.props.style.background === '#ff8080'));
  find(el, field('proleak-sv-hit')).props.onMouseUp(at(50, 0));
  assert.deepStrictEqual(sent.map((m) => m.value), ['#ff8080']);

  pg.colors = {};                                    // a fresh picker on #ff0000
  pg.popup = 'a.b/p/1';
  el = page(pg, (m) => sent.push(m), React, {});
  const hue = find(el, field('proleak-hue-hit'));
  hue.props.onMouseDown(at(100 / 3, 5));
  hue.props.onMouseUp(at(100 / 3, 5));
  assert.strictEqual(sent[sent.length - 1].value, '#00ff00');
});

test('a heading badge sits beside the title with its tone', () => {
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'heading', wid: 'a.b/p/1',
    props: { text: 'Smoke 0.1.0', badge: 'Loaded', tone: 'good' } } }, () => {}, React, {});
  const h1 = find(el, field('proleak-heading'));
  assert.strictEqual(h1.children[0], 'Smoke 0.1.0');
  const badge = find(h1, field('proleak-badge'));
  assert.deepStrictEqual(badge.children, ['Loaded']);
  assert.ok(field('proleak-badge-good')(badge));
});

test('a heading without a badge is plain text', () => {
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'heading', wid: 'a.b/p/1', props: { text: 'Plain' } } },
    () => {}, React, {});
  const h1 = find(el, field('proleak-heading'));
  assert.deepStrictEqual(h1.children, ['Plain']);
});

function render(tree, sent, pg) {
  pg = pg || { id: 'a.b/p', title: 'T', tree };
  pg.tree = tree;
  pg.redraw = pg.redraw || (() => {});
  return { pg, el: page(pg, (m) => sent.push(m), React, {}) };
}

test('a field shows its subtitle under the label and its help in a "?" box', () => {
  const { el } = render({ type: 'input', wid: 'a.b/p/1',
    props: { label: 'Tag names', subtitle: 'Comma separated', help: 'One name per fighter', value: '' } }, []);
  assert.deepStrictEqual(find(el, field('proleak-subtitle')).children, ['Comma separated']);
  const box = find(el, field('proleak-help'));
  assert.ok(field('simple-tooltip')(box));
  assert.strictEqual(box.type, 'div');
  const icon = find(box, (e) => e.type === 'img');
  assert.strictEqual(icon.props.src, 'hud/img/small-icons/help.png');
  assert.deepStrictEqual(find(box, field('tooltiptext')).children, ['One name per fighter']);
  const { el: plain } = render({ type: 'input', wid: 'a.b/p/1', props: { label: 'N', value: '' } }, []);
  assert.strictEqual(find(plain, field('proleak-subtitle')), null);
  assert.strictEqual(find(plain, field('proleak-help')), null);
});

test('a "?" tooltip opens below its icon when the top of the page would cut it', () => {
  const { helpBelow } = require('../render.js');
  assert.strictEqual(helpBelow(110, 100, 80), true);
  assert.strictEqual(helpBelow(400, 100, 80), false);
});

test('a tooltip that would run past the right edge moves left, never past the left edge', () => {
  const { tipShift } = require('../render.js');
  assert.strictEqual(tipShift(100, 200, 0, 1000), 0);
  assert.strictEqual(tipShift(900, 320, 0, 1000), -220);
  assert.strictEqual(tipShift(150, 320, 100, 400), -50);
});

test('every tooltip of a page places itself: the key binding\'s too', () => {
  const { el } = render({ type: 'key', wid: 'a.b/p/9', props: { label: 'Split key', value: 'F7' } }, []);
  const box = find(el, (e) => e.props && typeof e.props.className === 'string' && e.props.className.indexOf('simple-tooltip') >= 0);
  assert.strictEqual(typeof box.props.onMouseEnter, 'function');
});

test('hovering a "?" box near the top of the page turns its tooltip below the icon', () => {
  const { placeTip: placeHelp } = require('../render.js');
  global.window = { getComputedStyle: (el) => ({ overflowY: el.scrolls ? 'auto' : 'visible', overflow: '' }) };
  try {
    const classes = new Set();
    const page = { scrolls: true, parentElement: null, getBoundingClientRect: () => ({ top: 100, left: 0, right: 1000 }) };
    const box = {
      parentElement: { parentElement: page },
      querySelector: () => ({ offsetHeight: 90, offsetWidth: 100, style: {} }),
      getBoundingClientRect: () => ({ top: 120, left: 10 }),
      classList: { toggle: (c, on) => (on ? classes.add(c) : classes.delete(c)) },
    };
    placeHelp({ currentTarget: box });
    assert.ok(classes.has('tab-tooltip-below'));
    box.getBoundingClientRect = () => ({ top: 500, left: 10 });
    placeHelp({ currentTarget: box });
    assert.ok(!classes.has('tab-tooltip-below'));
  } finally { delete global.window; }
});

test('a slider is the game slider: a value and a track with a round handle', () => {
  const { el } = render({ type: 'slider', wid: 'a.b/p/4', props: { label: 'Hits', min: 0, max: 10, step: 2, value: 4 } }, []);
  assert.deepStrictEqual(find(el, field('option-slider-value')).children, ['4']);
  const handle = find(el, field('rangeSlider__handle'));
  assert.strictEqual(handle.props.style.left, 'calc(40% - 20px)');
  assert.strictEqual(find(el, field('rangeSlider__fill')).props.style.width, '40%');
  assert.strictEqual(find(el, field('proleak-step-up')), null);
});

test('a slider drags to a value, snapped to the step and sent once on release', () => {
  const sent = [];
  const tree = { type: 'slider', wid: 'a.b/p/9', props: { label: 'Size', min: 0, max: 10, step: 2, value: 4 } };
  const box = { getBoundingClientRect: () => ({ left: 0, top: 0, width: 100, height: 10 }) };
  const at = (x) => ({ clientX: x, clientY: 5, currentTarget: box, nativeEvent: { which: 1 } });
  let { pg, el } = render(tree, sent);
  const track = find(el, field('proleak-track-hit'));
  track.props.onMouseDown(at(55));
  track.props.onMouseMove(at(71));
  assert.deepStrictEqual(sent, []);
  el = render(tree, sent, pg).el;
  assert.deepStrictEqual(find(el, field('option-slider-value')).children, ['8']);
  find(el, field('proleak-track-hit')).props.onMouseUp(at(71));
  assert.deepStrictEqual(sent.map((m) => m.value), [8]);
});

test('a fractional slider lands on clean values', () => {
  const sent = [];
  const tree = { type: 'slider', wid: 'a.b/p/8', props: { label: 'Size', min: 0.5, max: 3, step: 0.1, value: 0.7 } };
  const box = { getBoundingClientRect: () => ({ left: 0, top: 0, width: 250, height: 10 }) };
  const { el } = render(tree, sent);
  const track = find(el, field('proleak-track-hit'));
  track.props.onMouseDown({ clientX: 30, clientY: 5, currentTarget: box, nativeEvent: { which: 1 } });
  track.props.onMouseUp({ clientX: 30, clientY: 5, currentTarget: box, nativeEvent: { which: 1 } });
  assert.deepStrictEqual(sent.map((m) => m.value), [0.8]);
});

test('right click puts a control back to its default', () => {
  const sent = [];
  const { el } = render({ type: 'slider', wid: 'a.b/p/4', props: { label: 'Hits', min: 0, max: 10, value: 4, default: 2 } }, sent);
  press(find(el, field('option-slider-value')), 3);
  const { el: t } = render({ type: 'toggle', wid: 'a.b/p/5', props: { label: 'On', value: false, default: true } }, sent);
  press(find(t, field('toggle-button')), 3);
  const { el: none } = render({ type: 'toggle', wid: 'a.b/p/6', props: { label: 'On', value: false } }, sent);
  press(find(none, field('toggle-button')), 3);
  assert.deepStrictEqual(sent.map((m) => m.value), [2, true]);
});

test('a toggle that is off has the game look of an off option', () => {
  const { el } = render({ type: 'toggle', wid: 'a.b/p/5', props: { label: 'On', value: false } }, []);
  assert.strictEqual(find(el, field('toggle-button')).props.style.background, '#909090');
});

test('a choice is a game dropdown that opens, picks and closes', () => {
  const sent = [];
  const tree = { type: 'choice', wid: 'a.b/p/3', props: { label: 'Mode', options: ['a', 'b', 'c'], value: 'a' } };
  let { pg, el } = render(tree, sent);
  assert.ok(field('hidden')(find(el, field('dropdown-panel'))));
  press(find(el, field('dropdown-button')));
  el = render(tree, sent, pg).el;
  const panel = find(el, field('dropdown-panel'));
  assert.ok(!field('hidden')(panel));
  const items = panel.children;
  assert.ok(field('selected')(items[0]));
  press(items[1]);
  assert.deepStrictEqual(sent.map((m) => m.value), ['b']);
  el = render(tree, sent, pg).el;
  assert.ok(field('hidden')(find(el, field('dropdown-panel'))));
});

test('clicking outside an open dropdown closes it', () => {
  const tree = { type: 'choice', wid: 'a.b/p/3', props: { label: 'Mode', options: ['a', 'b'], value: 'a' } };
  let { pg, el } = render(tree, []);
  press(find(el, field('dropdown-button')));
  el = render(tree, [], pg).el;
  press(find(el, field('hide-popup-backer')));
  el = render(tree, [], pg).el;
  assert.ok(field('hidden')(find(el, field('dropdown-panel'))));
});

test('a multi-select ticks items in and out and keeps them in option order', () => {
  const sent = [];
  const tree = { type: 'multi', wid: 'a.b/p/7', props: { label: 'Lanes', options: ['left', 'middle', 'right'], value: ['right'] } };
  let { pg, el } = render(tree, sent);
  assert.ok(find(find(el, field('dropdown-button')), (e) => e.children && e.children[0] === 'right'));
  press(find(el, field('dropdown-button')));
  el = render(tree, sent, pg).el;
  const items = find(el, field('dropdown-panel')).children;
  assert.ok(field('selected')(items[2]));
  press(items[0]);
  press(items[2]);
  assert.deepStrictEqual(sent.map((m) => m.value), [['left', 'right'], []]);
  el = render(tree, sent, pg).el;
  assert.ok(!field('hidden')(find(el, field('dropdown-panel'))));    // stays open for more ticks
});

test('a key binding listens after a click, takes the next key and Escape cancels', () => {
  const sent = [];
  const tree = { type: 'key', wid: 'a.b/p/2', props: { label: 'View key', value: 'Alpha1' } };
  let { pg, el } = render(tree, sent);
  const btn = find(el, field('toggle-button'));
  assert.strictEqual(btn.children[0], '1');
  assert.ok(field('simple-tooltip')(btn));
  press(btn);
  el = render(tree, sent, pg).el;
  assert.ok(field('proleak-listening')(find(el, field('toggle-button'))));
  pg.keyDown({ keyCode: 27 });
  assert.deepStrictEqual(sent, []);
  press(find(render(tree, sent, pg).el, field('toggle-button')));
  pg.keyDown({ keyCode: 33 });
  press(find(render(tree, sent, pg).el, field('toggle-button')));
  pg.keyDown({ keyCode: 112 });
  press(find(render(tree, sent, pg).el, field('toggle-button')));
  pg.keyDown({ keyCode: 50 });
  assert.deepStrictEqual(sent.map((m) => m.value), ['PageUp', 'F1', 'Alpha2']);
  pg.keyDown({ keyCode: 70 });                                       // not listening any more
  assert.strictEqual(sent.length, 3);
});

test('a key binding asks the game which mouse button a press was, and shows its name', () => {
  const sent = [];
  const tree = { type: 'key', wid: 'a.b/p/2', props: { label: 'Cast key', value: 'Q' } };
  let { pg, el } = render(tree, sent);
  let stopped = 0;
  const mouse = (button, which) => ({ button, nativeEvent: { which }, stopPropagation() { stopped++; }, preventDefault() {} });
  pg.mouseDown(mouse(0, 1));                                         // not listening: the press is the form's
  assert.deepStrictEqual([sent, stopped], [[], 0]);
  press(find(el, field('toggle-button')));
  pg.mouseDown(mouse(0, 1));                                         // a side button reaches the page as a left one
  assert.deepStrictEqual([sent, stopped], [[{ op: 'key.mouse', page: 'a.b/p', wid: 'a.b/p/2', which: 1, button: 0 }], 1]);
  pg.mouseDown(mouse(0, 1));                                         // not listening any more
  assert.strictEqual(sent.length, 1);
  tree.props.value = 'Mouse3';
  el = render(tree, sent, pg).el;
  assert.strictEqual(find(el, field('toggle-button')).children[0], 'Mouse 4');
});

test('an empty key binding reads None, as the game\'s options do', () => {
  const { el } = render({ type: 'key', wid: 'a.b/p/2', props: { label: 'Key acting as Shift', value: '' } }, []);
  assert.strictEqual(find(el, field('toggle-button')).children[0], 'None');
});

test('the color picker opens as a popup and leaves its line as it is', () => {
  const sent = [];
  const tree = { type: 'color', wid: 'a.b/p/1', props: { label: 'Tag', value: '#33ff33' } };
  let { pg, el } = render(tree, sent);
  assert.strictEqual(find(el, field('proleak-color-popup')), null);
  press(find(el, field('proleak-color-code')));
  el = render(tree, sent, pg).el;
  const popup = find(el, field('proleak-color-popup'));
  assert.ok(find(popup, field('proleak-sv-hit')));
  assert.ok(find(el, field('proleak-color-line')));
  const hex = find(popup, (e) => e.type === 'input');
  hex.props.onKeyDown({ keyCode: 13, target: { value: 'A0B1C2' } });
  hex.props.onKeyDown({ keyCode: 13, target: { value: 'nope' } });
  assert.deepStrictEqual(sent.map((m) => m.value), ['#a0b1c2']);
  press(find(el, field('hide-popup-backer')));
  el = render(tree, sent, pg).el;
  assert.strictEqual(find(el, field('proleak-color-popup')), null);
});


test('a byline reads "By author (vversion)" with the author in gold', () => {
  const { el } = render({ type: 'byline', wid: 'a.b/p/1', props: { author: 'kidev', version: '0.2.0' } }, []);
  const line = find(el, field('proleak-byline'));
  assert.strictEqual(line.children[0].children[0], 'By kidev');
  assert.ok(field('proleak-byline-author')(line.children[0]));
  assert.strictEqual(line.children[1], ' ');
  assert.strictEqual(line.children[2].children[0], '(v0.2.0)');
  const { el: bare } = render({ type: 'byline', wid: 'a.b/p/1', props: { author: 'kidev' } }, []);
  assert.strictEqual(find(bare, field('proleak-byline')).children.length, 1);
});

test('a small button shows its tone', () => {
  const tones = ['primary', 'quiet', 'kofi', 'warn', 'good', undefined].map((tone) => {
    const { el } = render({ type: 'button', wid: 'a.b/p/1', props: { label: 'Go', style: 'small', tone } }, []);
    return find(el, field('proleak-small')).props.className;
  });
  assert.deepStrictEqual(tones, ['button proleak-small em', 'button proleak-small proleak-quiet', 'button proleak-small proleak-kofi',
    'button proleak-small proleak-warn', 'button proleak-small proleak-good', 'button proleak-small']);
});

test('a small button with an icon shows the icon, its label the tooltip, and still clicks', () => {
  const sent = [];
  const { el } = render({ type: 'button', wid: 'a.b/p/1', props: { label: 'Reload', style: 'small', tone: 'quiet', icon: 'hud/img/small-icons/cycle.png' } }, sent);
  const btn = find(el, field('proleak-small-icon'));
  assert.strictEqual(btn.props.className, 'button proleak-small proleak-small-icon simple-tooltip proleak-quiet');
  assert.strictEqual(btn.children[0].props.src, 'hud/img/small-icons/cycle.png');
  assert.deepStrictEqual(btn.children[1].children, ['Reload']);
  assert.strictEqual(typeof btn.props.onMouseEnter, 'function');
  btn.props.onMouseDown();
  assert.strictEqual(sent.length, 1);
});

test('a small icon button with notip shows the icon alone and still clicks', () => {
  const sent = [];
  const { el } = render({ type: 'button', wid: 'a.b/p/1',
    props: { label: 'Reload', style: 'small', tone: 'quiet', icon: 'hud/img/small-icons/cycle.png', notip: true } }, sent);
  const btn = find(el, field('proleak-small-icon'));
  assert.strictEqual(btn.props.className, 'button proleak-small proleak-small-icon proleak-quiet');
  assert.strictEqual(btn.children.length, 1);
  assert.strictEqual(btn.children[0].props.src, 'hud/img/small-icons/cycle.png');
  assert.ok(!find(btn, field('tooltiptext')));
  btn.props.onMouseDown();
  assert.strictEqual(sent.length, 1);
});

test('the chosen tab stays chosen when the page is built again with new widget ids', () => {
  const tree = (n) => ({ type: 'tabs', wid: `a.b/p/${n}`, props: {}, children: [
    { type: 'tab', wid: `a.b/p/${n + 1}`, props: { label: 'One' }, children: [{ type: 'text', wid: `a.b/p/${n + 2}`, props: { text: 'first' } }] },
    { type: 'tab', wid: `a.b/p/${n + 3}`, props: { label: 'Two' }, children: [{ type: 'text', wid: `a.b/p/${n + 4}`, props: { text: 'second' } }] },
  ] });
  const pg = { id: 'a.b/p', title: 'T', tree: tree(3) };
  pg.redraw = () => {};
  let el = page(pg, () => {}, React, {});
  find(el, (e) => e.props && e.props['data-tab'] === 1).props.onClick();
  pg.tree = tree(30);                       // a button press rebuilt the page
  el = page(pg, () => {}, React, {});
  assert.ok(find(el, (e) => e.children && e.children[0] === 'second'));
});

test('the chosen tab stays chosen when another tab appears before it', () => {
  const tab = (label, n) => ({ type: 'tab', wid: `a.b/p/${n}`, props: { label }, children: [{ type: 'text', wid: `a.b/p/${n + 1}`, props: { text: label } }] });
  const pg = { id: 'a.b/p', title: 'T', tree: { type: 'tabs', wid: 'a.b/p/1', props: {}, children: [tab('Mods', 2), tab('Recordings', 4)] } };
  pg.redraw = () => {};
  let el = page(pg, () => {}, React, {});
  find(el, (e) => e.props && e.props['data-tab'] === 1).props.onClick();
  pg.tree = { type: 'tabs', wid: 'a.b/p/9', props: {}, children: [tab('Mods', 10), tab('Browse', 12), tab('Recordings', 14)] };
  el = page(pg, () => {}, React, {});
  assert.ok(find(el, (e) => e.props && e.props['data-tab'] === 2 && /active/.test(e.props.className)));
});

test('a row can sit against the right and a small button can be red', () => {
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'row', wid: 'a.b/p/1', props: { align: 'end' }, children: [
    { type: 'button', wid: 'a.b/p/2', props: { label: 'Delete', style: 'small', tone: 'danger' } },
  ] } }, () => {}, React, {});
  assert.ok(find(el, (e) => e.props && e.props.className === 'proleak-row proleak-row-end'));
  assert.ok(find(el, (e) => e.props && /proleak-danger/.test(e.props.className || '')));
});

test('a split row keeps its last widget apart, against the right', () => {
  const el = page({ id: 'a.b/p', title: 'T', tree: { type: 'row', wid: 'a.b/p/1', props: { align: 'split' }, children: [
    { type: 'button', wid: 'a.b/p/2', props: { label: 'Watch', style: 'small' } },
    { type: 'button', wid: 'a.b/p/3', props: { label: 'Delete', style: 'small', tone: 'danger' } },
  ] } }, () => {}, React, {});
  const row = find(el, field('proleak-row-split'));
  assert.ok(row);
  const last = row.children[row.children.length - 1];
  assert.ok(field('proleak-row-last')(last));
  assert.ok(find(last, (e) => e.children && e.children.indexOf('Delete') >= 0));
  assert.ok(!find(last, (e) => e.children && e.children.indexOf('Watch') >= 0));
});

function textOf(el) {
  if (typeof el === 'string' || typeof el === 'number') { return String(el); }
  return (el && el.children || []).map(textOf).join('');
}

const won = { date: '2026-10-14 21:30', result: 'Won', tone: 'good', queue: 'Ranked', place: 'Official, 2v2 board', wave: 12,
  size: '2.4 MB', card: { value: 925, workers: 9, income: 120, leak_first: 3, leak_second: 1, wave_icon: 'hud/img/icons/Kobra.png',
    opening: [{ icon: 'hud/img/icons/Seed.png', count: 2 }], legion_icon: 'hud/img/icons/Items/M8.png', spell_icon: '',
    build: [{ icon: 'hud/img/icons/Holy.png', count: 2 }, { icon: 'hud/img/icons/Fire.png', count: 1 }] } };

function matches(...games) {
  return page({ id: 'a.b/p', title: 'T', tree: { type: 'matches', wid: 'a.b/p/1', props: {}, children: games.map((g, i) => (
    { type: 'match', wid: 'a.b/p/m' + i, props: g, children: [
      { type: 'button', wid: 'a.b/p/b' + i, props: { label: 'Watch', style: 'small' } }] })) } }, () => {}, React, {});
}

test('recordings are the game match history list, one row per game', () => {
  const el = matches(won, { date: '2026-10-13 10:00', result: 'Cut short', tone: 'busy', queue: 'Beginner bots', place: 'Local, classic board',
    wave: null, size: '0.1 MB' });
  const list = find(el, field('match-history-container'));
  assert.strictEqual(list.type, 'ul');
  const rows = list.children.filter(field('match-history-row'));
  assert.strictEqual(rows.length, 2);
  assert.strictEqual(rows[0].type, 'li');
  assert.strictEqual(textOf(find(rows[0], field('victory'))), 'Victory!');
  assert.strictEqual(textOf(find(rows[0], field('queue'))), 'Ranked');
  assert.strictEqual(textOf(find(rows[0], field('game-length'))), 'Wave 12');
  assert.strictEqual(textOf(find(rows[0], field('game-date'))), '2026-10-14 21:30');
  assert.ok(/Official, 2v2 board/.test(textOf(rows[0])) && /2\.4 MB/.test(textOf(rows[0])));
  assert.strictEqual(textOf(find(rows[1], field('proleak-match-busy'))), 'Cut short');
  assert.ok(!find(rows[1], field('game-length')));
  assert.ok(find(rows[0], (e) => e.children && e.children.indexOf('Watch') >= 0));
});

test('a recording of another game shows its note under its size, in its tone', () => {
  const el = matches(Object.assign({}, won, { note: 'Game 26.10: cannot be watched on this version', note_tone: 'bad' }), won);
  const rows = find(el, field('match-history-container')).children;
  const facts = find(rows[0], field('proleak-match-facts'));
  assert.strictEqual(textOf(facts.children[2]), 'Game 26.10: cannot be watched on this version');
  assert.ok(field('proleak-match-bad')(facts.children[2]));
  assert.strictEqual(find(rows[1], field('proleak-match-facts')).children.filter((c) => c).length, 2);
});

test('a lost game reads Defeat and a game left early names how it ended', () => {
  const el = matches({ date: 'a', result: 'Lost', tone: 'bad', queue: 'q', place: 'p', wave: 3, size: 's' },
    { date: 'b', result: 'Left', tone: 'neutral', queue: 'q', place: 'p', wave: 3, size: 's' });
  const rows = find(el, field('match-history-container')).children;
  assert.strictEqual(textOf(find(rows[0], field('defeat'))), 'Defeat!');
  assert.strictEqual(textOf(find(rows[1], field('proleak-match-neutral'))), 'Left');
});

test('a game with its card shows the wave icon, the stats, the build, the opening and the legion', () => {
  const row = find(matches(won), field('match-history-row'));
  assert.strictEqual(find(row, field('wave-icon')).children[0].props.src, 'hud/img/icons/Kobra.png');
  const stats = find(row, field('stats'));
  const icons = [];
  (function walk(e) { if (e && e.type === 'img') { icons.push(e.props.src); } (e && e.children || []).forEach(walk); }(stats));
  assert.deepStrictEqual(icons, ['hud/img/icons/Value.png', 'hud/img/icons/Worker.png', 'hud/img/icons/Income.png', 'hud/img/icons/LeakRatio.png']);
  assert.ok(/925/.test(textOf(stats)) && /3\/1/.test(textOf(stats)));
  const build = find(row, field('build'));
  const towers = [];
  (function walk(e) { if (field('tower')(e)) { towers.push(e); } (e && e.children || []).forEach(walk); }(build));
  assert.deepStrictEqual(towers.map((t) => t.children[0].props.src),
    ['hud/img/icons/Holy.png', 'hud/img/icons/Fire.png', 'hud/img/icons/Seed.png']);
  assert.ok(field('one')(towers[1].children[1]));
  assert.ok(!field('one')(towers[2].children[1]));
  assert.ok(/Opening/.test(textOf(build)) && /Legion/.test(textOf(build)) && !/Spell/.test(textOf(build)));
  assert.strictEqual(find(build, field('spell')).children[0].props.src, 'hud/img/icons/Items/M8.png');
});

test('a game recorded without a card shows only what the recording knows, each column in its place', () => {
  const plain = Object.assign({}, won);
  delete plain.card;
  const row = find(matches(plain), field('match-history-row'));
  const stats = find(row, field('stats'));
  const build = find(row, field('build'));
  assert.ok(stats && build, 'the stats and build columns stay');
  assert.strictEqual(stats.children.length + build.children.length, 0);
  const columns = (r) => find(r, field('proleak-match-game')).children.filter(Boolean).map((e) => e.props.className);
  assert.deepStrictEqual(columns(row), columns(find(matches(won), field('match-history-row'))));
  assert.ok(find(row, field('wave-icon')), 'the icon column keeps its place');
  assert.strictEqual(textOf(find(row, field('victory'))), 'Victory!');
});

test('a recording row leaves the same room above its content as below its buttons', () => {
  const css = require('fs').readFileSync(require('path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const rule = (sel) => {
    const m = new RegExp(sel.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + ' \\{([^}]*)\\}').exec(css);
    assert.ok(m, sel);
    return m[1];
  };
  assert.match(rule('.proleak-matches .match-history-row.proleak-match'), /padding: 10px 10px;/);
  assert.match(rule('.proleak-matches .match-history-row.proleak-match .wave-icon img, .proleak-match-noicon'), /margin: 0 8px;/);
  assert.match(rule('.proleak-match-actions .proleak-small'), /margin-bottom: 0;/);
});

test('a tab under the mouse lights up as one that takes a click, and the open tab keeps its gold bar', () => {
  const css = require('fs').readFileSync(require('path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const rule = (sel) => {
    const m = new RegExp('^' + sel.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + ' \\{([^}]*)\\}', 'm').exec(css);
    assert.ok(m, sel);
    return m[1];
  };
  // Every tab keeps room for the bar, so a tab lit or opened does not move the others.
  assert.match(rule('.proleak-tab'), /border-bottom: 2px solid transparent;/);
  assert.match(rule('.proleak-tab'), /transition: /);
  assert.match(rule('.proleak-tab:hover'), /background-color: rgba\(255, 255, 255, 0\.1\);/);
  assert.match(rule('.proleak-tab:hover'), /border-bottom-color: rgba\(230, 180, 76, 0\.6\);/);
  assert.match(rule('.proleak-tab:hover'), /color: #ffe2a0;/);
  assert.match(rule('.proleak-tab.active'), /border-bottom-color: #e6b44c;/);
  // The open tab's rule comes after the hover's, which has the same weight: its bar stays full gold.
  assert.ok(css.indexOf('\n.proleak-tab.active {') > css.indexOf('\n.proleak-tab:hover {'));
});

test('a dropdown opens under its own button, whatever the game offsets its options panels by', () => {
  const css = require('fs').readFileSync(require('path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const rule = (sel) => {
    const m = new RegExp('^' + sel.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + ' \\{([^}]*)\\}', 'm').exec(css);
    assert.ok(m, sel);
    return m[1];
  };
  // The wrapper is as wide as the button, and the panel spans it (the game's rule has three classes: this one has four).
  assert.match(rule('.proleak-dropdown'), /display: inline-block;/);
  assert.match(rule('.options-container.proleak-page .proleak-dropdown .dropdown-panel'), /left: 0; right: 0;/);
  assert.match(rule('.options-container.proleak-page .proleak-dropdown .dropdown-item'), /width: auto;/);
});

test('a page that is one tab bar fills the frame so only the open tab scrolls; other pages scroll whole', () => {
  const tabs = { type: 'tabs', wid: 'a.b/p/2', props: {}, children: [{ type: 'tab', wid: 'a.b/p/3', props: { label: 'A' }, children: [] }] };
  const root = (children) => page({ id: 'a.b/p', title: 'T', tree: { type: 'column', wid: 'a.b/p/1', props: {}, children } }, () => {}, React, {});
  assert.strictEqual(root([tabs]).props.className, 'options-container proleak-page proleak-page-tabbed');
  // The open tab scrolls with the game's scroll bar.
  assert.ok(find(root([tabs]), (e) => e.props && e.props.className === 'proleak-tabbody scrollable'));
  assert.strictEqual(page({ id: 'a.b/p', title: 'T', tree: tabs }, () => {}, React, {}).props.className,
    'options-container proleak-page proleak-page-tabbed');
  const text = { type: 'text', wid: 'a.b/p/9', props: { text: 'x' } };
  assert.strictEqual(root([text, tabs]).props.className, 'options-container proleak-page');
  assert.strictEqual(root([text]).props.className, 'options-container proleak-page');
});

test('a heading with an icon shows it before its text', () => {
  const tree = (props) => page({ id: 'a.b/p', title: 'T', tree: { type: 'heading', wid: 'a.b/p/1', props } }, () => {}, React, {});
  const img = find(tree({ text: 'Names', icon: 'proleak/icons/a.b/icon.png?v=1' }), (e) => e.type === 'img');
  assert.strictEqual(img.props.src, 'proleak/icons/a.b/icon.png?v=1');
  assert.strictEqual(img.props.className, 'proleak-heading-icon');
  assert.strictEqual(find(tree({ text: 'Names' }), (e) => e.type === 'img'), null);
});

test('an entry can carry a short label in its top right corner', () => {
  const tree = { type: 'group', wid: 'a.b/p/1', props: { icon: '', corner: 'Local' }, children: [
    { type: 'heading', wid: 'a.b/p/2', props: { text: 'Unit view' } }] };
  const group = find(page({ id: 'a.b/p', title: 'T', tree }, () => {}, React, {}), field('proleak-group-with-icon'));
  const corner = find(group, field('proleak-entry-corner'));
  assert.ok(corner, 'the label shows');
  assert.strictEqual(corner.children[0], 'Local');
  const plain = find(page({ id: 'a.b/p', title: 'T', tree: { type: 'group', wid: 'x', props: {}, children: [] } }, () => {}, React, {}),
    field('proleak-entry-corner'));
  assert.strictEqual(plain, null);
});

test('a tab keeps where it was scrolled when the page is built again with new widget ids', () => {
  const tree = (n) => ({ type: 'tabs', wid: `a.b/p/${n}`, props: {}, children: [
    { type: 'tab', wid: `a.b/p/${n + 1}`, props: { label: 'One' }, children: [{ type: 'text', wid: `a.b/p/${n + 2}`, props: { text: 'first' } }] },
  ] });
  const pg = { id: 'a.b/p', title: 'T', tree: tree(3) };
  const body = (el) => find(el, (e) => e.props && e.props.className === 'proleak-tabbody scrollable');
  const first = body(page(pg, () => {}, React, {}));
  first.props.onScroll({ target: { scrollTop: 420 } });
  pg.tree = tree(30);                       // the debug games' progress rebuilt the page
  const again = body(page(pg, () => {}, React, {}));
  assert.strictEqual(again.props.key, first.props.key);
  const el = { scrollTop: 0 };
  again.props.ref(el);
  assert.strictEqual(el.scrollTop, 420);
});

// Each build gives the widgets new ids; the elements keep their keys, so the page keeps its
// elements (an entry's icon would load again and flicker).
test('a page built again with new widget ids keeps the keys of its elements', () => {
  const tree = (n) => ({ type: 'column', wid: 'p/' + n, props: {}, children: [
    { type: 'group', wid: 'p/' + (n + 1), props: { icon: 'a.png' }, children: [{ type: 'heading', wid: 'p/' + (n + 2), props: { text: 'One' } }] },
    { type: 'group', wid: 'p/' + (n + 3), props: { icon: 'b.png' }, children: [{ type: 'heading', wid: 'p/' + (n + 4), props: { text: 'Two' } }] }] });
  const keysOf = (el) => (el && typeof el === 'object' ? [el.props && el.props.key].concat(...(el.children || []).map(keysOf)) : [])
    .filter((k) => k !== undefined);
  const first = keysOf(page({ id: 'a.b/p', title: 'T', tree: tree(1) }, () => {}, React, {}));
  const again = keysOf(page({ id: 'a.b/p', title: 'T', tree: tree(100) }, () => {}, React, {}));
  assert.ok(first.length >= 2);
  assert.deepStrictEqual(again, first);
  assert.strictEqual(new Set(first).size, first.length);
});

// A fit list measures, once drawn, how many of its rows fit the open tab without scrolling.
function fitDom(rowHeights, bodyBottom, top, under) {
  const rect = (t, h) => ({ top: t, bottom: t + h, height: h });
  let y = top;
  const rows = rowHeights.map((hgt) => { const r = rect(y, hgt); y += hgt + 10; return { getBoundingClientRect: () => r }; });
  const body = { className: 'proleak-tabbody scrollable', getBoundingClientRect: () => rect(0, bodyBottom) };
  const pager = { getBoundingClientRect: () => rect(y, under), nextSibling: null };
  const el = { parentNode: body, children: rows, nextSibling: pager, getBoundingClientRect: () => rect(top, y - top) };
  return el;
}

// `measured`: what the page measured before, as { fits, tallest, fitAt }.
function fitRef(props, measured) {
  const sent = [];
  const pg = { id: 'core/mods', title: 'Mods', tree: { type: 'fit', wid: 'core/mods/1', props, children: [] }, ...measured };
  const el = find(page(pg, (m) => sent.push(m), React, {}), field('proleak-fit'));
  return { ref: el.props.ref, sent, pg };
}

test('a fit list says how many rows fit its tab, from its tallest row, less what stands under it', () => {
  // Room: 800 - 100 - 40 - 12 = 648; rows of 140 with gaps of 10: 4 rows (4 * 150 - 10 = 590).
  const { ref, sent } = fitRef({ name: 'recordings', rows: 6, guess: true });
  ref(fitDom([120, 140, 100], 800, 100, 40));
  assert.deepStrictEqual(sent, [{ op: 'fit', page: 'core/mods', name: 'recordings', rows: 4 }]);
  ref(fitDom([120, 140, 100], 800, 100, 40));
  assert.strictEqual(sent.length, 1);
});

test('once measured, a fit list only ever asks for fewer rows', () => {
  // The tab of fitDom's lists is 800 high.
  const more = fitRef({ name: 'mods', rows: 2, guess: false }, { fitAt: { mods: '0x800' } });
  more.ref(fitDom([100], 800, 100, 40));
  assert.deepStrictEqual(more.sent, []);
  const fewer = fitRef({ name: 'mods', rows: 9, guess: false }, { fitAt: { mods: '0x800' } });
  fewer.ref(fitDom([100], 800, 100, 40));
  assert.deepStrictEqual(fewer.sent, [{ op: 'fit', page: 'core/mods', name: 'mods', rows: 6 }]);
});

test('a list drawn in a tab of another size than it measured in measures from nothing, and may hold more rows', () => {
  // Measured at a lower resolution: 3 rows, the tallest 200 high, in a tab 600 high. The page
  // opens again in a tab 800 high (the resolution changed while it was closed).
  const measured = { fits: { recordings: 3 }, tallest: { recordings: 200 }, fitAt: { recordings: '0x600' } };
  const { ref, sent, pg } = fitRef({ name: 'recordings', rows: 3, guess: false }, measured);
  ref(fitDom([100, 100], 800, 100, 40));
  // Room: 800 - 100 - 40 - 12 = 648 for rows of 100 with gaps of 10: 5.
  assert.deepStrictEqual(sent, [{ op: 'fit', page: 'core/mods', name: 'recordings', rows: 5 }]);
  assert.strictEqual(pg.fitAt.recordings, '0x800');
  // An even list drops the tallest row of the old size, and the height it gave its rows.
  const even = fitRef({ name: 'mods', rows: 3, guess: false, even: true },
    { fits: { mods: 3 }, tallest: { mods: 200 }, fitAt: { mods: '0x600' } });
  const dom = fitDom([100, 90], 800, 100, 0);
  dom.children.forEach((r) => { r.style = { minHeight: '200px' }; });
  even.ref(dom);
  assert.deepStrictEqual(dom.children.map((r) => r.style.minHeight), ['100px', '100px']);
  assert.deepStrictEqual(even.sent, [{ op: 'fit', page: 'core/mods', name: 'mods', rows: 6 }]);
});

test('a line in a tone shows in its colour class, a plain line without one', () => {
  const tree = { type: 'column', wid: 'p/0', props: {}, children: [
    { type: 'text', wid: 'p/1', props: { text: 'slow', tone: 'warn' } }, { type: 'text', wid: 'p/2', props: { text: 'hello' } }] };
  const el = page({ id: 'core/mods', title: 'T', tree }, () => {}, React, {});
  assert.ok(find(el, field('proleak-tone-warn')));
  assert.strictEqual(find(el, (e) => e.children && e.children[0] === 'hello').props.className, 'proleak-text');
});

const { pagerSlots } = require('../render.js');

test('page links keep seven numbers once there are that many pages, dots for the pages between', () => {
  assert.deepStrictEqual(pagerSlots(0, 3), [0, 1, 2]);
  assert.deepStrictEqual(pagerSlots(0, 10), [0, 1, 2, 3, 4, null, 9]);
  assert.deepStrictEqual(pagerSlots(3, 10), [0, 1, 2, 3, 4, null, 9]);
  assert.deepStrictEqual(pagerSlots(4, 10), [0, null, 3, 4, 5, null, 9]);
  assert.deepStrictEqual(pagerSlots(6, 10), [0, null, 5, 6, 7, 8, 9]);
  assert.deepStrictEqual(pagerSlots(9, 10), [0, null, 5, 6, 7, 8, 9]);
  for (let pages = 7; pages < 40; pages++) {
    for (let at = 0; at < pages; at++) {
      const slots = pagerSlots(at, pages);
      assert.strictEqual(slots.length, 7);
      assert.ok(slots.indexOf(at) >= 0 && slots[0] === 0 && slots[6] === pages - 1);
      // Dots stand for two pages or more, never for one a number could show.
      slots.forEach((s, i) => { if (s === null) { assert.ok(slots[i + 1] - slots[i - 1] > 2); } });
    }
  }
});

function pagerEl(at, pages, sent) {
  const tree = { type: 'pager', wid: 'core/mods/9', props: { page: at, pages } };
  return page({ id: 'core/mods', title: 'T', tree }, (m) => sent.push(m), React, {});
}

test('page links light the page shown, keep their arrows unseen at the ends and go where clicked', () => {
  const sent = [];
  const el = find(pagerEl(0, 10, sent), field('proleak-pager'));
  const labels = el.children.map((c) => c.children[0]);
  assert.deepStrictEqual(labels, ['<', '1', '2', '3', '4', '5', '...', '10', '>']);
  assert.ok(field('proleak-pager-hidden')(el.children[0]));
  assert.ok(!field('proleak-pager-hidden')(el.children[8]));
  assert.ok(field('em')(el.children[1]));
  assert.ok(field('proleak-pager-dots')(el.children[6]));
  el.children[7].props.onMouseDown();
  el.children[8].props.onMouseDown();
  assert.deepStrictEqual(sent.map((m) => m.value), [9, 1]);
  // One page: the box stays, empty, so the line keeps its layout.
  assert.deepStrictEqual(find(pagerEl(0, 1, []), field('proleak-pager')).children, []);
});

test('a list\'s line holds its search, written in, and its filter without a label', () => {
  const tree = { type: 'bar', wid: 'p/0', props: {}, children: [
    { type: 'input', wid: 'p/1', props: { label: '', value: '', placeholder: 'Search' } },
    { type: 'choice', wid: 'p/2', props: { label: '', options: ['All', 'Won'], value: 'All' } }] };
  const el = page({ id: 'core/mods', title: 'T', tree }, () => {}, React, { loc: (k, f) => (k === 'search' ? 'Chercher' : f) });
  const bar = find(el, field('proleak-bar'));
  assert.strictEqual(bar.type, 'li');
  assert.strictEqual(find(bar, (e) => e.type === 'input').props.placeholder, 'Chercher');
  assert.ok(!find(bar, field('description')));
  assert.strictEqual(bar.children.filter(field('proleak-field-bare')).length, 2);
});

test('a tab holding a list paged to fit never scrolls; another tab does', () => {
  const tree = { type: 'tabs', wid: 'p/0', props: {}, children: [
    { type: 'tab', wid: 'p/1', props: { label: 'List' }, children: [{ type: 'fit', wid: 'p/2', props: { name: 'mods', rows: 1 }, children: [] }] },
    { type: 'tab', wid: 'p/3', props: { label: 'Other' }, children: [{ type: 'text', wid: 'p/4', props: { text: 'x' } }] }] };
  const pg = { id: 'core/mods', title: 'T', tree };
  const body = (el) => find(el, field('proleak-tabbody'));
  const first = body(page(pg, () => {}, React, {}));
  assert.ok(field('proleak-tabbody-fit')(first) && !field('scrollable')(first));
  assert.ok(find(first, field('proleak-fit-mods')));
  pg.tabs.tabs0 = 'Other';
  const other = body(page(pg, () => {}, React, {}));
  assert.ok(field('scrollable')(other) && !field('proleak-tabbody-fit')(other));
});

test('a heading can carry a plain tag after its badge', () => {
  const el = page({ id: 'p', title: 'T', tree: { type: 'heading', wid: 'p/1', props: { text: 'One', badge: 'Loaded', tone: 'good',
    tag: 'Not from the registry' } } }, () => {}, React, {});
  const spans = el.children[0].children.filter((c) => c && c.type === 'span');
  assert.deepStrictEqual(spans.map((s) => s.children[0]), ['Loaded', 'Not from the registry']);
  assert.ok(field('proleak-badge-tag')(spans[1]) && field('proleak-badge-neutral')(spans[1]));
});

test('an even fit list makes every row as tall as the tallest it has shown, and may then ask for more', () => {
  const sent = [];
  const pg = { id: 'core/mods', title: 'Mods', tree: { type: 'fit', wid: 'core/mods/1', props: { name: 'recordings', rows: 3, even: true }, children: [] } };
  const ref = find(page(pg, (m) => sent.push(m), React, {}), field('proleak-fit')).props.ref;
  const dom = fitDom([100, 140], 800, 100, 0);
  dom.children.forEach((r) => { r.style = {}; });
  ref(dom);
  assert.deepStrictEqual(dom.children.map((r) => r.style.minHeight), ['140px', '140px']);
  // Room 800 - 100 - 12 = 688 for rows of 140 and gaps of 10: 4, more than listed, asked for.
  assert.deepStrictEqual(sent, [{ op: 'fit', page: 'core/mods', name: 'recordings', rows: 4 }]);
  // A later page of shorter rows keeps them at the tallest height seen.
  const later = fitDom([90, 90], 800, 100, 0);
  later.children.forEach((r) => { r.style = {}; });
  ref(later);
  assert.deepStrictEqual(later.children.map((r) => r.style.minHeight), ['140px', '140px']);
});

test('a recording\'s units past one line end in dots that show them all in a tooltip', () => {
  const units = (n) => Array.from({ length: n }, (_, i) => ({ icon: 'u' + i + '.png', count: 1 }));
  const card = { value: 1, workers: 1, income: 1, leak_first: 0, leak_second: 0, build: units(20), opening: units(5) };
  const tree = { type: 'matches', wid: 'p/0', props: {}, children: [{ type: 'match', wid: 'p/1', props: { result: 'Won', card } }] };
  const el = page({ id: 'core/mods', title: 'T', tree }, () => {}, React, {});
  const lines = [];
  (function all(e) { if (e && typeof e === 'object') { if (field('build-container')(e)) { lines.push(e); } (e.children || []).forEach(all); } }(el));
  const build = lines[0].children;
  assert.strictEqual(build.length, 13);
  const more = build[12];
  assert.ok(field('proleak-match-more')(more));
  // The box: every unit as a big icon, ten a row, its count on it when more than one.
  const box = find(more, field('proleak-match-units'));
  assert.strictEqual(box.children.length, 20);
  assert.deepStrictEqual(box.props.style, { width: '394px', height: '90px' });
  assert.ok(box.children.every((u) => field('proleak-match-unit')(u) && u.children.length === 1));
  // A line that fits shows its units alone.
  assert.strictEqual(lines[1].children.filter(field('tower')).length, 5);
  assert.ok(!find(lines[1], field('proleak-match-more')));
});

test('a dropdown without a label is as wide as its longest text', () => {
  const width = (options, type) => find(page({ id: 'p', title: 'T', tree: { type: type || 'choice', wid: 'p/1',
    props: { label: '', options, value: type ? [] : options[0] } } }, () => {}, React, {}), field('proleak-dropdown')).props.style.width;
  assert.ok(parseFloat(width(['All', 'With a problem'])) > parseFloat(width(['All', 'Cut short'])));
  assert.ok(parseFloat(width(['Info', 'Warnings', 'Errors'], 'multi')) > parseFloat(width(['All', 'With a problem'])));
  const labelled = find(page({ id: 'p', title: 'T', tree: { type: 'choice', wid: 'p/1', props: { label: 'Mode', options: ['a'], value: 'a' } } },
    () => {}, React, {}), field('proleak-dropdown'));
  assert.strictEqual(labelled.props.style, undefined);
});

test('a tab with a part that scrolls on its own fills with it, which keeps to its end while there', () => {
  const tree = { type: 'tabs', wid: 'p/0', props: {}, children: [
    { type: 'tab', wid: 'p/1', props: { label: 'Logs' }, children: [{ type: 'bar', wid: 'p/2', props: {}, children: [] },
      { type: 'scroll', wid: 'p/3', props: {}, children: [{ type: 'text', wid: 'p/4', props: { text: 'x' } }] }] }] };
  const pg = { id: 'core/mods', title: 'T', tree };
  const el = page(pg, () => {}, React, {});
  const body = find(el, field('proleak-tabbody'));
  assert.ok(field('proleak-tabbody-fill')(body) && !field('scrollable')(body));
  const box = find(el, field('proleak-scroll'));
  const dom = { scrollTop: 0, scrollHeight: 900, clientHeight: 300 };
  box.props.ref(dom);
  assert.strictEqual(dom.scrollTop, 900);
  box.props.onScroll({ target: { scrollTop: 100, scrollHeight: 900, clientHeight: 300 } });
  const again = { scrollTop: 0, scrollHeight: 1000, clientHeight: 300 };
  find(page(pg, () => {}, React, {}), field('proleak-scroll')).props.ref(again);
  assert.strictEqual(again.scrollTop, 100);
  box.props.onScroll({ target: { scrollTop: 600, scrollHeight: 900, clientHeight: 300 } });
  const end = { scrollTop: 0, scrollHeight: 1000, clientHeight: 300 };
  find(page(pg, () => {}, React, {}), field('proleak-scroll')).props.ref(end);
  assert.strictEqual(end.scrollTop, 1000);
});

test('the units box opens below its dots, or above when the tab would cut it', () => {
  const { placeUnits } = require('../render.js');
  const saved = global.window;
  global.window = { innerHeight: 1000, getComputedStyle: () => ({ overflowY: 'hidden', overflow: '' }) };
  const view = { getBoundingClientRect: () => ({ bottom: 600 }), parentElement: null };
  const dots = (bottom) => {
    const on = new Set();
    return { on, parentElement: view, getBoundingClientRect: () => ({ bottom }),
      classList: { toggle: (c, yes) => { if (yes) { on.add(c); } else { on.delete(c); } } } };
  };
  const low = dots(520);
  placeUnits(low, 90);
  assert.ok(low.on.has('proleak-match-more-up'));
  const high = dots(200);
  placeUnits(high, 90);
  assert.ok(!high.on.has('proleak-match-more-up'));
  global.window = saved;
});

test('a heading with a tag lays out its tag at its right end', () => {
  const el = page({ id: 'p', title: 'T', tree: { type: 'heading', wid: 'p/1', props: { text: 'One', badge: 'Loaded', tag: 'Not from the registry' } } },
    () => {}, React, {});
  assert.ok(field('proleak-heading-tagged')(find(el, field('proleak-heading'))));
  const plain = page({ id: 'p', title: 'T', tree: { type: 'heading', wid: 'p/1', props: { text: 'One', badge: 'Loaded' } } }, () => {}, React, {});
  assert.ok(!field('proleak-heading-tagged')(find(plain, field('proleak-heading'))));
});

test('a hint is the game\'s "?" alone, its text the tooltip', () => {
  const el = page({ id: 'p', title: 'T', tree: { type: 'hint', wid: 'p/1', props: { text: 'Moves the old ones.' } } }, () => {}, React, {});
  const hint = find(el, field('proleak-hint'));
  assert.ok(field('simple-tooltip')(hint) && typeof hint.props.onMouseEnter === 'function');
  assert.strictEqual(find(hint, (e) => e.type === 'img').props.src, 'hud/img/small-icons/help.png');
  assert.deepStrictEqual(find(hint, field('tooltiptext')).children, ['Moves the old ones.']);
});

// The window changes size: the rows and the room change, and a list measured before measures again.
function resizableDom(rowHeights, top) {
  const dom = { bottom: 800, heights: rowHeights };
  const rect = (t, h) => ({ top: t, bottom: t + h, height: h });
  const rows = rowHeights.map((_, i) => ({
    style: {},
    getBoundingClientRect: () => {
      const y = top + dom.heights.slice(0, i).reduce((a, b) => a + b + 10, 0);
      return rect(y, dom.heights[i]);
    },
  }));
  const body = { className: 'proleak-tabbody', getBoundingClientRect: () => rect(0, dom.bottom) };
  const el = { parentNode: body, children: rows, nextSibling: null, getBoundingClientRect: () => rect(top, 0) };
  return { dom, el, rows };
}

test('after the window changes size a list measured before measures again, and may hold more rows', () => {
  const sent = [];
  const pg = { id: 'core/mods', title: 'Mods', tree: { type: 'fit', wid: 'core/mods/1',
    props: { name: 'mods', rows: 6, guess: false, even: true }, children: [] } };
  const el = find(page(pg, (m) => sent.push(m), React, {}), field('proleak-fit'));
  const { dom, el: list, rows } = resizableDom([100, 100], 100);
  el.props.ref(list);
  // Room: 800 - 100 - 12 = 688 for rows of 100 with gaps of 10: 6, as listed, so nothing is said.
  assert.deepStrictEqual(sent, []);
  assert.strictEqual(rows[0].style.minHeight, '100px');
  // A higher resolution: smaller rows in a taller tab. The rows' old height is dropped first.
  dom.bottom = 1100;
  dom.heights = [60, 60];
  pg.refit();
  assert.deepStrictEqual(sent, [{ op: 'fit', page: 'core/mods', name: 'mods', rows: 14 }]);
  assert.strictEqual(rows[0].style.minHeight, '60px');
  // A lower one: fewer.
  dom.bottom = 500;
  dom.heights = [100, 100];
  pg.refit();
  assert.deepStrictEqual(sent[1], { op: 'fit', page: 'core/mods', name: 'mods', rows: 3 });
});

test('a list no longer drawn is not measured again', () => {
  const sent = [];
  const pg = { id: 'core/mods', title: 'Mods', tree: { type: 'fit', wid: 'core/mods/1',
    props: { name: 'mods', rows: 6, guess: false, even: true }, children: [] } };
  const el = find(page(pg, (m) => sent.push(m), React, {}), field('proleak-fit'));
  const { dom, el: list } = resizableDom([100, 100], 100);
  el.props.ref(list);
  el.props.ref(null);
  dom.bottom = 1100;
  pg.refit();
  assert.deepStrictEqual(sent, []);
});

test('a sub-heading shows as a heading of its own class, a heading without the class', () => {
  const tree = { type: 'group', wid: 'p/0', props: {}, children: [
    { type: 'heading', wid: 'p/1', props: { text: 'Developer mode' } }, { type: 'heading', wid: 'p/2', props: { text: 'Plugins', sub: true } }] };
  const el = page({ id: 'core/mods', title: 'T', tree }, () => {}, React, {});
  assert.strictEqual(find(el, (e) => e.children && e.children.includes('Plugins')).props.className, 'proleak-heading proleak-subheading');
  assert.strictEqual(find(el, (e) => e.children && e.children.includes('Developer mode')).props.className, 'proleak-heading');
});

test('the lobby\'s teams stand side by side, each with its banner, count and slots', () => {
  const sent = [];
  const lea = { type: 'member', wid: 'c/3', props: { name: 'Lea', icon: 'hud/img/icons/Lea.png', state: 'In a game', tone: 'busy', tags: ['Leader', 'You'] }, children: [] };
  const tree = { type: 'teams', wid: 'c/1', props: {}, children: [
    { type: 'team', wid: 'c/2', props: { title: 'West team', side: 'west', count: 1, seats: 4 }, children: [
      { type: 'slot', wid: 'c/6', props: { number: 1, state: 'player' }, children: [lea] },
      { type: 'slot', wid: 'c/8', props: { number: 2, state: 'locked', join: false }, children: [] }] },
    { type: 'team', wid: 'c/4', props: { title: 'East team', side: 'east', count: 0, seats: 4 }, children: [
      { type: 'slot', wid: 'c/7', props: { number: 5, state: 'empty', join: true }, children: [
        { type: 'button', wid: 'c/5', props: { label: 'Lock', style: 'small' } }] },
      { type: 'slot', wid: 'c/9', props: { number: 6, state: 'empty', join: false }, children: [] }] }] };
  const el = page({ id: 'core/mods', title: 'Mods', tree }, (m) => sent.push(m), React, {});
  const teams = find(el, field('proleak-teams'));
  assert.strictEqual(teams.children.length, 2);
  assert.ok(field('proleak-team-west')(teams.children[0]) && field('proleak-team-east')(teams.children[1]));
  const head = find(teams.children[0], field('proleak-team-head'));
  assert.deepStrictEqual(head.children.map((c) => c.children[0]), ['West team', '1 of 4']);
  const lead = find(el, field('proleak-member'));
  assert.strictEqual(find(lead, field('proleak-member-avatar')).props.src, 'hud/img/icons/Lea.png');
  assert.strictEqual(find(lead, field('proleak-member-name')).children[0], 'Lea');
  // The name has its line to itself: the tags stand on the state's line, so a long name keeps its width.
  assert.deepStrictEqual(find(lead, field('proleak-member-line')).children.map((c) => c.props.className), ['proleak-member-name']);
  const meta = find(lead, field('proleak-member-meta'));
  assert.ok(find(meta, field('proleak-member-tag-leader')) && find(meta, field('proleak-member-tag-you')));
  assert.ok(field('proleak-badge-busy')(find(meta, field('proleak-member-state'))));
  // The button column stands on every card, empty or not.
  assert.deepStrictEqual(find(lead, field('proleak-member-actions')).children, []);
  const locked = find(teams.children[0], field('proleak-slot-locked'));
  assert.strictEqual(find(locked, field('proleak-slot-tile')).children[0].props.src, 'hud/img/shop/lock_big.png');
  assert.strictEqual(find(locked, field('proleak-slot-label')).children[0], 'Locked');
  const open = find(teams.children[1], field('proleak-slot-empty'));
  assert.strictEqual(find(open, field('proleak-slot-label')).children[0], 'Join');
  assert.ok(field('proleak-slot-join')(find(open, field('proleak-slot-tile'))));
  find(open, field('proleak-slot-tile')).props.onMouseDown();
  press(find(find(open, field('proleak-member-actions')), field('proleak-small')));
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'core/mods', wid: 'c/7', kind: 'click' }, { op: 'event', page: 'core/mods', wid: 'c/5', kind: 'click' }]);
  const closed = find(el, (e) => field('proleak-slot-empty')(e) && find(e, (x) => x.children && x.children[0] === 'Empty'));
  assert.ok(closed);
  assert.strictEqual(find(closed, field('proleak-slot-tile')).props.onMouseDown, undefined);
});

test('a lobby card dragged onto a zone that takes its kind reports the card, a short press drags nothing', () => {
  const sent = [];
  const pg = { id: 'core/mods', title: 'Mods', tree: { type: 'column', wid: 'd/0', props: {}, children: [
    { type: 'slot', wid: 'd/1', props: { number: 2, state: 'player' }, children: [
      { type: 'member', wid: 'd/2', props: { name: 'Ann', icon: '', state: 'In menu', tone: 'neutral', tags: [], drag: '42', kind: 'player' }, children: [] }] },
    { type: 'slot', wid: 'd/3', props: { number: 3, state: 'bot' }, children: [
      { type: 'member', wid: 'd/4', props: { name: 'ProLeak BOT', icon: '', state: 'Bot', tone: 'neutral', tags: [], drag: 'bot3', kind: 'bot' }, children: [] }] },
    { type: 'slot', wid: 'd/5', props: { number: 7, state: 'empty', join: true, drop: true, accepts: ['player', 'bot'] }, children: [] },
    { type: 'pool', wid: 'd/6', props: { title: 'No team', note: '', empty: true, drop: true, accepts: ['player'] }, children: [] }] } };
  const el = page(pg, (m) => sent.push(m), React, {});
  const ann = find(el, (e) => field('proleak-member')(e) && find(e, (x) => x.children && x.children[0] === 'Ann'));
  const bot = find(el, (e) => field('proleak-member')(e) && find(e, (x) => x.children && x.children[0] === 'ProLeak BOT'));
  const slot = find(el, field('proleak-slot-empty'));
  const pool = find(el, field('proleak-pool'));
  assert.ok(field('proleak-draggable')(ann) && field('proleak-drop-bot')(slot) && !field('proleak-drop-bot')(pool));
  const zone = (e) => ({ currentTarget: { className: e.props.className } });
  // Pressed and released without moving: a click, nothing dropped.
  ann.props.onMouseDown({ button: 0, clientX: 10, clientY: 10, target: {}, currentTarget: {} });
  slot.props.onMouseEnter(zone(slot));
  pg.dragEnd({});
  assert.deepStrictEqual(sent, []);
  ann.props.onMouseDown({ button: 0, clientX: 10, clientY: 10, target: {}, currentTarget: {} });
  pg.dragMove({ clientX: 40, clientY: 12 });
  slot.props.onMouseEnter(zone(slot));
  pg.dragEnd({});
  // A bot over No team: the pool does not take bots.
  bot.props.onMouseDown({ button: 0, clientX: 0, clientY: 0, target: {}, currentTarget: {} });
  pg.dragMove({ clientX: 30, clientY: 30 });
  pool.props.onMouseEnter(zone(pool));
  pg.dragEnd({});
  // A press on a card's button stays a click.
  ann.props.onMouseDown({ button: 0, clientX: 0, clientY: 0, target: { className: 'button proleak-small', parentNode: null }, currentTarget: {} });
  assert.strictEqual(pg.drag, null);
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'core/mods', wid: 'd/5', kind: 'change', value: '42' }]);
});

test('the lobby chat lists its lines and sends what is typed on Enter, then empties the field', () => {
  const sent = [];
  const tree = { type: 'chat', wid: 'h/1', props: { lines: [{ name: 'Lea', text: 'gl hf', me: false }, { name: 'Ann', text: 'ty', me: true }],
    placeholder: 'Say something to the lobby', most: 200 } };
  const el = page({ id: 'core/mods', title: 'Mods', tree }, (m) => sent.push(m), React, {});
  const lines = find(el, field('proleak-chat-lines'));
  assert.deepStrictEqual(lines.children.map((l) => find(l, field('proleak-chat-text')).children[0]), ['gl hf', 'ty']);
  assert.ok(field('proleak-chat-mine')(lines.children[1]));
  const input = find(el, field('proleak-chat-input'));
  assert.strictEqual(input.props.maxLength, 200);
  const target = { value: '  ' };
  input.props.onKeyDown({ keyCode: 13, target });
  target.value = 'see you';
  input.props.onKeyDown({ keyCode: 65, target });
  input.props.onKeyDown({ keyCode: 13, target });
  assert.strictEqual(target.value, '');
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'core/mods', wid: 'h/1', kind: 'change', value: 'see you' }]);
  const none = page({ id: 'core/mods', title: 'Mods', tree: { type: 'chat', wid: 'h/1', props: { lines: [] } } }, () => {}, React, {});
  assert.strictEqual(find(none, field('proleak-chat-empty')).children[0], 'No messages yet.');
});

test('the lobby\'s pool holds its players in rows of four under its head and says when it is empty', () => {
  const sent = [];
  const tree = { type: 'pool', wid: 'p/1', props: { title: 'No team', note: 'Wait here.', empty: false }, children: [
    { type: 'button', wid: 'p/2', props: { label: 'Move here', style: 'small' } },
    { type: 'member', wid: 'p/3', props: { name: 'Bob', icon: 'hud/img/icons/DefaultAvatar.png', state: 'In menu', tone: 'neutral', tags: [] }, children: [] }] };
  const el = page({ id: 'core/mods', title: 'Mods', tree }, (m) => sent.push(m), React, {});
  const pool = find(el, field('proleak-pool'));
  const head = find(pool, field('proleak-pool-head'));
  assert.deepStrictEqual([find(head, field('proleak-pool-title')).children[0], find(head, field('proleak-pool-note')).children[0]], ['No team', 'Wait here.']);
  press(find(head, field('proleak-small')));
  assert.deepStrictEqual(sent, [{ op: 'event', page: 'core/mods', wid: 'p/2', kind: 'click' }]);
  assert.strictEqual(find(find(pool, field('proleak-pool-grid')), field('proleak-member-name')).children[0], 'Bob');
  const none = page({ id: 'core/mods', title: 'Mods', tree: { type: 'pool', wid: 'p/1', props: { title: 'No team', note: '', empty: true }, children: [] } },
    () => {}, React, {});
  assert.strictEqual(find(none, field('proleak-pool-empty')).children[0], 'Nobody is waiting.');
});
