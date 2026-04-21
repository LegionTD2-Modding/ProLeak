'use strict';
const test = require('node:test');
const assert = require('node:assert');
const ProLeakGround = require('../ground.js');

function node(tag, className) {
  return {
    tagName: tag.toUpperCase(), className: className || '', id: '', style: {}, attrs: {}, children: [], parentNode: null, textContent: '',
    setAttribute(k, v) { this.attrs[k] = String(v); },
    appendChild(c) { c.parentNode = this; this.children.push(c); return c; },
    removeChild(c) { this.children = this.children.filter((x) => x !== c); c.parentNode = null; return c; },
  };
}
const all = (n) => [n].concat(...n.children.map(all));
const byClass = (root, cls) => all(root).filter((n) => (' ' + n.className + ' ').indexOf(' ' + cls + ' ') >= 0);

// A column-major matrix3d applied to a point of the box.
function apply(m, x, y) {
  const X = m[0] * x + m[4] * y + m[12];
  const Y = m[1] * x + m[5] * y + m[13];
  const W = m[3] * x + m[7] * y + m[15];
  return [X / W, Y / W];
}

test('a box is laid on any four points, its corners exactly on them, in perspective', () => {
  const points = [[10, 20], [90, 25], [110, 140], [0, 120]];
  const m = ProLeakGround.homography(64, 64, points);
  [[0, 0], [64, 0], [64, 64], [0, 64]].forEach(([x, y], i) => {
    const [px, py] = apply(m, x, y);
    assert.ok(Math.abs(px - points[i][0]) < 1e-6 && Math.abs(py - points[i][1]) < 1e-6);
  });
  assert.strictEqual(ProLeakGround.homography(64, 64, [[0, 0], [0, 0], [0, 0], [0, 0]]), null);
});

// A camera looking straight down the y axis at the origin, the map's x to the screen's right and
// its z up the screen: clip = (x, z, ., -y + 10).
const DOWN = [1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, -1, 0, 10];

test('a map point lands where the camera shows it, nothing behind the camera', () => {
  assert.deepStrictEqual(ProLeakGround.project(DOWN, [0, 0, 0], 200, 100), [100, 50]);
  assert.deepStrictEqual(ProLeakGround.project(DOWN, [5, 0, 5], 200, 100), [150, 25]);
  assert.strictEqual(ProLeakGround.project(DOWN, [0, 20, 0], 200, 100), null);
});

function ground(cameras) {
  const body = node('body');
  const doc = { body, createElement: (t) => node(t), getElementById: (id) => all(body).find((n) => n.id === id) || null };
  const g = ProLeakGround.create(doc, { text: (d, data) => { const e = node('span'); e.textContent = data.text; return e; } }, () => [1000, 500]);
  g.cameras({ cameras });
  return { body, g };
}

const ITEM = { kind: 'text', corners: [[-1, 0, 1], [1, 0, 1], [1, 0, -1], [-1, 0, -1]], width: 2, height: 2, data: { text: 'LEAK' }, opacity: 0.5 };

test('each camera draws the items in its own part of the screen, clipped to it', () => {
  const { body, g } = ground([{ rect: [0, 0, 0.5, 1], m: DOWN }, { rect: [0.5, 0, 0.5, 1], m: DOWN }]);
  g.items({ owner: 'leaks', items: [ITEM] });
  const panes = byClass(body, 'proleak-ground-pane');
  assert.deepStrictEqual(panes.map((p) => [p.style.left, p.style.width]), [['0px', '500px'], ['500px', '500px']]);
  const boxes = byClass(body, 'proleak-ground-item');
  assert.strictEqual(boxes.length, 2);
  // The camera moves: the same boxes move.
  const before = boxes[0].style.transform;
  g.cameras({ cameras: [{ rect: [0, 0, 0.5, 1], m: DOWN.map((v, i) => (i === 3 ? 2 : v)) }, { rect: [0.5, 0, 0.5, 1], m: DOWN }] });
  assert.strictEqual(byClass(body, 'proleak-ground-item')[0], boxes[0]);
  assert.notStrictEqual(boxes[0].style.transform, before);
  assert.deepStrictEqual([boxes[0].style.width, boxes[0].style.opacity], ['128px', '0.5']);
  assert.match(boxes[0].style.transform, /^matrix3d\(/);
  assert.strictEqual(byClass(body, 'proleak-ground-text').length, 2);
  assert.strictEqual(boxes[0].children[0].textContent, 'LEAK');
});

test('each owner replaces only its own items; none left, nothing is drawn', () => {
  const { body, g } = ground([{ rect: [0, 0, 1, 1], m: DOWN }]);
  g.items({ owner: 'leaks', items: [ITEM] });
  g.items({ owner: 'cards', items: [ITEM, ITEM] });
  assert.strictEqual(byClass(body, 'proleak-ground-item').length, 3);
  g.items({ owner: 'cards', items: [] });
  assert.strictEqual(byClass(body, 'proleak-ground-item').length, 1);
  g.items({ owner: 'leaks', items: [] });
  assert.strictEqual(body.children.length, 0);
});

test('an item partly behind a camera is left out of that camera', () => {
  const { body, g } = ground([{ rect: [0, 0, 1, 1], m: DOWN }]);
  g.items({ owner: 'x', items: [Object.assign({}, ITEM, { corners: [[-1, 20, 1], [1, 0, 1], [1, 0, -1], [-1, 0, -1]] })] });
  assert.strictEqual(byClass(body, 'proleak-ground-item')[0].style.display, 'none');
});
