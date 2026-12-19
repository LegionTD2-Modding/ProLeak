'use strict';
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

// The game's page gives an element's children as a DOM list, which has no array methods; the
// tests' stand-in page gives an array, so a call on one passes here and throws in the game.
const PAGES = ['overview.js', 'caveicons.js', 'waves.js', 'wavevotes.js', 'wavetypes.js', 'playbar.js', 'hudchat.js', 'history.js', 'cards.js', 'stickers.js', 'panels.js', 'logo.js', 'boards.js', 'optionsback.js', 'party.js'];
const ARRAY_CALL = /\.children\s*(\|\|\s*\[\]\s*\))?\s*\.(some|every|forEach|map|filter|reduce|find|indexOf|slice|concat)\(/;

test('no page calls an array method on an element\'s children', () => {
  for (const file of PAGES) {
    const lines = fs.readFileSync(path.join(__dirname, '..', file), 'utf8').split('\n');
    lines.forEach((line, i) => assert.doesNotMatch(line, ARRAY_CALL, `${file}:${i + 1}`));
  }
});
