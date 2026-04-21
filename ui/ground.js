// Things drawn on the map's ground, over the game's 3D view: each a box of the page laid on a
// rectangle of the ground, in perspective, in every camera that shows that ground (the game
// camera, its split camera, the overview's panes), clipped to the part of the screen the camera
// draws. The game sends each camera's view as it moves; the items stay where they are on the map,
// at the map's size, over the units.
var ProLeakGround = (function () {
  'use strict';
  var Id = 'proleak-ground';
  // A box is laid out at this many pixels per map unit before it is laid on the ground.
  var PixelsPerUnit = 64;

  // The projective map taking the corners of a w by h box (top-left, top-right, bottom-right,
  // bottom-left) to four points, as a CSS matrix3d (column-major); null when the points are degenerate.
  function homography(w, h, p) {
    var src = [[0, 0], [w, 0], [w, h], [0, h]];
    var a = [];
    var b = [];
    for (var i = 0; i < 4; i++) {
      var x = src[i][0];
      var y = src[i][1];
      var u = p[i][0];
      var v = p[i][1];
      a.push([x, y, 1, 0, 0, 0, -u * x, -u * y]);
      b.push(u);
      a.push([0, 0, 0, x, y, 1, -v * x, -v * y]);
      b.push(v);
    }
    var s = solve(a, b);
    if (!s) { return null; }
    // H = [[s0 s1 s2] [s3 s4 s5] [s6 s7 1]] acting on (x, y, 1); as a 4x4 on (x, y, 0, 1).
    return [s[0], s[3], 0, s[6], s[1], s[4], 0, s[7], 0, 0, 1, 0, s[2], s[5], 0, 1];
  }

  // Gaussian elimination with partial pivoting; null for a singular system.
  function solve(a, b) {
    var n = b.length;
    var m = a.map(function (row, i) { return row.concat([b[i]]); });
    for (var c = 0; c < n; c++) {
      var pivot = c;
      for (var r = c + 1; r < n; r++) { if (Math.abs(m[r][c]) > Math.abs(m[pivot][c])) { pivot = r; } }
      if (Math.abs(m[pivot][c]) < 1e-12) { return null; }
      var t = m[c];
      m[c] = m[pivot];
      m[pivot] = t;
      for (var k = c + 1; k < n; k++) {
        var f = m[k][c] / m[c][c];
        for (var j = c; j <= n; j++) { m[k][j] -= f * m[c][j]; }
      }
    }
    var x = new Array(n);
    for (var i = n - 1; i >= 0; i--) {
      var sum = m[i][n];
      for (var q = i + 1; q < n; q++) { sum -= m[i][q] * x[q]; }
      x[i] = sum / m[i][i];
    }
    return x;
  }

  // A map point through a camera's view (row-major 4x4, world to clip) to a point of its part of
  // the screen, in pixels from that part's top-left corner; null when behind the camera.
  function project(m, p, width, height) {
    var x = m[0] * p[0] + m[1] * p[1] + m[2] * p[2] + m[3];
    var y = m[4] * p[0] + m[5] * p[1] + m[6] * p[2] + m[7];
    var w = m[12] * p[0] + m[13] * p[1] + m[14] * p[2] + m[15];
    if (w <= 1e-6) { return null; }
    return [(x / w + 1) / 2 * width, (1 - y / w) / 2 * height];
  }

  // renderers: kind -> function (doc, data) giving the box's content element, laid out at the
  // box's size. size(): the screen's size in pixels.
  function create(doc, renderers, size) {
    var cameras = [];
    var items = {};

    function el(tag, className) {
      var e = doc.createElement(tag);
      if (className) { e.className = className; }
      return e;
    }

    function remove() {
      var old = doc.getElementById(Id);
      if (old && old.parentNode) { old.parentNode.removeChild(old); }
    }

    function all() {
      var list = [];
      Object.keys(items).forEach(function (owner) { list = list.concat(items[owner]); });
      return list;
    }

    // The panes and boxes, built again when the items or the number of cameras change; a camera
    // that moves only moves its boxes.
    var built = null;

    function build() {
      remove();
      built = null;
      var list = all();
      if (!cameras.length || !list.length) { return; }
      var layer = el('div', 'proleak-ground');
      layer.id = Id;
      built = { layer: layer, panes: [] };
      cameras.forEach(function () {
        var pane = el('div', 'proleak-ground-pane');
        var boxes = list.map(function (item) {
          var render = renderers[item.kind];
          if (!render || !item.corners || item.corners.length !== 4) { return null; }
          var w = Math.max(1, Math.round(item.width * PixelsPerUnit));
          var h = Math.max(1, Math.round(item.height * PixelsPerUnit));
          var box = el('div', 'proleak-ground-item proleak-ground-' + item.kind);
          box.style.width = w + 'px';
          box.style.height = h + 'px';
          if (item.opacity !== undefined) { box.style.opacity = String(item.opacity); }
          var content = render(doc, item.data || {}, w, h);
          if (content) { box.appendChild(content); }
          pane.appendChild(box);
          return { item: item, box: box, w: w, h: h };
        });
        layer.appendChild(pane);
        built.panes.push({ pane: pane, boxes: boxes });
      });
      doc.body.appendChild(layer);
    }

    function place() {
      if (!built) { return; }
      var screen = size();
      cameras.forEach(function (camera, i) {
        var at = built.panes[i];
        if (!at) { return; }
        var r = camera.rect;
        var width = r[2] * screen[0];
        var height = r[3] * screen[1];
        at.pane.style.left = (r[0] * screen[0]) + 'px';
        at.pane.style.top = (r[1] * screen[1]) + 'px';
        at.pane.style.width = width + 'px';
        at.pane.style.height = height + 'px';
        at.boxes.forEach(function (b) {
          if (!b) { return; }
          var points = b.item.corners.map(function (c) { return project(camera.m, c, width, height); });
          var matrix = points.some(function (p) { return !p; }) ? null : homography(b.w, b.h, points);
          b.box.style.display = matrix ? '' : 'none';
          if (matrix) { b.box.style.transform = 'matrix3d(' + matrix.join(',') + ')'; }
        });
      });
    }

    return {
      // m: { cameras: [{ rect: [left, top, width, height] (fractions of the screen), m: [16] }] }.
      cameras: function (m) {
        var count = cameras.length;
        cameras = m.cameras || [];
        if (cameras.length !== count || !built) { build(); }
        place();
      },
      // m: { owner, items: [{ kind, corners: [[x, y, z] x4: top-left, top-right, bottom-right, bottom-left], width, height (map units), data, opacity }] }.
      items: function (m) {
        if (!m.owner) { return; }
        if (m.items && m.items.length) { items[m.owner] = m.items; } else { delete items[m.owner]; }
        build();
        place();
      },
      clear: function () {
        items = {};
        cameras = [];
        built = null;
        remove();
      },
    };
  }

  return { create: create, homography: homography, project: project, pixelsPerUnit: PixelsPerUnit };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakGround; }
