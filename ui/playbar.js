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
  var PauseId = 'proleak-playback-pause';
  var TimelineId = 'proleak-playback-timeline';
  var ContinueId = 'proleak-playback-continue';
  // The pale cursor following the mouse on the line, and what it reads under the time.
  var GhostId = 'proleak-timeline-ghost';
  var PeekId = 'proleak-timeline-peek';
  // While the timeline is over the top bar's row of waves, the page carries this class.
  var OverWaves = 'proleak-timeline-top';
  // Over the waves, the timeline is as tall as the band above the top bar, within these pixels.
  var LeastTall = 48;
  var MostTall = 72;
  // The timeline's steps between time marks, in seconds: the shortest that leaves at most MostMarks.
  var Steps = [30, 60, 120, 300, 600, 900, 1200, 1800, 3600];
  var MostMarks = 8;
  // A time label stays out when a wave's icon stands closer than this share of the line.
  var LabelRoom = 0.03;
  // A division halfway between two labelled ones, when it falls on a whole number of seconds this long or more.
  var LeastHalf = 15;
  // A click this close to the start of a phase goes to it.
  var SnapPixels = 6;
  // The game's shield, swords and arrows, solid: ProLeak makes the copies from the game's own as it
  // starts (the game draws the swords and shield faint, the arrows with soft edges).
  var BuildIcon = 'proleak/solid/ui/defense_wht.png';
  var LoopIcon = 'hud/img/small-icons/cycle.png';
  var PreviousIcon = 'proleak/solid/small-icons/left-arrow.png';
  var NextIcon = 'proleak/solid/small-icons/right-arrow.png';
  var FightIcon = 'proleak/solid/ui/attack_wht.png';
  var SeekingId = 'proleak-playback-seeking';
  var Spinner = 'hud/img/ui/loading.gif';
  var DimId = 'proleak-playback-dim';
  var DimClass = 'proleak-playback-dim';
  var DimOutClass = DimClass + ' proleak-playback-dim-out';
  // How long the screen takes to darken as the spinner shows, and to brighten once it goes (as
  // proleak.css animates it).
  var DimInMillis = 150;
  var DimOutMillis = 300;
  // The spinner is drawn, and the screen darkened, before the seek goes out: the game stands
  // still while it jumps.
  var DrawnMillis = DimInMillis;
  // Playback this close to where it went has arrived; the spinner goes after GiveUpMillis anyway.
  var ArrivedSeconds = 2;
  var GiveUpMillis = 15000;
  // Once a jump has landed, the next waits this long: the game is still bringing back the units'
  // models and effects.
  var SettleMillis = 750;

  function markStep(length) {
    for (var i = 0; i < Steps.length; i++) {
      if (length / Steps[i] <= MostMarks) { return Steps[i]; }
    }
    return Steps[Steps.length - 1] * Math.ceil(length / (Steps[Steps.length - 1] * MostMarks));
  }

  // The phase holding a second of the recording: the last mark at or before it ({ wave, fight,
  // seconds }), or null before the first build phase.
  function phaseAt(marks, seconds) {
    var best = null;
    (marks || []).forEach(function (k) {
      if (k.seconds <= seconds && (best === null || k.seconds >= best.seconds)) { best = k; }
    });
    return best;
  }

  // How far one second of the recording is from another, signed: +1:05, -0:30.
  function offset(seconds, from) {
    var d = Math.round(seconds - from);
    var s = Math.abs(d);
    return (d < 0 ? '-' : '+') + Math.floor(s / 60) + ':' + ('0' + (s % 60)).slice(-2);
  }

  // A time mark's label: 30s, 1mn, 1mn30, 10mn.
  function markLabel(seconds) {
    var minutes = Math.floor(seconds / 60);
    var rest = seconds % 60;
    if (minutes === 0) { return rest + 's'; }
    return minutes + 'mn' + (rest ? ('0' + rest).slice(-2) : '');
  }
  // The speed slider's labels, by rate.
  var RateLabels = { 0.125: '\u215B', 0.25: '\u00BC', 0.5: '\u00BD', 1: '1', 2: '2', 4: '4', 8: '8' };

  // later(fn, ms): runs fn after ms (setTimeout by default).
  function create(doc, send, later) {
    var after = later || function (fn, ms) { setTimeout(fn, ms); };
    var state = null;        // the last playback.bar message
    var going = null;        // the seconds a seek goes to, until playback is there
    var timelineOpen = false;
    var placed = null;       // where the timeline was dragged to: { left, top, width } in pixels
    var moving = null;       // the timeline being dragged: { dx, dy } from its corner to the mouse
    var movable = false;     // the game lets its HUD be moved (its key held): the timeline moves too
    var dragging = null;     // the slider being dragged: { track, knob, index }
    var pointing = false;    // the game's pointing cursor shows, the mouse on the timeline's line
    var peeking = null;      // the second of the recording under the mouse on the line, where a click goes
    var resting = false;     // a jump just landed: no other goes out for SettleMillis

    function control(button, value) {
      var m = { op: 'playback.control', id: 'core/playback', button: button };
      if (value !== undefined) { m.value = value; }
      send(m);
    }

    // A jump is under way: sent and not yet answered, or the host still loading the point it went
    // to (its towers still being filed). The spinner shows and nothing moves playback meanwhile.
    function busy() { return !!going || !!(state && state.loading); }

    // A press that moves playback, left out while busy.
    function act(button, value) {
      if (!busy()) { control(button, value); }
    }

    function showSpinner() {
      dim(true);
      if (doc.getElementById(SeekingId)) { return; }
      var spinner = el('img', 'proleak-playback-seeking');
      spinner.id = SeekingId;
      spinner.setAttribute('src', Spinner);
      doc.body.appendChild(spinner);
    }

    function hideSpinner() {
      remove(SeekingId);
      dim(false);
    }

    // The screen behind the spinner darkens as it shows, and brightens again as it goes; the shade
    // is taken away once it has.
    function dim(on) {
      var shade = doc.getElementById(DimId);
      if (on) {
        if (!shade) {
          shade = el('div', DimClass);
          shade.id = DimId;
          doc.body.appendChild(shade);
        } else if (shade.className !== DimClass) {
          shade.className = DimClass;
        }
        return;
      }
      if (!shade || shade.className === DimOutClass) { return; }
      shade.className = DimOutClass;
      after(function () {
        if (shade.className === DimOutClass && shade.parentNode) { shade.parentNode.removeChild(shade); }
      }, DimOutMillis);
    }

    function remove(id) {
      var old = doc.getElementById(id);
      if (old && old.parentNode) { old.parentNode.removeChild(old); }
    }

    function arrived() {
      going = null;
      hideSpinner();
    }

    function settle() {
      resting = true;
      after(function () { resting = false; }, SettleMillis);
    }

    // A jump may go out: none under way, and the last one has settled.
    function free() { return !busy() && !resting; }

    // Playback goes to a second of the recording: the spinner shows, then the seek goes out. A
    // second playback is already at goes nowhere.
    function seek(seconds) {
      if (!free() || (state && Math.abs(seconds - (state.seconds || 0)) < 1)) { return; }
      spin({ seconds: seconds }, function () { control('seek', seconds); });
    }

    // Playback goes to another wave or fight (a button beside the time): the spinner shows until
    // the time moves, then the press goes out.
    function jump(button) {
      if (!free()) { return; }
      spin({ from: state ? state.seconds || 0 : 0 }, function () { control(button); });
    }

    // Whether playback is where a seek or jump went.
    function there(target, seconds) {
      return target.seconds !== undefined ? Math.abs(seconds - target.seconds) <= ArrivedSeconds
        : Math.abs(seconds - target.from) > ArrivedSeconds;
    }

    function spin(target, go) {
      going = target;
      showSpinner();
      after(go, DrawnMillis);
      after(function () { if (going === target) { arrived(); } }, GiveUpMillis);
    }

    function el(tag, className, text) {
      var e = doc.createElement(tag);
      if (className) { e.className = className; }
      if (text !== undefined) { e.textContent = text; }
      return e;
    }

    function link(label, onPress, extra) {
      var span = el('span', 'debug-link' + (extra ? ' ' + extra : ''), label);
      span.addEventListener('mousedown', function (e) {
        if (e && e.stopPropagation) { e.stopPropagation(); }
        onPress(e);
      });
      return span;
    }

    function rateIndex(rates, rate) {
      var best = 0;
      for (var i = 1; i < rates.length; i++) {
        if (Math.abs(Math.log(rates[i]) - Math.log(rate)) < Math.abs(Math.log(rates[best]) - Math.log(rate))) { best = i; }
      }
      return best;
    }

    // The notch under a point of the track, by its left edge and width.
    function notchAt(track, x, count) {
      var box = track.getBoundingClientRect();
      var ratio = box.width > 0 ? (x - box.left) / box.width : 0;
      return Math.max(0, Math.min(count - 1, Math.round(ratio * (count - 1))));
    }

    function place(knob, index, count) { knob.style.left = (count > 1 ? index / (count - 1) * 100 : 0) + '%'; }

    function speed(m) {
      var rates = m.rates || [1];
      var box = el('span', 'proleak-speed');
      var track = el('span', 'proleak-speed-track');
      rates.forEach(function (r, i) {
        var notch = el('span', 'proleak-speed-notch');
        place(notch, i, rates.length);
        track.appendChild(notch);
        var label = el('span', 'proleak-speed-label', RateLabels[r] || String(r));
        place(label, i, rates.length);
        track.appendChild(label);
      });
      var knob = el('span', 'proleak-speed-knob');
      place(knob, rateIndex(rates, m.rate || 1), rates.length);
      track.appendChild(knob);
      track.addEventListener('mousedown', function (e) {
        if (e && e.stopPropagation) { e.stopPropagation(); }
        dragging = { track: track, knob: knob, index: notchAt(track, e.clientX, rates.length) };
        place(knob, dragging.index, rates.length);
      });
      box.appendChild(track);
      return box;
    }

    function moved(e) {
      if (moving) {
        placed = { left: Math.max(0, e.clientX - moving.dx), top: Math.max(0, e.clientY - moving.dy), width: moving.width };
        var panel = doc.getElementById(TimelineId);
        if (panel) { put(panel); }
        bodyClass(OverWaves, false);
        return;
      }
      if (!dragging || !state) { return; }
      var count = (state.rates || [1]).length;
      dragging.index = notchAt(dragging.track, e.clientX, count);
      place(dragging.knob, dragging.index, count);
    }

    function released() {
      moving = null;
      if (!dragging || !state) { return; }
      var rate = (state.rates || [1])[dragging.index];
      dragging = null;
      if (rate !== state.rate) { act('rate', rate); }
    }

    // Whether a node is in the top bar's wave number (the game's waves shield).
    function inShield(node) {
      for (var n = node; n && n !== doc.body; n = n.parentNode) {
        if ((' ' + (n.className || '') + ' ').indexOf(' waves-shield ') >= 0) { return true; }
      }
      return false;
    }

    function inTimeline(node) {
      for (var n = node; n && n !== doc.body; n = n.parentNode) {
        if (n.id === TimelineId) { return true; }
      }
      return false;
    }

    // A right click on the wave number shows or hides the timeline, before the game takes it as a
    // ping of the wave; one on the timeline hides it.
    function rightClicked(e) {
      // The game's page names the button by which (3: right), as its own wave shield reads it.
      var right = e && (e.which === 3 || (e.which === undefined && e.button === 2));
      if (!state || !right || !(inShield(e.target) || inTimeline(e.target))) { return; }
      if (e.stopPropagation) { e.stopPropagation(); }
      if (e.preventDefault) { e.preventDefault(); }
      control('timeline');
    }

    function inLine(node) {
      for (var n = node; n && n !== doc.body; n = n.parentNode) {
        if ((' ' + (n.className || '') + ' ').indexOf(' proleak-timeline-line ') >= 0) { return true; }
      }
      return false;
    }

    // The game draws its own cursor: its pointing one while a click on the line goes somewhere.
    function point(on) {
      if (on === pointing) { return; }
      pointing = on;
      send({ op: 'cursor.point', id: 'core/playback', on: on });
    }

    if (doc.addEventListener) {
      doc.addEventListener('mouseover', function (e) {
        var on = !!state && timelineOpen && inLine(e && e.target);
        point(on);
        if (!on && peeking !== null) { peek(null); }
      });
      doc.addEventListener('mousedown', rightClicked, true);
      doc.addEventListener('mousemove', moved);
      doc.addEventListener('mouseup', released);
    }

    function bodyClass(name, on) {
      var others = (doc.body.className || '').split(' ').filter(function (c) { return c && c !== name; });
      doc.body.className = (on ? others.concat([name]) : others).join(' ');
    }

    // Over the top bar's row of waves: from the top of the screen down to the waves' foot.
    function overWaves(panel) {
      var waves = doc.querySelector ? doc.querySelector('#Masthead .waves-bar') : null;
      var r = waves && waves.getBoundingClientRect ? waves.getBoundingClientRect() : null;
      var foot = r ? r.top + r.height : 0;
      panel.style.height = Math.max(LeastTall, Math.min(MostTall, foot)) + 'px';
    }

    function put(panel) {
      panel.style.left = placed.left + 'px';
      panel.style.top = placed.top + 'px';
      if (placed.width > 0) { panel.style.width = placed.width + 'px'; }
      panel.style.right = panel.style.bottom = 'auto';
    }

    function clock(seconds) {
      var s = Math.max(0, Math.floor(seconds));
      return Math.floor(s / 60) + ':' + ('0' + (s % 60)).slice(-2);
    }

    function at(seconds, length) { return (length > 0 ? Math.max(0, Math.min(1, seconds / length)) * 100 : 0) + '%'; }

    // The start of a phase within SnapPixels of a point of the line, the nearest one.
    function nearest(marks, x, width, length) {
      var best = null;
      marks.forEach(function (mark) {
        var at = length > 0 ? mark.seconds / length * width : 0;
        var d = Math.abs(at - x);
        if (d <= SnapPixels && (best === null || d < best.d)) { best = { d: d, seconds: mark.seconds }; }
      });
      return best;
    }

    // Where a click at a point of the line goes: the start of a phase within SnapPixels, else the
    // second under it.
    function target(line, x, m) {
      var length = m.length || 0;
      var box = line.getBoundingClientRect();
      var ratio = box.width > 0 ? Math.max(0, Math.min(1, (x - box.left) / box.width)) : 0;
      var near = nearest(m.marks || [], ratio * box.width, box.width, length);
      return near ? near.seconds : Math.round(ratio * length);
    }

    // The point under the mouse (null: none): the pale cursor there, and under the time, what it is.
    function peek(seconds) {
      peeking = seconds;
      var ghost = doc.getElementById(GhostId);
      var read = doc.getElementById(PeekId);
      if (!ghost || !read || !state) { return; }
      var length = state.length || 0;
      ghost.style.display = seconds === null ? 'none' : 'block';
      if (seconds !== null) { ghost.style.left = at(seconds, length); }
      while (read.children.length) { read.removeChild(read.children[0]); }
      read.style.visibility = seconds === null ? 'hidden' : 'visible';
      if (seconds === null) { return; }
      read.appendChild(el('span', 'proleak-timeline-peek-time', clock(seconds)));
      var phase = phaseAt(state.marks, seconds);
      if (phase) {
        var icon = el('img', 'proleak-timeline-peek-icon');
        icon.setAttribute('src', phase.fight ? FightIcon : BuildIcon);
        read.appendChild(icon);
        read.appendChild(el('span', phase.fight ? 'proleak-timeline-peek-fight' : 'proleak-timeline-peek-build',
          'W' + phase.wave + (phase.fight ? ' fight' : ' build')));
      } else {
        read.appendChild(el('span', 'proleak-timeline-peek-build', ' start'));
      }
      read.appendChild(el('span', 'proleak-timeline-peek-offset', offset(seconds, state.seconds || 0)));
    }

    // The controls under the time: the previous wave's build phase, the wave playing, the next
    // wave's build phase; the wave's fight looped (lit while on); and the wave's other phase (its
    // fight in its build phase, its build phase in its fight), showing the phase it goes to.
    function controls(m) {
      var row = el('div', 'proleak-timeline-controls');
      var phase = phaseAt(m.marks, m.seconds || 0) || (m.marks || [])[0] || null;
      function step(src, title, press, extra) {
        var b = el('img', 'proleak-timeline-step' + (extra ? ' ' + extra : ''));
        b.setAttribute('src', src);
        b.setAttribute('title', title);
        b.addEventListener('mousedown', function (e) {
          if (e && e.stopPropagation) { e.stopPropagation(); }
          press();
        });
        row.appendChild(b);
      }
      step(PreviousIcon, 'Previous wave', function () { jump('previous'); });
      row.appendChild(el('span', 'proleak-timeline-wave-now', phase ? 'W' + phase.wave : ''));
      step(NextIcon, 'Next wave', function () { jump('next'); });
      row.appendChild(el('span', 'proleak-timeline-gap'));
      step(LoopIcon, m.loop ? 'Stop looping wave ' + m.loop + "'s fight" : "Loop this wave's fight", function () { act('loop'); },
        m.loop ? 'proleak-timeline-on' : '');
      var fight = !!(phase && phase.fight);
      step(fight ? BuildIcon : FightIcon, fight ? "This wave's build phase" : "This wave's fight", function () { jump('phase'); });
      return row;
    }

    function timeline(m) {
      var length = m.length || 0;
      var panel = el('div', 'proleak-timeline');
      panel.id = TimelineId;
      var clockBox = panel.appendChild(el('div', 'proleak-timeline-clock'));
      clockBox.appendChild(el('div', 'proleak-timeline-now', clock(m.seconds || 0) + ' / ' + clock(length)));
      clockBox.appendChild(controls(m));
      clockBox.appendChild(el('div', 'proleak-timeline-peek')).id = PeekId;
      // While the game lets its HUD be moved, anywhere on the panel but its line moves it, at the
      // width it had, outlined as the game outlines its own modules then; otherwise it stays put.
      if (movable) { panel.className += ' draggable-border'; }
      panel.addEventListener('mousedown', function (e) {
        if (e && e.stopPropagation) { e.stopPropagation(); }
        if (!movable) { return; }
        var box = panel.getBoundingClientRect();
        moving = { dx: e.clientX - box.left, dy: e.clientY - box.top, width: box.width };
      });
      if (placed) { put(panel); }
      var line = el('div', 'proleak-timeline-line');
      // While the HUD can be moved, a press on the line moves the panel too: it goes nowhere.
      line.addEventListener('mousedown', function (e) {
        if (movable) { return; }
        if (e && e.stopPropagation) { e.stopPropagation(); }
        seek(target(line, e.clientX, m));
      });
      line.addEventListener('mousemove', function (e) { if (state && !movable) { peek(target(line, e.clientX, state)); } });
      line.appendChild(el('span', 'proleak-timeline-rail'));
      var builds = (m.marks || []).filter(function (k) { return !k.fight && k.icon; });
      var step = markStep(length);
      var half = step / 2 >= LeastHalf && step % 2 === 0;
      for (var t = half ? step / 2 : step; t < length; t += half ? step / 2 : step) {
        var labelled = t % step === 0;
        var division = el('span', 'proleak-timeline-division' + (labelled ? '' : ' proleak-timeline-half'));
        division.style.left = at(t, length);
        line.appendChild(division);
        var crowded = builds.some(function (k) { return Math.abs(k.seconds - t) < LabelRoom * length; });
        if (labelled && !crowded) {
          var label = el('span', 'proleak-timeline-minute', markLabel(t));
          label.style.left = at(t, length);
          line.appendChild(label);
        }
      }
      (m.marks || []).forEach(function (mark) {
        var spot = el('span', 'proleak-timeline-mark ' + (mark.fight ? 'proleak-timeline-fight' : 'proleak-timeline-build'));
        spot.style.left = at(mark.seconds, length);
        spot.setAttribute('title', (mark.fight ? 'Wave ' : 'Build phase of wave ') + mark.wave);
        if (!mark.fight && mark.icon) {
          var wave = el('img', 'proleak-timeline-wave');
          wave.setAttribute('src', mark.icon);
          spot.appendChild(wave);
        }
        var phase = el('img', 'proleak-timeline-phase');
        phase.setAttribute('src', mark.fight ? FightIcon : BuildIcon);
        spot.appendChild(phase);
        spot.addEventListener('mousedown', function (e) {
          if (e && e.stopPropagation) { e.stopPropagation(); }
          seek(mark.seconds);
        });
        line.appendChild(spot);
      });
      var cursor = el('span', 'proleak-timeline-cursor');
      cursor.style.left = at(m.seconds || 0, length);
      cursor.appendChild(el('span', 'proleak-timeline-knob'));
      line.appendChild(cursor);
      var ghost = line.appendChild(el('span', 'proleak-timeline-ghost'));
      ghost.id = GhostId;
      ghost.appendChild(el('span', 'proleak-timeline-ghost-knob'));
      panel.appendChild(line);
      return panel;
    }

    // The game's own words for a key, where its page has them.
    function said(key, fallback) {
      return typeof loc === 'function' ? loc(key, fallback) : fallback;
    }

    // A recording that ran out before its end screen (a player left, the recording stopped): the
    // Continue the game shows in the middle at a match's end, without a victory or a defeat. One
    // that reached its end screen has the game's own.
    function continueButton(m) {
      var shown = !!(m.finished && !m.ended);
      var old = doc.getElementById(ContinueId);
      if (!shown) { remove(ContinueId); return; }
      if (old) { return; }
      var box = el('div', 'proleak-playback-continue');
      box.id = ContinueId;
      var button = box.appendChild(el('div', 'proleak-playback-continue-button', said('continue', 'Continue')));
      button.addEventListener('mousedown', function (e) {
        if (e && e.stopPropagation) { e.stopPropagation(); }
        control('quit');
      });
      doc.body.appendChild(box);
    }

    // The game's own pause button, where the sandbox shows it.
    function pause(m) {
      var img = doc.getElementById(PauseId);
      var home = doc.querySelector ? doc.querySelector('#Masthead .Wave') : null;
      if (!img) {
        img = el('img', 'pause proleak-playback-pause');
        img.id = PauseId;
        img.addEventListener('mousedown', function () { act(state && state.paused ? 'play' : 'pause'); });
      }
      img.setAttribute('src', 'hud/img/small-icons/' + (m.paused ? 'unpause.png' : 'pause.png'));
      return { img: img, home: home };
    }

    // The game left its match view (its menu, its end screen, its loading screen): the bar is part
    // of the match's interface, so it is away at once, and back as it was once the match shows.
    var away = false;
    var last = null;

    function view(name) {
      var was = away;
      away = String(name || '').toLowerCase() !== 'game';
      if (away !== was && last) { draw(last); }
    }

    function set(m) {
      last = m;
      draw(m);
    }

    function draw(m) {
      if (away && m.show) {
        var hidden = {};
        for (var k in m) { if (Object.prototype.hasOwnProperty.call(m, k)) { hidden[k] = m[k]; } }
        hidden.show = false;
        m = hidden;
      }
      // The host took the jump up (it loads), refused it (it says why in the chat), or it landed
      // where it went with nothing left to load.
      var wasBusy = busy();
      if (going && m.loading) { going.taken = true; }
      if (!m.show || m.refused || (going && !m.loading && (going.taken || there(going, m.seconds)))) { arrived(); }
      if (wasBusy && !going && m.show && !m.loading && !m.refused) { settle(); }
      // A jump the bar did not send (a loop, a chat command) loads too.
      if (m.show && (m.loading || going)) { showSpinner(); } else if (!going) { hideSpinner(); }
      if (!m.show) {
        state = null;
        remove(Id);
        remove(PauseId);
        remove(ContinueId);
        remove(TimelineId);
        bodyClass(OverWaves, false);
        point(false);
        peeking = null;
        return;
      }
      // Once the game is over, a Continue is all there is: nothing goes back into it.
      if (m.over) {
        state = m;
        remove(Id);
        remove(PauseId);
        remove(TimelineId);
        hideSpinner();
        bodyClass(OverWaves, false);
        point(false);
        peeking = null;
        continueButton(m);
        return;
      }
      state = m;
      // Hidden, the timeline forgets where it was dragged to: shown again, it is back over the waves.
      if (!m.timeline) { placed = null; moving = null; }
      timelineOpen = !!m.timeline;
      var p = pause(m);
      var keep = dragging ? doc.getElementById(Id) : null;
      if (!keep) {
        remove(Id);
        var box = el('div', 'proleak-playback-bar');
        box.id = Id;
        var row = el('div', 'proleak-playback-row');
        row.appendChild(speed(m));
        box.appendChild(row);
        // In the top bar as the game's own sandbox buttons are, beside its waves rather than in
        // them: the game shows the wave's tooltip while the mouse is anywhere in its waves.
        (doc.getElementById('Masthead') || doc.body).appendChild(box);
      }
      under(doc.getElementById(Id), p.home);
      var home = p.home || doc.getElementById(Id);
      if (p.img.parentNode !== home) { home.appendChild(p.img); }
      continueButton(m);
      remove(TimelineId);
      if (timelineOpen) {
        var panel = doc.body.appendChild(timeline(m));
        if (!placed) { overWaves(panel); }
        peek(peeking);
      } else {
        peeking = null;
      }
      bodyClass(OverWaves, timelineOpen && !placed);
      if (!timelineOpen) { point(false); }
    }

    // The bar right under the pause button: the bottom of the game's waves, in the top bar.
    function under(box, wave) {
      var masthead = box && box.parentNode;
      if (!wave || !masthead || !wave.getBoundingClientRect || !masthead.getBoundingClientRect) { return; }
      var w = wave.getBoundingClientRect();
      var m = masthead.getBoundingClientRect();
      box.style.top = (w.top + w.height - m.top) + 'px';
    }

    // Goes to the build phase before a wave; from that build phase, to the wave's fight, and from
    // the fight back to its build phase. False when the recording does not hold the wave.
    function seekWave(wave) {
      if (!state) { return false; }
      var marks = state.marks || [];
      var build = marks.filter(function (k) { return !k.fight && k.wave === wave; })[0];
      if (!build) { return false; }
      if (!free()) { return true; }
      var fight = marks.filter(function (k) { return k.fight && k.wave === wave; })[0];
      // The bar counts whole seconds: playback just sent to the build phase reads a second short.
      var at = going ? going.seconds : state.seconds;
      var inBuild = fight && at > build.seconds - 1 && at < fight.seconds;
      seek(inBuild ? fight.seconds : build.seconds);
      return true;
    }

    // The game turned moving its HUD on or off (enableAllModuleDragging, while its key is held).
    function draggable(on) {
      movable = !!on;
      if (!movable) { moving = null; }
      var panel = doc.getElementById(TimelineId);
      if (panel) { panel.className = 'proleak-timeline' + (movable ? ' draggable-border' : ''); }
    }

    if (typeof engine !== 'undefined' && engine && engine.on) { engine.on('enableAllModuleDragging', draggable); }

    return { set: set, view: view, seekWave: seekWave, draggable: draggable };
  }

  return { create: create, markStep: markStep, markLabel: markLabel, phaseAt: phaseAt, offset: offset };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakPlaybar; }
