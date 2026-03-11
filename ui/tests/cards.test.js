'use strict';
const test = require('node:test');
const assert = require('node:assert');
const Cards = require('../cards.js');

const React = {
  createElement: (type, props, ...children) => ({ type, props: props || {}, children: children.length === 1 && Array.isArray(children[0]) ? children[0] : children }),
  createClass: (spec) => spec,
};

const CARD = { id: 'a.b:rev', title: 'Reverse <weekly>', subtitle: 'Attack & defend.', image: 'x.png', tooltip: 'Two lanes.\nNo kings.',
  hue: 120, info: 'Rules', info_popup: 'Attack the build.\n\n- One\n- Two' };

test('a card shows as the game card with its text escaped and its tooltip lines kept for the cursor', () => {
  const [item] = Cards.items([CARD], () => {}, () => {});
  assert.strictEqual(item.displayName, 'Reverse &lt;weekly&gt;');
  assert.strictEqual(item.description, 'Attack &amp; defend.');
  // The game's own tooltip sits fixed on the card's top edge: ProLeak's follows the cursor instead.
  assert.deepStrictEqual([item.tip, item.disabledTooltip], ['Two lanes.<br>No kings.', '']);
  assert.strictEqual(item.extraClasses, 'proleak-card proleak-card-0 proleak-hue-120');
  assert.strictEqual(item.proleak, true);
});

test('a card plays its mode and its link opens its information', () => {
  const played = [];
  const shown = [];
  const [item] = Cards.items([CARD], (c) => played.push(c.id), (c) => shown.push(c.id));
  item.behavior();
  item.attachedLinkAction();
  assert.deepStrictEqual([played, shown, item.attachedLinkText], [['a.b:rev'], ['a.b:rev'], 'Rules']);
  const [bare] = Cards.items([{ id: 'p:m', title: 'M', subtitle: 'S', image: 'y.png' }], () => {}, () => {});
  assert.strictEqual(bare.attachedLinkText, undefined);
  assert.deepStrictEqual([bare.tip, bare.disabledTooltip], ['', '']);
  assert.strictEqual(bare.extraClasses, 'proleak-card proleak-card-0 proleak-hue-' + Cards.DefaultHue);
});

test('a hue turns the cyan glow and the lit edge once for each hue in use', () => {
  const rules = Cards.hueRules([CARD, { hue: 120 }, {}]).split('\n');
  assert.strictEqual(rules.length, 2);
  assert.ok(rules[0].startsWith('.proleak-hue-120 .billboard-video-bg{-webkit-filter:hue-rotate(-60deg);filter:hue-rotate(-60deg)}'));
  assert.ok(rules[1].startsWith('.proleak-hue-275 .billboard-video-bg{-webkit-filter:hue-rotate(95deg)'));
  // The game's teal edge turned by the same angle keeps its lightness.
  assert.deepStrictEqual(Cards.rotate([54, 89, 102], 0), [54, 89, 102]);
  assert.deepStrictEqual(Cards.rotate([255, 0, 0], 120), [0, 255, 0]);
});

test('the information popup lays out the paragraphs and lists as the game FAQ', () => {
  const popup = Cards.infoPopup(React, CARD);
  assert.strictEqual(popup.props.className, 'faq-container');
  const left = popup.children[0].children[0];
  assert.strictEqual(left.props.className, 'left');
  const [title, para, list] = left.children;
  assert.deepStrictEqual([title.props.className, title.children], ['title category', ['Rules']]);
  assert.deepStrictEqual(para.children, ['Attack the build.']);
  assert.strictEqual(list.type, 'ul');
  assert.deepStrictEqual(list.children.map((li) => li.children[0]), ['One', 'Two']);
});

function menu() {
  const game = { gameMenu: true };
  const spec = Cards.menuClass(React, game, () => ({ BillboardMenuButton: 'Button', StandardMenuButton: 'Std', back: 'Back' }));
  return { spec, game };
}

function render(spec, props, state) {
  return spec.render.call({ props, state: state || spec.getInitialState() });
}

test('a card screen without ProLeak cards is the game menu', () => {
  const { spec, game } = menu();
  const out = render(spec, { items: [{ menuId: 1, name: 'tutorial' }] });
  assert.strictEqual(out.type, game);
});

test('ProLeak cards keep the regular layout whatever their number, wide as the game cards alone make it', () => {
  const { spec } = menu();
  const own = [1, 2, 3, 4].map((i) => ({ menuId: i, name: 'g' + i }));
  const ours = Cards.items(Array.from({ length: 6 }, (_, i) => ({ id: 'p:m' + i, title: 'M', subtitle: 'S' })), () => {}, () => {});
  const out = render(spec, { items: own.concat(ours) });
  const billboards = out.children[0].children[0];
  assert.strictEqual(billboards.props.className, 'billboards wide');
  const list = billboards.children[0];
  assert.deepStrictEqual([list.props.className, list.props.style], ['regular-billboards', { width: 'auto', margin: 'auto' }]);
  assert.strictEqual(list.children.length, 10);
  assert.ok(list.children.every((b) => b.type === 'Button' && b.props.widthOverride === ''));
  const five = render(spec, { items: own.concat([{ menuId: 5, name: 'g5' }], ours) });
  assert.strictEqual(five.children[0].children[0].props.className, 'billboards');
});

test('cards that wrap at full size shrink into rows, and stay so while their number holds', () => {
  const { spec } = menu();
  const items = Cards.items([{ id: 'p:m', title: 'M', subtitle: 'S' }], () => {}, () => {});
  const states = [];
  const self = { props: { items }, state: spec.getInitialState(), setState: (s) => { states.push(s); self.state = s; },
    refs: { list: { children: [{ offsetTop: 0 }, { offsetTop: 0 }] } } };
  spec.measure.call(self);
  assert.deepStrictEqual(states, []);
  self.refs.list.children[1].offsetTop = 420;
  spec.measure.call(self);
  assert.deepStrictEqual(states, [{ rows: true, count: 2 }]);
  const list = spec.render.call(self).children[0].children[0].children[0];
  assert.strictEqual(list.props.className, 'regular-billboards proleak-card-rows');
  // The smaller cards fit one row again: the rows stay, or the screen would flip back and forth.
  self.refs.list.children[1].offsetTop = 0;
  spec.measure.call(self);
  assert.strictEqual(states.length, 1);
  // Another number of cards is measured again at full size.
  self.refs.list.children.push({ offsetTop: 0 });
  spec.measure.call(self);
  spec.measure.call(self);
  assert.deepStrictEqual(states.slice(1), [{ rows: false, count: 3 }]);
});

test('a card tooltip follows the cursor, flipping where it would leave the screen', () => {
  assert.deepStrictEqual(Cards.tipPlace(100, 100, 200, 50, 1920, 1080), { left: 118, top: 122 });
  assert.deepStrictEqual(Cards.tipPlace(1800, 1050, 200, 50, 1920, 1080), { left: 1582, top: 978 });
  const list = { className: 'regular-billboards' };
  const card = { className: 'button simple-tooltip billboard proleak-card proleak-card-12 proleak-hue-120', parentNode: list };
  const img = { className: 'big', parentNode: { className: { baseVal: '' }, parentNode: card } };
  assert.deepStrictEqual([Cards.cardAt(img, list), Cards.cardAt(list, list), Cards.cardAt({ className: 'proleak-card-1x', parentNode: list }, list)], [12, -1, -1]);
});

test('the tooltip shows the hovered card its own text and hides off the cards', () => {
  const { spec } = menu();
  const items = Cards.items([{ id: 'p:a', title: 'A', subtitle: 'S' }, { id: 'p:b', title: 'B', subtitle: 'S', tooltip: 'Line <one>\nTwo' }], () => {}, () => {});
  global.window = { innerWidth: 1920, innerHeight: 1080 };
  try {
    const tip = { style: {}, innerHTML: '', offsetWidth: 100, offsetHeight: 40 };
    const list = { className: 'regular-billboards' };
    const self = { props: { items }, refs: { tip, list } };
    spec.moveTip.call(self, { target: { className: 'proleak-card proleak-card-1', parentNode: list }, clientX: 10, clientY: 20 });
    assert.deepStrictEqual([tip.innerHTML, tip.style], ['Line &lt;one&gt;<br>Two', { display: 'block', left: '28px', top: '42px' }]);
    spec.moveTip.call(self, { target: { className: 'proleak-card proleak-card-0', parentNode: list }, clientX: 10, clientY: 20 });
    assert.strictEqual(tip.style.display, 'none');
    spec.moveTip.call(self, { target: { className: 'proleak-card proleak-card-1', parentNode: list }, clientX: 10, clientY: 20 });
    spec.hideTip.call(self);
    assert.strictEqual(tip.style.display, 'none');
  } finally { delete global.window; }
});
