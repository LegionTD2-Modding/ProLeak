// The wave a team's signals lead to, marked on the top bar: an outline and an icon over the wave,
// green with crossed swords for a send, red with a shield for a send to expect, blue with the
// game's save icon for saving, and how many players signalled it when several did. The mark
// bounces in with a flash of its color, then stays with a soft glow. When the wave is the one being
// built for, the signal shows in full under the top bar for a few seconds.
var ProLeakWaveVotes = (function () {
  'use strict';
  var MarkId = 'proleak-wave-vote';
  var NoticeId = 'proleak-wave-notice';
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
    var vote = null;
    var notices = 0;

    function drop(id) {
      var old = doc.getElementById(id);
      if (old && old.parentNode) { old.parentNode.removeChild(old); }
    }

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

    // The mark over its wave, where the bar draws it now. The same element stays as long as the
    // vote does, so moving it never plays its animation again.
    function place() {
      var r = vote ? at(vote.wave) : null;
      var mark = doc.getElementById(MarkId);
      if (!vote) {
        drop(MarkId);
        return;
      }
      if (!mark) {
        mark = el('div', 'proleak-wave-vote proleak-wave-vote-' + vote.signal);
        mark.id = MarkId;
        mark.appendChild(el('div', 'proleak-wave-vote-flash'));
        mark.appendChild(el('div', 'proleak-wave-vote-outline'));
        var disc = mark.appendChild(badge(vote.signal));
        if (vote.votes > 1) { disc.appendChild(el('span', 'proleak-wave-vote-count', String(vote.votes))); }
        doc.body.appendChild(mark);
      }
      mark.style.display = r ? '' : 'none';
      if (!r) { return; }
      mark.style.left = r.left + 'px';
      mark.style.top = r.top + 'px';
      mark.style.width = r.width + 'px';
      mark.style.height = r.height + 'px';
    }

    function announce(signal) {
      drop(NoticeId);
      var notice = el('div', 'proleak-wave-notice proleak-wave-vote-' + signal);
      notice.id = NoticeId;
      notice.appendChild(badge(signal));
      notice.appendChild(el('div', 'proleak-wave-notice-text', Signals[signal].text));
      doc.body.appendChild(notice);
      var number = ++notices;
      later(function () { if (number === notices) { drop(NoticeId); } }, NoticeTime);
    }

    return {
      // The wave the votes lead to (0: none), its signal (send, expect, save), how many votes it
      // has, and whether to show the signal in full.
      set: function (m) {
        vote = m && m.wave >= 1 && Signals.hasOwnProperty(m.signal) ? { wave: Number(m.wave), signal: m.signal, votes: Number(m.votes) || 1 } : null;
        drop(MarkId);
        place();
        if (!vote) { drop(NoticeId); } else if (m.announce) { announce(vote.signal); }
      },
      place: place,
      wave: function () { return vote ? vote.wave : 0; },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakWaveVotes; }
