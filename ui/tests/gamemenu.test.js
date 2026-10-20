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

test('the game menu shows the match through the wallpaper at the setting\'s opacity', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.opacity(0.4);
  menu.view('gamemenu');
  assert.strictEqual(style(doc), '#WallpaperApp{opacity:0.4}');
  menu.opacity(0);
  assert.strictEqual(style(doc), '#WallpaperApp{display:none}');
  // One style element, rewritten in place.
  assert.strictEqual(doc.head.children.length, 1);
});

test('the menus opened from the game menu keep the match in view until the match or the main menu loads', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.opacity(0);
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

test('every other view, full opacity and a value out of range keep the game\'s wallpaper', () => {
  const doc = page();
  const menu = GameMenu.create(doc);
  menu.opacity(0.4);
  menu.view('launcher');
  assert.strictEqual(style(doc), '');
  menu.view('game');
  assert.strictEqual(style(doc), '');
  menu.view('GameMenu');
  menu.opacity(1);
  assert.strictEqual(style(doc), '');
  for (const bad of [1.5, -0.1, NaN, '0.4', null]) {
    menu.opacity(bad);
    assert.strictEqual(style(doc), '');
  }
});
