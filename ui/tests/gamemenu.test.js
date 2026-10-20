'use strict';
const test = require('node:test');
const assert = require('node:assert');
const GameMenu = require('../gamemenu.js');

// The page, reduced to its head and the elements found by id.
function page() {
  const byId = {};
  const head = { children: [], appendChild(el) { this.children.push(el); byId[el.id] = el; } };
  return {
    head,
    getElementById: (id) => byId[id] || null,
    createElement: (tag) => ({ tag, id: '', textContent: '' }),
  };
}

const style = (doc) => doc.getElementById('proleak-gamemenu').textContent;
const Pictures = '#WallpaperApp>.menu-backer{display:none}';
const FirstFrame = '#WallpaperApp>.menu-backer:first-child>:last-child{display:none}';

test('a faded wallpaper drops its still first frame, so the animation shows once', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.backdrop(0.4, false);
  menu.view('gamemenu');
  assert.strictEqual(style(doc), '#WallpaperApp{opacity:0.4}' + FirstFrame);
  // At full opacity the animation covers it: the game's own look.
  menu.backdrop(1, false);
  assert.strictEqual(style(doc), '');
  menu.backdrop(0, false);
  assert.strictEqual(style(doc), '#WallpaperApp{display:none}');
  // One style element, rewritten in place.
  assert.strictEqual(doc.head.children.length, 1);
});

test('a plain background is the wallpaper\'s black base alone, at the opacity', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.view('gamemenu');
  menu.backdrop(0.4, true);
  assert.strictEqual(style(doc), '#WallpaperApp{opacity:0.4}' + Pictures);
  menu.backdrop(1, true);
  assert.strictEqual(style(doc), Pictures);
  menu.backdrop(0, true);
  assert.strictEqual(style(doc), '#WallpaperApp{display:none}');
});

test('the menus opened from the game menu keep its background until the match or the main menu loads', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.backdrop(0, false);
  menu.view('game');
  menu.view('gamemenu');
  for (const deeper of ['options', 'credits', 'store']) {
    menu.view(deeper);
    assert.strictEqual(style(doc), '#WallpaperApp{display:none}', deeper);
  }
  menu.view('gamemenu');
  assert.strictEqual(style(doc), '#WallpaperApp{display:none}');
  // Back in the match, then the post-game screens: the game's own wallpaper.
  menu.view('game');
  assert.strictEqual(style(doc), '');
  menu.view('postgame');
  assert.strictEqual(style(doc), '');
  // The main menu's settings keep the wallpaper too.
  menu.view('gamemenu');
  menu.view('launcher');
  menu.view('options');
  assert.strictEqual(style(doc), '');
});

test('an opacity out of range keeps the one before, and the view name\'s case does not matter', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.backdrop(0.4, true);
  menu.view('GameMenu');
  for (const bad of [1.5, -0.1, NaN, '0.4', null]) {
    menu.backdrop(bad, true);
    assert.strictEqual(style(doc), '#WallpaperApp{opacity:0.4}' + Pictures);
  }
});
