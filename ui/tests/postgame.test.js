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

test('a hidden chat keeps its box (it takes no line); the game messages above it go', () => {
  const css = fs.readFileSync(path.join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.doesNotMatch(css, /proleak-chat-muted \.Module\.console/);
  assert.match(css, /\.proleak-chat-muted \.Module\.feed \{ visibility: hidden !important; \}/);
});

test('the menu buttons stay bottom right in the overview too', () => {
  const css = fs.readFileSync(path.join(__dirname, '..', 'proleak.css'), 'utf8');
  assert.doesNotMatch(css, /\.Module\.menubuttons \{/);
});
