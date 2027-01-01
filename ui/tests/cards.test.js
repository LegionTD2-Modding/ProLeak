'use strict';
const test = require('node:test');
const assert = require('node:assert');
const Cards = require('../cards.js');

const React = {
  createElement: (type, props, ...children) => ({ type, props: props || {}, children: children.length === 1 && Array.isArray(children[0]) ? children[0] : children }),
  createClass: (spec) => spec,
};

const CARD = { id: 'a.b:rev', title: 'Weekly <Revenge>', subtitle: 'Attack & defend.', image: 'x.png', tooltip: 'Two lanes.\nNo kings.',
  hue: 120, info: 'Rules', info_popup: 'Attack the build.\n\n- One\n- Two' };

test('a card shows as the game card with its text escaped and its tooltip below its description as the PvE card', () => {
  const [item] = Cards.items([CARD], () => {}, () => {});
  assert.strictEqual(item.displayName, 'Weekly &lt;Revenge&gt;');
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

test('a card the lobby cannot play is greyed with its reason, and one whose plugin members lack asks them to install it', () => {
  const asked = [];
  const shown = [];
  const [off, ask, on] = Cards.items([
    { id: 'p:a', title: 'A', subtitle: 'S', card: { enabled: false, reason: 'A is for 1 player. The lobby has <2>.', ask_install: [], leader_updates: false } },
    { id: 'p:b', title: 'B', subtitle: 'S', info: 'Rules', info_popup: 'x',
      card: { enabled: false, reason: "Ann doesn't have B.", ask_install: ['76561198000000002'], leader_updates: false } },
    { id: 'p:c', title: 'C', subtitle: 'S', info: 'Rules', info_popup: 'x', card: { enabled: true, reason: '', ask_install: [], leader_updates: false } },
  ], () => {}, (c) => shown.push(c.id), (c) => asked.push(c.id));
  assert.deepStrictEqual([off.disabled, off.disabledTooltip, off.attachedLinkText], [true, 'A is for 1 player. The lobby has &lt;2&gt;.', undefined]);
  assert.deepStrictEqual([ask.disabled, ask.attachedLinkText], [true, 'Ask to install']);
  ask.attachedLinkAction();
  assert.deepStrictEqual([on.disabled, on.disabledTooltip, on.attachedLinkText], [false, '', 'Rules']);
  on.attachedLinkAction();
  assert.deepStrictEqual([asked, shown], [['p:b'], ['p:c']]);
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

// The tooltip is wider than a card: opened rightwards from a card near the screen's right edge,
// or in a scrolling list that cuts what passes its right edge, it would be cut.
test('the cards in the right half of each row, or of the one row, open their tooltip leftwards', () => {
  const { spec } = menu();
  const own = [1, 2, 3, 4].map((i) => ({ menuId: i, name: 'g' + i }));
  const left = (list) => list.children.map((b, i) => (/ proleak-tip-left$/.test(b.props.extraClasses) ? i : -1)).filter((i) => i >= 0);
  // 13 cards: three rows of 5 (the last holds 3), scrolling.
  const thirteen = listOf(spec, own.concat(cards(9)), [1920, 1080]);
  assert.match(thirteen.props.className, /proleak-card-scroll/);
  assert.deepStrictEqual(left(thirteen), [3, 4, 8, 9]);
  assert.ok(thirteen.children[5].props.extraClasses.indexOf('proleak-card proleak-card-1 ') === 0);
  // One row of 6 at the game's size: the last three open leftwards, as at 1920 by 1080.
  assert.deepStrictEqual(left(listOf(spec, own.concat(cards(2)), [1920, 1080])), [3, 4, 5]);
  assert.deepStrictEqual(left(listOf(spec, own.concat(cards(1)), [1920, 1080])), [3, 4]);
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

const SETUP = { teams: null, cheats: false, experimental: [], special_mode: null, arcade_modes: [], gold_rush: false, income_and_chill: false,
  special_modes: ['giga_mercs', 'leak_2_win'], arcade_mode_names: ['x2', 'fog'], experimental_names: ['random_spawns', 'shared_luck'] };

test('the setup window opens on the last choice, the game modes off when none is set', () => {
  const t = setupWindow(SETUP);
  assert.deepStrictEqual(Cards.choiceOf(t.w.state), { teams: null, cheats: false, experimental: [], special_mode: null, arcade_modes: [], gold_rush: false,
    income_and_chill: false });
  assert.strictEqual(t.w.state.modes, false);
  // No mode rows while the game modes are off.
  assert.strictEqual(t.byText('Special mode'), undefined);
  const kept = setupWindow(Object.assign({}, SETUP, { teams: 4, arcade_modes: ['fog'] }));
  assert.deepStrictEqual([kept.w.state.teams, kept.w.state.modes], [4, true]);
  assert.ok(kept.byText('Special mode'));
});

// The window's controls of one kind (a class of theirs), in the order they show.
function controls(t, kind) {
  return t.nodes().filter((n) => n.props && new RegExp('(^| )' + kind + '( |$)').test(n.props.className || ''));
}

// A dropdown's item by its text.
function item(t, text) { return controls(t, 'dropdown-item').find((n) => n.children.indexOf(text) >= 0); }

test('the players, the cheats and each mode are picked in the window, and Play sends them', () => {
  const t = setupWindow(SETUP);
  t.byText('2v2').props.onMouseDown();
  controls(t, 'proleak-setup-switch')[0].props.onMouseDown();   // the cheats
  assert.strictEqual(t.w.state.cheats, true);
  controls(t, 'proleak-setup-switch')[1].props.onMouseDown();   // the game modes
  controls(t, 'dropdown-button')[1].props.onMouseDown(); // opens the special modes' list
  assert.strictEqual(t.w.state.open, 'special');
  item(t, 'Leak 2 Win').props.onMouseDown();
  assert.strictEqual(t.w.state.open, null);
  controls(t, 'dropdown-button')[2].props.onMouseDown(); // the arcade modes' list
  item(t, 'Fog').props.onMouseDown();
  t.byText('Play').props.onMouseDown();
  assert.deepStrictEqual(t.played, [[{ teams: 2, cheats: true, experimental: [], special_mode: 'leak_2_win', arcade_modes: ['fog'], gold_rush: false,
    income_and_chill: false }, 'proleak:classic']]);
  // Turning the game modes off leaves every mode out of the choice, and Back closes the window.
  t.w.setState({ modes: false });
  assert.deepStrictEqual(Cards.choiceOf(t.w.state).arcade_modes, []);
  t.byText('Back').props.onMouseDown();
  assert.strictEqual(t.closed(), 1);
});

test('the players offer Solo, 1v1, 2v2 and 4v4, and 1v1 is sent as one a side', () => {
  const t = setupWindow(SETUP);
  assert.deepStrictEqual(controls(t, 'proleak-setup-pick').map((n) => n.children[0]), ['Solo', '1v1', '2v2', '4v4']);
  t.byText('1v1').props.onMouseDown();
  t.byText('Play').props.onMouseDown();
  assert.strictEqual(t.played[0][0].teams, 1);
  assert.strictEqual(setupWindow(Object.assign({}, SETUP, { teams: 1 })).w.state.teams, 1);
  // A count the window does not offer (3v3, from the config) opens on Solo.
  assert.strictEqual(setupWindow(Object.assign({}, SETUP, { teams: 3 })).w.state.teams, null);
});

test('each row has the game\'s "?" beside its label, its text in the tooltip', () => {
  const t = setupWindow(Object.assign({}, SETUP, { gold_rush: true }));
  const rows = controls(t, 'proleak-setup-row');
  assert.strictEqual(rows.length, 8);
  rows.forEach((row) => {
    const label = row.children[0];
    const help = label.children[1];
    assert.ok(/simple-tooltip proleak-help/.test(help.props.className));
    assert.strictEqual(help.children[0].props.src, 'hud/img/small-icons/help.png');
    assert.ok(help.children[1].children[0].length > 40);
  });
  assert.match(rows[1].children[0].children[1].children[1].children[0], /^The sandbox: 10000 gold and mythium/);
  assert.strictEqual(controls(t, 'proleak-setup-hint').length, 0);
});

test('the arcade modes tick in and out of a dropdown that stays open, in the order they are listed', () => {
  const t = setupWindow(Object.assign({}, SETUP, { arcade_modes: ['fog'] }));
  const arcade = () => controls(t, 'dropdown-button')[2];
  assert.strictEqual(arcade().children[0].children[0], 'Fog');
  arcade().props.onMouseDown();
  item(t, 'X2').props.onMouseDown();
  assert.strictEqual(t.w.state.open, 'arcade');
  assert.deepStrictEqual(t.w.state.arcade, ['x2', 'fog']);
  assert.strictEqual(arcade().children[0].children[0], 'X2, Fog');
  assert.deepStrictEqual(controls(t, 'proleak-tick').map((n) => n.children[0]), ['', '', '\u2713', '\u2713']);
  item(t, 'Fog').props.onMouseDown();
  item(t, 'X2').props.onMouseDown();
  assert.deepStrictEqual(t.w.state.arcade, []);
  assert.strictEqual(arcade().children[0].children[0], 'None');
  // Clicking beside the panel closes it.
  controls(t, 'hide-popup-backer')[2].props.onMouseDown();
  assert.strictEqual(t.w.state.open, null);
});

test('Gold Rush turns on whatever the players, the 2v2 map included', () => {
  for (const teams of [null, 1, 2, 4]) {
    const t = setupWindow(Object.assign({}, SETUP, { teams, income_and_chill: true }));
    const rush = controls(t, 'proleak-setup-switch')[2];
    rush.props.onMouseDown();
    t.byText('Play').props.onMouseDown();
    assert.strictEqual(t.played[0][0].gold_rush, true);
  }
});

test('a hovered control shows whole above the picked one beside it', () => {
  const css = require('fs').readFileSync(require('path').join(__dirname, '..', 'proleak.css'), 'utf8');
  const rule = (selector) => css.slice(css.indexOf(selector + ' {')).split('}')[0];
  const layer = (text) => Number((/z-index: (\d+)/.exec(text) || [0, 0])[1]);
  const hovered = rule('.proleak-setup .proleak-setup-controls .button:hover');
  assert.match(hovered, /position: relative/);
  assert.ok(layer(hovered) > layer(rule('.proleak-setup .proleak-setup-segments .button.picked')));
  assert.ok(layer(hovered) < layer(rule('.proleak-setup-dropdown .dropdown-panel')));
});

test('the experimental features of the lanes show by name and play with any team size', () => {
  const names = ['random_spawns', 'shared_luck', 'no_enemy_team', 'every_lane'];
  const t = setupWindow(Object.assign({}, SETUP, { teams: 2, experimental_names: names, experimental: ['no_enemy_team', 'every_lane'] }));
  assert.ok(t.byText('No enemy team, Control every lane'));
  t.byText('Play').props.onMouseDown();
  assert.deepStrictEqual([t.played[0][0].teams, t.played[0][0].cheats, t.played[0][0].experimental], [2, false, ['no_enemy_team', 'every_lane']]);
});

test('the experimental features tick in a dropdown with the game modes off, open as last set, and Reset unticks them', () => {
  const t = setupWindow(SETUP);
  assert.ok(t.byText('Experimental features'));
  const features = () => controls(t, 'dropdown-button')[0];
  assert.strictEqual(features().children[0].children[0], 'None');
  features().props.onMouseDown();
  item(t, 'Shared luck').props.onMouseDown();
  item(t, 'Random wave spawns').props.onMouseDown();
  assert.strictEqual(t.w.state.open, 'experimental');
  assert.strictEqual(features().children[0].children[0], 'Random wave spawns, Shared luck');
  t.byText('Play').props.onMouseDown();
  assert.deepStrictEqual([t.played[0][0].experimental, t.w.state.modes], [['random_spawns', 'shared_luck'], false]);
  const kept = setupWindow(Object.assign({}, SETUP, { experimental: ['shared_luck'] }));
  assert.deepStrictEqual(Cards.choiceOf(kept.w.state).experimental, ['shared_luck']);
  kept.byText('Reset').props.onMouseDown();
  assert.deepStrictEqual(Cards.choiceOf(kept.w.state).experimental, []);
});

test('Reset puts the ProLeak Local window back to a plain solo game', () => {
  const t = setupWindow(Object.assign({}, SETUP, { teams: 4, cheats: true, experimental: [], special_mode: 'giga_mercs', arcade_modes: ['fog'], gold_rush: true }));
  t.byText('Reset').props.onMouseDown();
  t.byText('Play').props.onMouseDown();
  assert.deepStrictEqual(t.played[0][0], { teams: null, cheats: false, experimental: [], special_mode: null, arcade_modes: [], gold_rush: false, income_and_chill: false });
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

// A mode's options window as the game draws it.
function optionsWindow(rows) {
  const played = [];
  let closed = 0;
  const Options = Cards.optionsClass(React, () => ({}), (values, mode) => played.push([values, mode]), () => { closed += 1; });
  const w = Object.assign({ props: { title: 'Swarm', rows, mode: 'p.x:swarm' }, setState(c) { Object.assign(this.state, c); } }, Options);
  w.state = w.getInitialState();
  const nodes = () => (function all(n) {
    if (!n || typeof n !== 'object') { return []; }
    return [n].concat(...[].concat(n.children || []).map(all));
  }(w.render()));
  const byText = (text) => nodes().find((n) => n.children && n.children[0] === text || n.props && n.props.displayName === text);
  const rowOf = (label) => nodes().find((n) => n.props && /(^| )proleak-setup-row( |$)/.test(n.props.className || '')
    && n.children[0].children[0] === label);
  return { w, played, nodes, byText, rowOf, closed: () => closed };
}

const ROWS = [
  { key: 'game', type: 'choice', label: 'Game', subtitle: '', help: 'Who plays.', min: null, max: null, choices: ['survival', 'versus'],
    choice_labels: { survival: 'Survival', versus: 'Versus' }, group: 'Rules', active_if: {}, value: 'versus', default: 'versus' },
  { key: 'wave_seconds', type: 'int', label: 'Wave every', subtitle: 'In seconds', help: '', min: 5, max: 300, choices: [],
    unit: 's', step: 5, active_if: {}, value: 30, default: 60 },
  { key: 'share', type: 'float', label: 'Share', subtitle: '', help: '', min: 0, max: 1, choices: [], active_if: { game: 'versus' }, value: 0.2 },
  { key: 'fast', type: 'bool', label: 'Fast', subtitle: '', help: '', min: null, max: null, choices: [], active_if: {}, value: false },
];

test('a mode\'s options window shows each declared row with its value', () => {
  const t = optionsWindow(ROWS);
  assert.ok(t.byText('Swarm'));
  assert.deepStrictEqual(['Game', 'Wave every', 'Share', 'Fast'].map((l) => !!t.rowOf(l)), [true, true, true, true]);
  assert.ok(t.byText('Survival') && t.byText('Versus') && t.byText('Rules'));
  assert.ok(/picked/.test(t.byText('Versus').props.className));
  assert.ok(!/picked/.test(t.byText('Survival').props.className));
  assert.deepStrictEqual(controls(t, 'proleak-setup-unit').map((n) => n.children[0]), ['s']);
  assert.ok(t.byText('In seconds'));
  assert.strictEqual(controls(t, 'proleak-setup-number')[0].props.value, '30');
  // A row with help has the game's "?"; one without has none.
  assert.ok(/proleak-help/.test(t.rowOf('Game').children[0].children[1].props.className));
  assert.strictEqual(t.rowOf('Fast').children[0].children.filter((c) => c && c.props && /proleak-help/.test(c.props.className || '')).length, 0);
});

test('a row whose active_if fails is left out and keeps its value', () => {
  const t = optionsWindow(ROWS);
  assert.ok(t.rowOf('Share'));
  t.byText('Survival').props.onMouseDown();
  assert.strictEqual(t.w.state.values.game, 'survival');
  assert.strictEqual(t.rowOf('Share'), undefined);
  assert.strictEqual(t.w.state.values.share, 0.2);
  t.byText('Versus').props.onMouseDown();
  assert.ok(t.rowOf('Share'));
});

test('a heading shows with the first row of its group that applies', () => {
  const row = (key, group, active_if) => ({ key, type: 'bool', label: key, group, active_if, value: false, default: false });
  const t = optionsWindow([row('on', '', {}), row('x', 'Extra', { on: true }), row('y', '', {}), row('z', 'Last', { on: true })]);
  const shown = () => controls(t, 'proleak-setup-heading').map((n) => n.children[0]);
  assert.deepStrictEqual(shown(), ['Extra']);
  controls(t, 'proleak-setup-switch')[0].props.onMouseDown();
  assert.deepStrictEqual(shown(), ['Extra', 'Last']);
});

test('the minus and plus step a number and stop at its ends', () => {
  const t = optionsWindow(ROWS);
  const step = (i) => controls(t, 'proleak-setup-step')[i];
  step(1).props.onMouseDown();
  assert.strictEqual(t.w.state.values.wave_seconds, 35);
  for (let i = 0; i < 20; i += 1) { step(0).props.onMouseDown(); }
  assert.strictEqual(t.w.state.values.wave_seconds, 5);
  assert.ok(/ended/.test(step(0).props.className) && !/ended/.test(step(1).props.className));
  // From what is typed, not from the value before it.
  controls(t, 'proleak-setup-number')[0].props.onChange({ target: { value: '100' } });
  step(1).props.onMouseDown();
  assert.strictEqual(t.w.state.values.wave_seconds, 105);
});

const LIMITED = [
  { key: 'map', type: 'choice', label: 'Map', choices: ['2v2', '4v4'], active_if: {}, value: '4v4', default: '2v2' },
  { key: 'lanes', type: 'int', label: 'Lanes', min: 1, max: 4, max_if: { map: { '2v2': 2 } }, active_if: {}, value: 4, default: 1 },
];

test('a number never passes what another option allows', () => {
  const t = optionsWindow(LIMITED);
  assert.strictEqual(t.w.state.values.lanes, 4);
  t.byText('2v2').props.onMouseDown();
  assert.strictEqual(t.w.state.values.lanes, 2);
  assert.ok(/ended/.test(controls(t, 'proleak-setup-step')[1].props.className));
  controls(t, 'proleak-setup-step')[1].props.onMouseDown();
  assert.strictEqual(t.w.state.values.lanes, 2);
  controls(t, 'proleak-setup-number')[0].props.onChange({ target: { value: '4' } });
  t.byText('Play').props.onMouseDown();
  assert.deepStrictEqual(t.played[0][0], { map: '2v2', lanes: 2 });
  // The larger map takes them again.
  const u = optionsWindow(LIMITED);
  u.byText('Play').props.onMouseDown();
  assert.deepStrictEqual(u.played[0][0], { map: '4v4', lanes: 4 });
});

test('Reset puts every option back to its default', () => {
  const t = optionsWindow(LIMITED);
  t.byText('Reset').props.onMouseDown();
  t.byText('Play').props.onMouseDown();
  assert.deepStrictEqual(t.played[0][0], { map: '2v2', lanes: 1 });
});

test('Play sends the values, numbers as numbers within their range', () => {
  const t = optionsWindow(ROWS);
  controls(t, 'proleak-setup-switch')[0].props.onMouseDown();
  controls(t, 'proleak-setup-number')[0].props.onChange({ target: { value: '900' } });
  t.byText('Play').props.onMouseDown();
  assert.deepStrictEqual(t.played, [[{ game: 'versus', wave_seconds: 300, share: 0.2, fast: true }, 'p.x:swarm']]);
  const u = optionsWindow(ROWS);
  controls(u, 'proleak-setup-number')[0].props.onChange({ target: { value: 'abc' } });
  u.byText('Play').props.onMouseDown();
  assert.strictEqual(u.played[0][0].wave_seconds, 30);
  u.byText('Back').props.onMouseDown();
  assert.strictEqual(u.closed(), 1);
});

test('a choice of more than four values is a dropdown', () => {
  const rows = [{ key: 'c', type: 'choice', label: 'C', subtitle: '', help: '', min: null, max: null, choices: ['a', 'b', 'c', 'd', 'e'],
    active_if: {}, value: 'a' }];
  const t = optionsWindow(rows);
  controls(t, 'dropdown-button')[0].props.onMouseDown();
  controls(t, 'dropdown-item').find((n) => n.children.indexOf('e') >= 0).props.onMouseDown();
  assert.strictEqual(t.w.state.values.c, 'e');
});
