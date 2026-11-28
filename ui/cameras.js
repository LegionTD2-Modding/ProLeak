// Developer mode's camera tool, once -cameras asks for it, for that game, while the 4v4 overview
// shows: a tab on the left edge of the screen that opens a small panel. It names the view whose
// settings it turns (the overview keeps one set, the overview looking straight down another);
// each setting of the lane panes' cameras has its value between a minus and a plus, which turn it
// a step, and the outer double ones, which turn it ten; the panes follow at once. Under them, how
// much wider than its own proportions the picture shows, and Reset, which takes every setting of
// the view back to its start. ProLeak sends the settings with the overview's state (null outside
// the tool).
var ProLeakCameras = (function () {
  'use strict';
  var Id = 'proleak-cameras';
  // The views that keep settings of their own, as the panel names them.
  var Views = {
    perspective: 'Overview', orthographic: 'Overview, straight down',
    'perspective-2v2': '2v2 overview', 'orthographic-2v2': '2v2 overview, straight down',
  };

  function create(doc, send) {
    var open = false;
    var shown = null;

    function el(tag, className, text) {
      var e = doc.createElement(tag);
      if (className) { e.className = className; }
      if (text !== undefined) { e.textContent = text; }
      return e;
    }

    function remove() {
      var old = doc.getElementById(Id);
      if (old && old.parentNode) { old.parentNode.removeChild(old); }
    }

    // A button that acts on a press, the press kept from the game and the page under it.
    function button(label, className, onPress) {
      var b = el('span', 'proleak-cameras-button' + (className ? ' ' + className : ''), label);
      b.addEventListener('mousedown', function (e) {
        if (e && e.stopPropagation) { e.stopPropagation(); }
        onPress();
      });
      return b;
    }

    function tune(key, step) {
      var m = { op: 'cameras.tune', id: 'core/cameras', key: key };
      if (step) { m.step = step; }
      send(m);
    }

    function draw() {
      remove();
      if (!shown) { return; }
      var panel = el('div', 'proleak-cameras' + (open ? ' open' : ''));
      panel.id = Id;
      panel.appendChild(button('Cameras', 'proleak-cameras-tab', function () {
        open = !open;
        draw();
      }));
      if (open) {
        var list = panel.appendChild(el('div', 'proleak-cameras-list'));
        list.appendChild(el('div', 'proleak-cameras-view', Views[shown.view] || ''));
        (shown.knobs || []).forEach(function (k) {
          var row = list.appendChild(el('div', 'proleak-cameras-row'));
          row.appendChild(el('span', 'proleak-cameras-label', String(k.label)));
          row.appendChild(button('--', 'proleak-cameras-step', function () { tune(k.key, -10); }));
          row.appendChild(button('-', 'proleak-cameras-step', function () { tune(k.key, -1); }));
          row.appendChild(el('span', 'proleak-cameras-value', String(k.value)));
          row.appendChild(button('+', 'proleak-cameras-step', function () { tune(k.key, 1); }));
          row.appendChild(button('++', 'proleak-cameras-step', function () { tune(k.key, 10); }));
        });
        var foot = list.appendChild(el('div', 'proleak-cameras-row proleak-cameras-foot'));
        foot.appendChild(el('span', 'proleak-cameras-stretch', 'Stretch ' + shown.stretch + 'x'));
        foot.appendChild(button('Reset', 'proleak-cameras-reset', function () { tune('reset'); }));
      }
      doc.body.appendChild(panel);
    }

    return {
      // The settings ({ view, knobs: [{ key, label, value }], stretch }), or null: the tool goes.
      set: function (cameras) {
        var next = cameras && typeof cameras === 'object' ? cameras : null;
        if (JSON.stringify(next) === JSON.stringify(shown)) { return; }
        shown = next;
        draw();
      },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakCameras; }
