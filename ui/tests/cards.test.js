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

test('a card shows as the game card with its text escaped and its tooltip below its description as the PvE card', () => {
  const [item] = Cards.items([CARD], () => {}, () => {});
  assert.strictEqual(item.displayName, 'Reverse &lt;weekly&gt;');
  assert.strictEqual(item.description, '<span class="simple-tooltip tab-tooltip-below" style="cursor: help;">'
    + '<span class="proleak-card-subtitle">Attack &amp; defend.</span><span class="tooltiptext wider">Two lanes.<br>No kings.</span></span>');
  assert.strictEqual(item.disabledTooltip, '');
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
  assert.deepStrictEqual([bare.description, bare.disabledTooltip], ['<span class="proleak-card-subtitle">S</span>', '']);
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

function render(spec, props, screen) {
  global.window = { innerWidth: (screen || [1920])[0], innerHeight: (screen || [0, 1080])[1] };
  try { return spec.render.call({ props }); } finally { delete global.window; }
}

test('a card screen without ProLeak cards is the game menu', () => {
  const { spec, game } = menu();
  const out = render(spec, { items: [{ menuId: 1, name: 'tutorial' }] });
  assert.strictEqual(out.type, game);
});

test('ProLeak cards keep the regular layout while they fit one row, wide as the game cards alone make it', () => {
  const { spec } = menu();
  const own = [1, 2, 3, 4].map((i) => ({ menuId: i, name: 'g' + i }));
  const ours = Cards.items(Array.from({ length: 2 }, (_, i) => ({ id: 'p:m' + i, title: 'M', subtitle: 'S' })), () => {}, () => {});
  const out = render(spec, { items: own.concat(ours) });
  const billboards = out.children[0].children[0];
  assert.strictEqual(billboards.props.className, 'billboards wide');
  const list = billboards.children[0];
  assert.deepStrictEqual([list.props.className, list.props.style], ['regular-billboards', { width: 'auto', margin: 'auto' }]);
  assert.strictEqual(list.children.length, 6);
  assert.ok(list.children.every((b) => b.type === 'Button' && b.props.widthOverride === ''));
  const five = render(spec, { items: own.concat([{ menuId: 5, name: 'g5' }], ours) });
  assert.strictEqual(five.children[0].children[0].props.className, 'billboards');
});

function cards(n) {
  return Cards.items(Array.from({ length: n }, (_, i) => ({ id: 'p:m' + i, title: 'M', subtitle: 'S' })), () => {}, () => {});
}

function listOf(spec, items, screen) {
  return render(spec, { items }, screen).children[0].children[0].children[0];
}

test('past one row at the game size the cards shrink into even rows of at most six, and past two rows they scroll', () => {
  const { spec } = menu();
  const own = [1, 2, 3, 4].map((i) => ({ menuId: i, name: 'g' + i }));
  assert.strictEqual(Cards.RowCards, 6);
  const six = listOf(spec, own.concat(cards(2)), [1920, 1080]);
  assert.deepStrictEqual([six.props.className, six.props.style], ['regular-billboards', { width: 'auto', margin: 'auto' }]);
  // 10 cards: two rows of 5, each card 14vh plus 2vw (151.2 + 38.4) and a spare pixel wide.
  assert.deepStrictEqual(Cards.rowsFor(10), { rows: 2, perRow: 5 });
  const ten = listOf(spec, own.concat(cards(6)), [1920, 1080]);
  assert.deepStrictEqual([ten.props.className, ten.props.style], ['regular-billboards proleak-card-rows', { width: '954px', margin: 'auto' }]);
  assert.deepStrictEqual([Cards.rowsFor(7), Cards.rowsFor(12), Cards.rowsFor(13)],
    [{ rows: 2, perRow: 4 }, { rows: 2, perRow: 6 }, { rows: 3, perRow: 5 }]);
  assert.strictEqual(listOf(spec, own.concat(cards(8)), [1920, 1080]).props.className, 'regular-billboards proleak-card-rows');
  assert.strictEqual(listOf(spec, own.concat(cards(9)), [1920, 1080]).props.className,
    'regular-billboards proleak-card-rows proleak-card-scroll');
});

// A long title and subtitle stay inside their card, cut at its foot.
test('the smaller card size in the style sheet is the one rows are counted with, every card as tall', () => {
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.match(css, /proleak-card-rows \.button\.billboard img\.big \{ width: 14vh; max-width: 14vh; \}/);
  assert.match(css, /proleak-card-rows \.billboard-border \{ margin: 1vh 1vw 7vh; \}/);
  // Every card as tall as the picture (14vh at 422 / 300) and the description together.
  const px = (rule) => Number(new RegExp(rule).exec(css)[1]);
  const picture = px('proleak-card-rows \\.button\\.billboard img\\.big \\{ height: ([0-9.]+)vh; \\}');
  const text = px('proleak-card-rows \\.button\\.billboard \\.billboard-description \\{ height: ([0-9.]+)vh; \\}');
  const card = px('proleak-card-rows \\.button\\.billboard \\{ height: ([0-9.]+)vh; max-height: [0-9.]+vh; \\}');
  assert.strictEqual(picture, Math.round(14 * 422 / 300 * 10) / 10);
  assert.strictEqual(Math.round((picture + text) * 10) / 10, card);
});

// The tooltip lies in the description box: a box around it that cuts what overflows would cut it at
// the card's foot. The title and the subtitle are cut in boxes of their own.
test('nothing around a smaller card\'s tooltip cuts it, its title and subtitle cut in their own boxes', () => {
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const rules = css.split('}').filter((r) => /proleak-card-rows/.test(r) && /overflow:\s*hidden/.test(r))
    .map((r) => r.split('{')[0].trim());
  assert.deepStrictEqual(rules, ['.billboards .regular-billboards.proleak-card-rows .button.billboard .name',
    '.billboards .regular-billboards.proleak-card-rows .button.billboard .proleak-card-subtitle']);
  const [item] = Cards.items([CARD], () => {}, () => {});
  assert.ok(item.description.indexOf('</span><span class="tooltiptext') > 0);
});

// A scrolling list cuts what passes its right edge, and the tooltip is wider than a card.
test('in rows, the cards in the right half of each row open their tooltip leftwards', () => {
  const { spec } = menu();
  const own = [1, 2, 3, 4].map((i) => ({ menuId: i, name: 'g' + i }));
  const left = (list) => list.children.map((b, i) => (/ proleak-tip-left$/.test(b.props.extraClasses) ? i : -1)).filter((i) => i >= 0);
  // 13 cards: three rows of 5 (the last holds 3), scrolling.
  const thirteen = listOf(spec, own.concat(cards(9)), [1920, 1080]);
  assert.match(thirteen.props.className, /proleak-card-scroll/);
  assert.deepStrictEqual(left(thirteen), [3, 4, 8, 9]);
  assert.ok(thirteen.children[5].props.extraClasses.indexOf('proleak-card proleak-card-1 ') === 0);
  assert.deepStrictEqual(left(listOf(spec, own.concat(cards(2)), [1920, 1080])), []);
  const css = require('node:fs').readFileSync(require('node:path').join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.match(css, /\.billboard\.proleak-tip-left \.tab-tooltip-below \.tooltiptext \{ left: auto; right: 0; \}/);
});

// The setup window as the game draws it: its state, and its tree after each change.
function setupWindow(setup, buttons) {
  const played = [];
  let closed = 0;
  const Setup = Cards.setupClass(React, () => buttons || {}, (choice, mode) => played.push([choice, mode]), () => { closed += 1; });
  const w = Object.assign({ props: { setup, mode: 'proleak:classic' }, setState(c) { Object.assign(this.state, c); } }, Setup);
  w.state = w.getInitialState();
  const nodes = () => (function all(n) {
    if (!n || typeof n !== 'object') { return []; }
    return [n].concat(...[].concat(n.children || []).map(all));
  }(w.render()));
  const byText = (text) => nodes().find((n) => n.children && n.children[0] === text
    || n.props && n.props.displayName === text);
  return { w, played, nodes, byText, closed: () => closed };
}

const SETUP = { teams: null, cheats: false, special_mode: null, arcade_modes: [], gold_rush: false, income_and_chill: false,
  special_modes: ['giga_mercs', 'leak_2_win'], arcade_mode_names: ['x2', 'fog'] };

test('the setup window opens on the last choice, the game modes off when none is set', () => {
  const t = setupWindow(SETUP);
  assert.deepStrictEqual(Cards.choiceOf(t.w.state), { teams: null, cheats: false, special_mode: null, arcade_modes: [], gold_rush: false,
    income_and_chill: false });
  assert.strictEqual(t.w.state.modes, false);
  // No mode rows while the game modes are off.
  assert.strictEqual(t.byText('Special mode'), undefined);
  const kept = setupWindow(Object.assign({}, SETUP, { teams: 4, arcade_modes: ['fog'] }));
  assert.deepStrictEqual([kept.w.state.teams, kept.w.state.modes], [4, true]);
  assert.ok(kept.byText('Special mode'));
});

test('the players, the cheats and each mode are picked in the window, and Play sends them', () => {
  const t = setupWindow(SETUP);
  t.byText('2v2').props.onMouseDown();
  t.byText('Off').props.onMouseDown();           // the cheats' toggle, first of the two
  assert.strictEqual(t.w.state.cheats, true);
  const toggles = t.nodes().filter((n) => n.props && /toggle-button/.test(n.props.className));
  toggles[1].props.onMouseDown();                 // the game modes
  t.byText('None').props.onMouseDown();            // opens the special modes' list
  assert.strictEqual(t.w.state.open, true);
  t.byText('Leak 2 Win').props.onMouseDown();
  t.byText('Fog').props.onMouseDown();
  t.byText('Play').props.onMouseDown();
  assert.deepStrictEqual(t.played, [[{ teams: 2, cheats: true, special_mode: 'leak_2_win', arcade_modes: ['fog'], gold_rush: false,
    income_and_chill: false }, 'proleak:classic']]);
  // Turning the game modes off leaves every mode out of the choice, and Back closes the window.
  t.w.setState({ modes: false });
  assert.deepStrictEqual(Cards.choiceOf(t.w.state).arcade_modes, []);
  t.byText('Back').props.onMouseDown();
  assert.strictEqual(t.closed(), 1);
});

test('Gold Rush waits for a side of more than two players, the classic map', () => {
  const t = setupWindow(Object.assign({}, SETUP, { income_and_chill: true }));
  const rush = () => t.nodes().filter((n) => n.props && /toggle-button/.test(n.props.className))[2];
  assert.ok(/disabled/.test(rush().props.className));
  assert.strictEqual(rush().props.onMouseDown, null);
  t.w.setState({ teams: 4 });
  assert.ok(!/disabled/.test(rush().props.className));
});

test('the window\'s Play and Back are the game\'s own buttons when it has them', () => {
  function EmphasizedMenuButton() {}
  function StandardMenuButton() {}
  const t = setupWindow(SETUP, { EmphasizedMenuButton, StandardMenuButton });
  assert.strictEqual(t.byText('Play').type, EmphasizedMenuButton);
  assert.strictEqual(t.byText('Back').type, StandardMenuButton);
  t.byText('Play').props.behavior();
  assert.strictEqual(t.played.length, 1);
});
