'use strict';
const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

// The game's Coherent GT engine reads ES5 only: one later keyword or token stops the whole file.
const LATER = /\b(const|let|class)\s|=>|`|\.\.\./;

// A script's code with its comments, strings and regular expressions blanked, line breaks kept.
function code(text) {
  let out = '';
  let i = 0;
  let last = '';
  while (i < text.length) {
    const c = text[i];
    const next = text[i + 1];
    if (c === '/' && next === '/') {
      while (i < text.length && text[i] !== '\n') { i++; }
    } else if (c === '/' && next === '*') {
      const end = text.indexOf('*/', i + 2);
      const stop = end < 0 ? text.length : end + 2;
      out += text.slice(i, stop).replace(/[^\n]/g, ' ');
      i = stop;
    } else if (c === '\'' || c === '"' || (c === '/' && /[(,=:[!&|?{};]|^$/.test(last))) {
      let j = i + 1;
      while (j < text.length && text[j] !== c && text[j] !== '\n') { j += text[j] === '\\' ? 2 : 1; }
      out += c + ' '.repeat(Math.max(0, j - i - 1)) + c;
      i = j + 1;
      last = c;
    } else {
      out += c;
      if (!/\s/.test(c)) { last = c; }
      i++;
    }
  }
  return out;
}

function laterSyntax(text) {
  return code(text).split('\n').map(function (line, n) { return LATER.test(line) ? `${n + 1}: ${line.trim()}` : null; })
    .filter(Boolean);
}

test('the scripts the game loads use ES5 syntax only', () => {
  const dir = path.join(__dirname, '..');
  const scripts = fs.readdirSync(dir).filter((f) => f.endsWith('.js'));
  assert.ok(scripts.includes('render.js'));
  const found = scripts.flatMap((f) => laterSyntax(fs.readFileSync(path.join(dir, f), 'utf8')).map((l) => `${f}:${l}`));
  assert.deepStrictEqual(found, []);
});

test('the ES5 check finds later syntax in code and ignores it in comments and strings', () => {
  assert.deepStrictEqual(laterSyntax('var a = 1;\n  const b = 2;\nf(x => x);'), ['2: const b = 2;', '3: f(x => x);']);
  assert.deepStrictEqual(laterSyntax("// const a\n/* let b\n=> */ var s = 'const c', r = /`/;"), []);
});
