// The bar shown while a recording plays, in the style of the game's sandbox bar: the speed
// slider (1 in the middle) right under the top bar's pause button, which pauses and plays. A
// recording that runs out before its end screen shows the game's Continue in the middle of the
// screen, which leaves it. The timeline shows while asked for (a right click on the wave number in
// the top bar or on the timeline itself, or -timeline in the chat; it starts hidden): one line
// over the top bar's row of waves, which it hides, or where it was dragged to until it is hidden
// again. It moves only while the game lets its own HUD be moved (its key held). It holds the
// time, then the time above the line at steps that suit the recording's length (unless a wave's
// icon stands there), a short tick across the line where each build phase and fight starts,
// under the line each wave's build phase (a shield) and fight (crossed swords), the wave's icon
// above its build phase, and where playback is. With the mouse on the line, a second, paler cursor
// follows it, standing where a click would go, and under the time the bar reads that point: its
// time, its wave and phase, and how far it is from playback now. A click on the line or near it
// goes there, the game's pointing cursor showing while the mouse is on it; one a few pixels from
// the start of a phase, or on its icons, goes to the start of that phase. Under the time, the
// controls: the previous wave and the next one (each at its build phase) either side of the wave
// playing, a loop of the wave's fight, and a button to the wave's other phase (the swords to its
// fight, the shield back to its build phase). Under them, what the point under the mouse is. While
// playback goes somewhere, the game's loading spinner shows until it is there, the screen behind
// it a little darker.
var ProLeakPlaybar = (function () {
  'use strict';
  var Id = 'proleak-playback-bar';
  var Labels = { pause: 'Pause', play: 'Play', slower: 'Slower', faster: 'Faster', quit: 'Quit' };
  var Gap = 8;
  var FollowMs = 1000;

  function create(doc, send, timers) {
    // The page's own timers, called as plain functions: a browser refuses them on another object.
    var t = timers || {
      setInterval: function (fn, ms) { return setInterval(fn, ms); },
      clearInterval: function (id) { clearInterval(id); },
    };
    var follow = null;

    // The top bar can be moved and the window resized: the bar is placed again while it shows.
    function place() {
      var box = doc.getElementById(Id);
      var masthead = doc.getElementById('Masthead');
      if (!box || !masthead || !masthead.getBoundingClientRect) { return; }
      var r = masthead.getBoundingClientRect();
      box.style.left = Math.max(0, r.left - (box.offsetWidth || 0) - Gap) + 'px';
      box.style.top = r.top + 'px';
    }

    function remove() {
      var old = doc.getElementById(Id);
      if (old) { old.parentNode.removeChild(old); }
      if (follow !== null) { t.clearInterval(follow); follow = null; }
    }

    function button(name) {
      var span = doc.createElement('span');
      span.className = 'debug-link proleak-playback-' + name;
      span.textContent = Labels[name];
      span.addEventListener('mousedown', function () { send({ op: 'playback.control', id: 'core/playback', button: name }); });
      return span;
    }

    function set(m) {
      remove();
      if (!m.show) { return; }
      var box = doc.createElement('div');
      box.id = Id;
      box.className = 'proleak-playback-bar';
      (m.buttons || []).forEach(function (name) {
        if (!Object.prototype.hasOwnProperty.call(Labels, name)) { return; }
        box.appendChild(button(name));
        if (name === 'slower') {
          var rate = doc.createElement('span');
          rate.className = 'debug-link proleak-playback-rate';
          rate.textContent = (m.rate || 1) + 'x';
          box.appendChild(rate);
        }
      });
      doc.body.appendChild(box);
      place();
      follow = t.setInterval(place, FollowMs);
    }

    return { set: set, place: place };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakPlaybar; }
