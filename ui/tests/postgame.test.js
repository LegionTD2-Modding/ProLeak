'use strict';
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

test('the end screen scrolls only up and down', () => {
  const css = fs.readFileSync(path.join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.match(css, /\.postgame-container \{ overflow-x: hidden !important; \}/);
});

test('the versus screen shows in the standard view and goes in the overview', () => {
  const css = fs.readFileSync(path.join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.match(css, /\.proleak-overview #Versus \{ display: none !important; \}/);
  assert.doesNotMatch(css, /\.proleak-watching #Versus/);
});

test('autotab fades the board names, the added waves and their badges in and out in a quarter second', () => {
  const css = fs.readFileSync(path.join(__dirname, '..', 'proleak.css'), 'utf8');
  for (const part of ['.proleak-board-link', '.proleak-waves-extra', '.proleak-waves-badges']) {
    assert.ok(css.includes('.proleak-autotab-in ' + part), part);
    assert.ok(css.includes('.proleak-autotab-out ' + part), part);
  }
  assert.match(css, /\{\s*animation: proleak-fade-in 0\.25s; \}/);
  assert.match(css, /\{\s*animation: proleak-fade-out 0\.25s forwards; \}/);
});
