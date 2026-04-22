// Plugins' boards: black tables drawn as the watching HUD draws its own, each placed at a point of
// the screen or of one pane of the overview (x, y as fractions of it, the anchor saying which
// point of the board sits there). Every cell is set as text.
var ProLeakBoards = (function () {
  'use strict';
  var Color = /^#[0-9a-fA-F]{6}$/;
  var Aligns = { left: 1, center: 1, right: 1 };
  // anchor -> the board's own point at (x, y), as fractions of its width and height.
  var Anchors = {
    'top-left': [0, 0], top: [0.5, 0], 'top-right': [1, 0],
    left: [0, 0.5], center: [0.5, 0.5], right: [1, 0.5],
    'bottom-left': [0, 1], bottom: [0.5, 1], 'bottom-right': [1, 1],
  };

  // size(): the screen's size in pixels.
  function create(doc, size) {
    var boards = {};
    // The watching HUD's panes: { left, top, width, height } (fractions of the screen).
    var panes = [];

    function el(tag, className, text) {
      var e = doc.createElement(tag);
      if (className) { e.className = className; }
      if (text !== undefined) { e.textContent = text; }
      return e;
    }

    function column(c) {
      var spec = typeof c === 'object' && c !== null ? c : { title: c };
      var width = Number(spec.width);
      return {
        title: spec.title === undefined || spec.title === null ? '' : String(spec.title),
        width: width > 0 && width <= 600 ? Math.round(width) : 0,
        align: Aligns[spec.align] ? spec.align : 'center',
      };
    }

    function fill(td, value) {
      var v = typeof value === 'object' && value !== null ? value : { text: value };
      td.textContent = v.text === undefined || v.text === null ? '' : String(v.text);
      if (Color.test(v.color || '')) { td.style.color = v.color; }
    }

    function table(m) {
      var columns = (m.columns || []).map(column);
      var t = el('table', 'proleak-board-table proleak-plugin-board-table');
      var head = t.appendChild(el('tr', 'proleak-board-head'));
      columns.forEach(function (c) {
        var td = head.appendChild(el('td', 'proleak-board-cell proleak-board-in', c.title));
        td.style.textAlign = c.align;
        if (c.width) { td.style.width = c.width + 'px'; }
      });
      (m.rows || []).forEach(function (row) {
        var tr = t.appendChild(el('tr', 'proleak-board-row'));
        columns.forEach(function (c, i) {
          var td = tr.appendChild(el('td', 'proleak-board-cell proleak-board-in'));
          td.style.textAlign = c.align;
          fill(td, (row || [])[i]);
        });
      });
      return t;
    }

    // The part of the screen x and y are fractions of, in pixels.
    function area(pane) {
      var screen = size();
      var p = typeof pane === 'number' && panes[pane] ? panes[pane] : { left: 0, top: 0, width: 1, height: 1 };
      return { left: p.left * screen[0], top: p.top * screen[1], width: p.width * screen[0], height: p.height * screen[1] };
    }

    function place(b) {
      var a = area(b.pane);
      var anchor = Anchors[b.anchor] || Anchors.center;
      b.node.style.left = (a.left + b.x * a.width) + 'px';
      b.node.style.top = (a.top + b.y * a.height) + 'px';
      b.node.style.transform = 'translate(' + (-anchor[0] * 100) + '%, ' + (-anchor[1] * 100) + '%)';
    }

    function drop(id) {
      var b = boards[id];
      if (b && b.node.parentNode) { b.node.parentNode.removeChild(b.node); }
      delete boards[id];
    }

    function fraction(v, fallback) {
      var n = Number(v);
      return isFinite(n) ? Math.max(0, Math.min(1, n)) : fallback;
    }

    return {
      // m: { id, columns: [title | { title, width, align }], rows: [[value | { text, color }]], x, y, anchor, pane }.
      set: function (m) {
        if (!m.id) { return; }
        drop(m.id);
        var node = el('div', 'proleak-plugin-board');
        node.appendChild(table(m));
        var b = { node: node, x: fraction(m.x, 0.5), y: fraction(m.y, 0.5), anchor: m.anchor, pane: m.pane };
        boards[m.id] = b;
        doc.body.appendChild(node);
        place(b);
      },
      remove: function (m) { drop(m.id); },
      // The watching HUD's panes changed (list: [{ area: [left, top, width, height] }]; none: the whole screen).
      layout: function (list) {
        panes = (list || []).map(function (p) {
          var a = p.area || [];
          return { left: Number(a[0]) || 0, top: Number(a[1]) || 0, width: Number(a[2]) || 1, height: Number(a[3]) || 1 };
        });
        Object.keys(boards).forEach(function (id) { place(boards[id]); });
      },
      resized: function () { Object.keys(boards).forEach(function (id) { place(boards[id]); }); },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakBoards; }
