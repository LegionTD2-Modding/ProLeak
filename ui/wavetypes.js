// The types of the game's waves on its top bar. The coming wave's attack type stands left of the
// timer and its armor type right of it while the timer runs. In a wave's tooltip, a chart takes the
// place of the two lines naming its types: its armor beside every attack type, then its attack
// beside every armor type, the best for the player first, each with the percent it wins (green) or
// loses (red).
var ProLeakWaveTypes = (function () {
  'use strict';
  var TimerId = 'proleak-wave-timer-types';

  function icon(type) { return 'hud/img/icons/' + type + '.png'; }

  function known(type) { return /^[A-Za-z]+$/.test(String(type || '')); }

  // One row: the wave's own type, an arrow to it, then the types it meets.
  function row(own, list, below) {
    var cells = list.filter(function (t) { return known(t.type); }).map(function (t) {
      var percent = Number(t.percent) || 0;
      var look = percent > 0 ? 'good' : percent < 0 ? 'bad' : 'even';
      var number = "<span class='proleak-wave-type-percent'>" + Math.abs(percent) + '</span>';
      var box = "<img class='proleak-wave-type-icon' src='" + icon(t.type) + "' />";
      return "<span class='proleak-wave-type proleak-wave-type-" + look + "'>" + (below ? box + number : number + box) + '</span>';
    }).join('');
    return "<div class='proleak-wave-types-row proleak-wave-types-" + (below ? 'under' : 'against') + "'>"
      + "<img class='proleak-wave-types-own' src='" + icon(own) + "' /><span class='proleak-wave-types-arrow'></span>" + cells + '</div>';
  }

  function chart(types) {
    return "<div class='proleak-wave-types'>" + row(types.armor, types.against, false) + row(types.attack, types.under, true) + '</div>';
  }

  // wave() is the wave the game is at.
  function create(doc, redraw, wave) {
    var waves = {};
    var timer = false;
    var charts = false;
    var view = null;

    function drop() {
      var old = doc.getElementById(TimerId);
      if (old && old.parentNode) { old.parentNode.removeChild(old); }
    }

    // The icons stand in the game's timer panel, under the mouse: a click on them is the panel's.
    function place() {
      var types = waves[Number(wave())];
      var running = view && view.state && view.state.time > 0;
      var panel = timer && running && types && doc.querySelector ? doc.querySelector('#Masthead .Wave .waves-shield') : null;
      if (!panel) {
        drop();
        return;
      }
      var look = types.attack + '/' + types.armor;
      var box = doc.getElementById(TimerId);
      if (box && box.parentNode === panel && box.proleakLook === look) { return; }
      drop();
      box = doc.createElement('div');
      box.id = TimerId;
      box.className = TimerId;
      box.proleakLook = look;
      [['attack', types.attack], ['armor', types.armor]].forEach(function (t) {
        var pic = doc.createElement('img');
        pic.className = 'proleak-wave-timer-' + t[0];
        pic.setAttribute('src', icon(t[1]));
        box.appendChild(pic);
      });
      panel.appendChild(box);
    }

    if (redraw) {
      redraw.after(['Wave'], function (drawn) {
        // A resize runs this without a view: the last one drawn still stands.
        if (drawn) { view = drawn; }
        place();
      });
    }

    return {
      // The game's waves, each with its types; none once the game is left.
      waves: function (list) {
        waves = {};
        (list || []).forEach(function (w) {
          var t = w.types;
          if (t && known(t.attack) && known(t.armor)) { waves[w.waveNumber] = t; }
        });
        place();
      },
      looks: function (m) {
        timer = !!m.timer;
        charts = !!m.chart;
        place();
      },
      // A wave's tooltip with its chart, or as the game has it when the chart is off or the
      // tooltip has no such lines.
      tooltip: function (number, text) {
        var t = waves[number];
        if (!charts || !t || !t.lines || !t.against || !t.under || typeof text !== 'string' || text.indexOf(t.lines) < 0) { return text; }
        // The chart is a block: the line break after the two lines goes with them.
        var at = text.indexOf(t.lines);
        return text.slice(0, at) + chart(t) + text.slice(at + t.lines.length).replace(/^<br ?\/?>/, '');
      },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakWaveTypes; }
