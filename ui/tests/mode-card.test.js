'use strict';
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

// The GIF's frames as its image descriptors say: where each sits, its size, and whether it
// brings a palette of its own.
function frames(bytes) {
  const width = bytes.readUInt16LE(6);
  const height = bytes.readUInt16LE(8);
  const global = (bytes[10] & 0x80) !== 0;
  let at = 13 + (global ? 3 * (2 << (bytes[10] & 7)) : 0);
  const skip = () => {
    while (bytes[at] !== 0) { at += bytes[at] + 1; }
    at += 1;
  };
  const out = [];
  while (at < bytes.length && bytes[at] !== 0x3b) {
    if (bytes[at] === 0x21) {
      at += 2;
      skip();
    } else if (bytes[at] === 0x2c) {
      const flags = bytes[at + 9];
      out.push({ left: bytes.readUInt16LE(at + 1), top: bytes.readUInt16LE(at + 3), width: bytes.readUInt16LE(at + 5),
        height: bytes.readUInt16LE(at + 7), local: (flags & 0x80) !== 0 });
      at += 10 + ((flags & 0x80) !== 0 ? 3 * (2 << (flags & 7)) : 0) + 1;
      skip();
    } else {
      throw new Error(`no GIF block at ${at}`);
    }
  }
  return { width, height, global, frames: out };
}

test('the default card picture holds its ground still: whole frames on one palette', () => {
  const gif = frames(fs.readFileSync(path.join(__dirname, '..', 'mode-card.gif')));
  assert.deepStrictEqual([gif.width, gif.height, gif.global], [300, 422, true]);
  assert.ok(gif.frames.length > 1);
  for (const f of gif.frames) {
    assert.deepStrictEqual(f, { left: 0, top: 0, width: 300, height: 422, local: false });
  }
});
