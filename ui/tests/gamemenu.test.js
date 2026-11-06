'use strict';
const test = require('node:test');
const assert = require('node:assert');
const GameMenu = require('../gamemenu.js');

// The page, reduced to its root element (with the game's scale class), its head and the elements
// found by id.
function page() {
  const byId = {};
  const head = { children: [], appendChild(el) { this.children.push(el); byId[el.id] = el; } };
  return {
    head,
    documentElement: { className: 'ui-s-2560x1440' },
    getElementById: (id) => byId[id] || null,
    createElement: (tag) => ({ tag, id: '', textContent: '' }),
  };
}

// The wallpaper's rules, after the bottom bar's.
const style = (doc) => doc.getElementById('proleak-gamemenu').textContent.replace(GameMenu.Footer, '');
const marked = (doc) => doc.documentElement.className.split(' ').includes('proleak-gamemenu');

test('below full opacity the background is plain black at that opacity, and at 0 only the lines', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.opacity(0.75);
  assert.strictEqual(style(doc), 'html.proleak-gamemenu #WallpaperApp{opacity:0.75}'
    + 'html.proleak-gamemenu #WallpaperApp>.menu-backer{display:none}');
  menu.opacity(0);
  assert.strictEqual(style(doc), 'html.proleak-gamemenu #WallpaperApp{display:none}');
  // At full opacity, the game's own animated wallpaper.
  menu.opacity(1);
  assert.strictEqual(style(doc), '');
  // One style element, rewritten in place.
  assert.strictEqual(doc.head.children.length, 1);
});

test('the style is in the page before any menu opens, so the wallpaper built with the menu takes it', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.opacity(0.75);
  menu.view('game');
  const before = style(doc);
  assert.ok(before.includes('#WallpaperApp{opacity:0.75}'));
  // Opening the menu only marks the root element: the rules it needs are already there.
  menu.view('gamemenu');
  assert.strictEqual(style(doc), before);
  assert.ok(marked(doc));
  // The game's own classes on the root element stay.
  assert.ok(doc.documentElement.className.split(' ').includes('ui-s-2560x1440'));
  menu.view('game');
  assert.ok(!marked(doc));
  assert.strictEqual(doc.documentElement.className, 'ui-s-2560x1440');
});

test('the menus opened from the game menu show the match until the match or the main menu loads', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.view('game');
  menu.view('gamemenu');
  for (const deeper of ['options', 'credits', 'store', 'gamemenu']) {
    menu.view(deeper);
    assert.ok(marked(doc), deeper);
  }
  // Back in the match, then the post-game screens: the game's own wallpaper.
  menu.view('game');
  menu.view('postgame');
  assert.ok(!marked(doc));
  // The main menu's settings keep the wallpaper too, and the view name's case does not matter.
  menu.view('GameMenu');
  assert.ok(marked(doc));
  menu.view('launcher');
  menu.view('options');
  assert.ok(!marked(doc));
});

test('leaving the match from the game menu ends it: the map being taken down stays behind the wallpaper', () => {
  for (const leave of ['loggingin', 'loading', 'pregame', 'postgame']) {
    const doc = page();
    const told = [];
    const menu = GameMenu.create(doc, (m) => told.push(m.on));
    menu.opacity(0.75);
    menu.view('game');
    menu.view('gamemenu');
    menu.view(leave);
    assert.ok(!marked(doc), leave);
    assert.deepStrictEqual(told, [true, false], leave);
    // A menu opened over it keeps the wallpaper too.
    menu.view('options');
    assert.ok(!marked(doc), leave);
  }
});

test('the codex keeps the background of the view it opened from', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.view('game');
  menu.view('gamemenu');
  menu.view('options');
  menu.view('codex');
  assert.ok(marked(doc));
  menu.view('gamemenu');
  assert.ok(marked(doc));
  // From the main menu, the wallpaper.
  menu.view('launcher');
  menu.view('codex');
  assert.ok(!marked(doc));
  // From the post-game screens, the wallpaper.
  menu.view('game');
  menu.view('postgame');
  menu.view('codex');
  assert.ok(!marked(doc));
});

test('the codex shows the match through its Units tab, where the game loads the match and the codex again', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.view('game');
  menu.view('gamemenu');
  menu.view('codex');
  // The Units tab.
  menu.view('game');
  assert.ok(!marked(doc));
  menu.view('codex');
  assert.ok(marked(doc));
  // Opened straight from the match, the same.
  menu.view('game');
  menu.view('codex');
  assert.ok(marked(doc));
});

test('the game hears when the match shows through, once per change', () => {
  const doc = page();
  const told = [];
  const menu = GameMenu.create(doc, (m) => told.push(m));
  menu.opacity(0.75);
  menu.view('game');
  assert.deepStrictEqual(told, []);
  menu.view('gamemenu');
  menu.view('options');
  menu.view('codex');
  assert.deepStrictEqual(told, [{ op: 'gamemenu.through', id: 'core/gamemenu', on: true }]);
  menu.view('game');
  assert.deepStrictEqual(told.map((m) => m.on), [true, false]);
  // At full opacity the game's own wallpaper hides the match.
  menu.view('gamemenu');
  menu.opacity(1);
  assert.deepStrictEqual(told.map((m) => m.on), [true, false, true, false]);
  menu.opacity(0.5);
  assert.deepStrictEqual(told.map((m) => m.on), [true, false, true, false, true]);
});

test('an opacity out of range keeps the one before', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.opacity(0.4);
  for (const bad of [1.5, -0.1, NaN, '0.4', null]) {
    menu.opacity(bad);
    assert.ok(style(doc).includes('{opacity:0.4}'));
  }
});

test('while the match shows through, the main menu\'s bottom bar is hidden whatever the opacity', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  const footer = () => doc.getElementById('proleak-gamemenu').textContent.includes('html.proleak-gamemenu #ChatApp{display:none}');
  assert.ok(footer());
  for (const o of [1, 0.75, 0]) {
    menu.opacity(o);
    assert.ok(footer());
  }
  menu.view('game');
  menu.view('gamemenu');
  menu.view('options');
  assert.ok(marked(doc));
  // Opened from the main menu, the options keep the game's bottom bar: the root is not marked.
  menu.view('launcher');
  menu.view('options');
  assert.ok(!marked(doc));
});
