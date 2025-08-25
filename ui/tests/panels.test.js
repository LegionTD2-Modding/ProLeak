'use strict';
const test = require('node:test');
const assert = require('node:assert');

global.React = {};
global.globalState = {};
const P = require('../panels.js');

test('a plugin script gets an api, receives events and runs its unload hook', () => {
  const sent = [];
  P.loadScript({ id: 'a.b/script/1',
    src: "api.on('ping', function (d) { api.send('pong', d + 1); }); api.onUnload(function () { api.send('bye', true); });" },
    (m) => sent.push(m));
  P.deliver('a.b/script/1', 'ping', 41);
  assert.deepStrictEqual(sent, [{ op: 'js', id: 'a.b/script/1', evt: 'pong', data: 42 }]);
  P.unloadScript('a.b/script/1');
  assert.deepStrictEqual(sent[1], { op: 'js', id: 'a.b/script/1', evt: 'bye', data: true });
  P.unloadScript('a.b/script/1');
  assert.strictEqual(sent.length, 2);
});

test('a script that throws is reported and does not break the page', () => {
  const sent = [];
  P.loadScript({ id: 'a.b/script/2', src: 'throw new Error("bad");' }, (m) => sent.push(m));
  assert.strictEqual(sent[0].evt, 'error');
});
