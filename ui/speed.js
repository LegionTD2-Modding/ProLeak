// The speed slider under the top bar's pause button, in a replay and in the Sandbox: a track with
// a notch and a label for each rate, slowest on the left, and a knob on the rate the game plays
// at (the nearest notch). A press on the track moves the knob to the notch under the mouse, a
// drag moves it from notch to notch, and letting go picks the rate under it. The owner passes
// the page's mouse moves and releases on (move, release), and while a drag goes on keeps the
// slider drawn.
var ProLeakSpeed = (function () {
  'use strict';
  // The labels, by rate. Any other rate reads as its number.
  var Labels = { 0.125: '\u215B', 0.25: '\u00BC', 0.5: '\u00BD', 1: '1', 2: '2', 4: '4', 8: '8' };

  // The notch nearest a rate, by ratio.
  function nearest(rates, rate) {
    var best = 0;
    for (var i = 1; i < rates.length; i++) {
      if (Math.abs(Math.log(rates[i]) - Math.log(rate)) < Math.abs(Math.log(rates[best]) - Math.log(rate))) { best = i; }
    }
    return best;
  }

  // pick(rate): the rate under the knob when a drag is let go.
  function create(doc, pick) {
    var dragging = null; // { track, knob, index, rates }

    function el(tag, className, text) {
      var e = doc.createElement(tag);
      if (className) { e.className = className; }
      if (text !== undefined) { e.textContent = text; }
      return e;
    }

    // The notch under a point of the track, by its left edge and width.
    function notchAt(track, x, count) {
      var box = track.getBoundingClientRect();
      var ratio = box.width > 0 ? (x - box.left) / box.width : 0;
      return Math.max(0, Math.min(count - 1, Math.round(ratio * (count - 1))));
    }

    function place(node, index, count) { node.style.left = (count > 1 ? index / (count - 1) * 100 : 0) + '%'; }

    function draw(rates, rate) {
      var box = el('span', 'proleak-speed');
      var track = el('span', 'proleak-speed-track');
      rates.forEach(function (r, i) {
        var notch = el('span', 'proleak-speed-notch');
        place(notch, i, rates.length);
        track.appendChild(notch);
        var label = el('span', 'proleak-speed-label', Labels[r] || String(r));
        place(label, i, rates.length);
        track.appendChild(label);
      });
      var knob = el('span', 'proleak-speed-knob');
      place(knob, nearest(rates, rate), rates.length);
      track.appendChild(knob);
      track.addEventListener('mousedown', function (e) {
        if (e && e.stopPropagation) { e.stopPropagation(); }
        dragging = { track: track, knob: knob, index: notchAt(track, e.clientX, rates.length), rates: rates };
        place(knob, dragging.index, rates.length);
      });
      box.appendChild(track);
      return box;
    }

    // A mouse move on the page: true when it moved the knob.
    function move(e) {
      if (!dragging) { return false; }
      dragging.index = notchAt(dragging.track, e.clientX, dragging.rates.length);
      place(dragging.knob, dragging.index, dragging.rates.length);
      return true;
    }

    function release() {
      if (!dragging) { return; }
      var rate = dragging.rates[dragging.index];
      dragging = null;
      pick(rate);
    }

    return { draw: draw, move: move, release: release, dragging: function () { return dragging !== null; } };
  }

  return { create: create, nearest: nearest };
})();

if (typeof module !== 'undefined') { module.exports = ProLeakSpeed; }
