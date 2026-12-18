// The waves a team's signals lead to, marked on the top bar, one at most for each signal: an outline
// and an icon over the wave, green with crossed swords for a send, red with a shield for a send to
// expect, blue with the game's save icon for saving, and how many players signalled it when several
// did. A mark bounces in with a flash of its color, then stays with a soft glow. Signals that meet
// on one wave stand one above the other, in the outline of the one with the most votes. When a wave is the
// one being built for, its signals show in full under the top bar for a few seconds.
var ProLeakWaveVotes = (function () {
  'use strict';
  var MarkId = 'proleak-wave-vote-mark-';
  var NoticesId = 'proleak-wave-notices';
  // How long the notice stays, in ms, as long as its animation in proleak.css.
  var NoticeTime = 4500;
  // The game's swords and shield are a third opaque: layers of the same picture make them solid.
  var Signals = {
    send: { icon: 'hud/img/ui/attack_wht.png', layers: 6, text: 'Your team wants to send' },
    expect: { icon: 'hud/img/ui/defense_wht.png', layers: 6, text: 'Your team wants to prepare to receive a send' },
    save: { icon: 'hud/img/smartping/save.png', layers: 1, text: 'Your team wants to save' },
  };

  // at(wave) is where the top bar draws the wave's icon (a rectangle), or null; later(fn, ms) runs
  // fn once the time has passed.
  function create(doc, at, later) {
    // The marks, by signal: each its vote and its element.
    var marks = {};

    function el(tag, className, text) {
      var e = doc.createElement(tag);
      e.className = className;
      if (text !== undefined) { e.textContent = text; }
      return e;
    }

    function badge(signal) {
      var disc = el('div', 'proleak-wave-signal');
      var layers = [];
      for (var i = 0; i < Signals[signal].layers; i++) { layers.push('url("' + Signals[signal].icon + '")'); }
      disc.appendChild(el('div', 'proleak-wave-signal-icon')).style.backgroundImage = layers.join(', ');
      return disc;
    }

    function remove(node) { if (node.parentNode) { node.parentNode.removeChild(node); } }

    // The signals marked, as they came: on one wave, the one with the most votes first.
    function order() {
      return Object.keys(marks).sort(function (a, b) { return marks[a].rank - marks[b].rank; });
    }

    function build(vote) {
      var node = el('div', '');
      node.id = MarkId + vote.signal;
      node.appendChild(el('div', 'proleak-wave-vote-flash'));
      node.appendChild(el('div', 'proleak-wave-vote-outline'));
      var disc = node.appendChild(badge(vote.signal));
      if (vote.votes > 1) { disc.appendChild(el('span', 'proleak-wave-vote-count', String(vote.votes))); }
      doc.body.appendChild(node);
      return node;
    }

    // Each mark over its wave, where the bar draws it now. An element stays as long as its vote
    // does, so moving it never plays its animation again.
    function place() {
      var names = order();
      names.forEach(function (name) {
        var mark = marks[name];
        var wave = names.filter(function (n) { return marks[n].vote.wave === mark.vote.wave; });
        var look = 'proleak-wave-vote proleak-wave-vote-' + name + ' proleak-wave-vote-' + wave.indexOf(name) + 'of' + wave.length;
        if (mark.node.className !== look) { mark.node.className = look; }
        var r = at(mark.vote.wave);
        mark.node.style.display = r ? '' : 'none';
        if (!r) { return; }
        mark.node.style.left = r.left + 'px';
        mark.node.style.top = r.top + 'px';
        mark.node.style.width = r.width + 'px';
        mark.node.style.height = r.height + 'px';
      });
    }

    // Signals announced together stand one under the other, each for its own time.
    function announce(signal) {
      var list = doc.getElementById(NoticesId);
      if (!list) {
        list = el('div', NoticesId);
        list.id = NoticesId;
        doc.body.appendChild(list);
      }
      var notice = el('div', 'proleak-wave-notice proleak-wave-vote-' + signal);
      notice.appendChild(badge(signal));
      notice.appendChild(el('div', 'proleak-wave-notice-text', Signals[signal].text));
      list.appendChild(notice);
      later(function () {
        remove(notice);
        if (!list.firstChild) { remove(list); }
      }, NoticeTime);
    }

    return {
      // The votes: for each signal (send, expect, save) that has any, the wave they lead to, how
      // many it has, and whether to show the signal in full. Those on one wave, the strongest first.
      set: function (m) {
        var votes = ((m && m.votes) || []).filter(function (v) { return v.wave >= 1 && Signals.hasOwnProperty(v.signal); });
        var kept = {};
        votes.forEach(function (v, rank) {
          var vote = { wave: Number(v.wave), signal: v.signal, votes: Number(v.votes) || 1 };
          var old = marks[vote.signal];
          // Another wave or count draws the mark again, so it catches the eye.
          var same = old && old.vote.wave === vote.wave && old.vote.votes === vote.votes;
          if (old && !same) { remove(old.node); }
          kept[vote.signal] = { vote: vote, rank: rank, node: same ? old.node : build(vote) };
        });
        Object.keys(marks).forEach(function (name) { if (!kept[name]) { remove(marks[name].node); } });
        marks = kept;
        place();
        if (!votes.length) {
          var list = doc.getElementById(NoticesId);
          if (list) { remove(list); }
        }
        votes.forEach(function (v) { if (v.announce) { announce(v.signal); } });
      },
      place: place,
      // The waves marked, each once, in order.
      waves: function () {
        return Object.keys(marks).map(function (name) { return marks[name].vote.wave; })
          .filter(function (w, i, all) { return all.indexOf(w) === i; }).sort(function (a, b) { return a - b; });
      },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakWaveVotes; }
