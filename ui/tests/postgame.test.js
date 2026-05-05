'use strict';
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

test('the end screen scrolls only up and down', () => {
  const css = fs.readFileSync(path.join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.match(css, /\.postgame-container \{ overflow-x: hidden !important; \}/);
});
