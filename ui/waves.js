// The top bar's waves while a game is watched. The game shows five of them (two before the current
// one, it, two after); while watching they keep their five places to the end of the game (fewer waves
// left leave the places on the right empty), and each sudden death, which plays wave 21 again, adds a
// wave 21 (a replay knows them all from the start, a game watched live adds each as it comes). Every
// wave of the game shows while the mouse is on them, on a player's name, or while Tab shows every
// lane; the waves shown before stay where they were, the others added on each side. On a player's
// name each wave they cleared gets a green tick and each they leaked the percent in red, with the
// mythium sent to them along the top of the wave; nothing shows of a wave not reached yet. During a
// replay a click on a wave goes to the build phase before it, or between that build phase and the
// wave's fight (playbar.js). While the game's debug mode is on in a game played (the sandbox, or
// -debug), every wave shows while the mouse is on them too, a left click on a wave asks ProLeak for
// it (-wave, or -start on the current one) and a right click locks the wave or unlocks it
// (-lockwave), in place of the game's ping; the game's padlock sits on the current wave while it is
// locked. In a game played outside debug mode every wave shows while the mouse is on them as well: a
// click on a wave not fought yet signals it to the team (left: a send, right: a send to expect,
// middle: saving), in place of the game's ping, and ProLeak hears which wave the mouse is on. The
// waves the team's signals lead to are marked (wavevotes.js), and show after the game's five while
// they are further on. In any game a plugin can show every wave and put a short text on each, until
// the game is left.
var ProLeakWaves = (function () {
  'use strict';
  var BadgesId = 'proleak-waves-badges';
  var IconsId = 'proleak-waves-icons';
  var OpenClass = 'proleak-waves-open';
  var ExtraClass = 'proleak-waves-extra';
  var FarClass = 'proleak-waves-far';
  var Cleared = 'hud/img/ui/accept-check.png';
  var Padlock = 'hud/img/small-icons/lock.png';
  var Color = /^#[0-9a-fA-F]{6}$/;

  // The game's last wave, which each sudden death plays again, and how many places its bar has.
  var LastWave = 21;
  var Places = 5;

  // holder: the object the game keeps its bindings on; seek(wave) goes to the build phase before
  // the wave, true when it could; redraw a ProLeakRedraw; wave() the wave the game is at; cheat(wave)
  // asks for a wave clicked in debug mode, cheat('lock') for a right click. play, for a game played:
  // signal(name, wave) tells the team, hover(wave) the wave the mouse is on (0: none), types a
  // ProLeakWaveTypes, votes the ProLeakWaveVotes module, and later(fn, ms) runs fn once the time
  // has passed.
  function create(doc, holder, seek, redraw, wave, cheat, play) {
    var real = null;
    var own = [];
    var all = [];
    var shownList = [];
    var watching = false;
    // The game's debug mode, in a game played, and its wave locked.
    var debug = false;
    var locked = false;
    var mouse = false;
    var advanced = false;
    var player = 0;
    var results = {};
    var received = {};
    var looking = false;
    // Each plugin's wish: { expanded, labels: { wave: text }, color }.
    var plugins = {};
    // While open: the first wave shown before and where it was, the bar moved to keep it there.
    var anchor = null;
    var moved = null;
    var shift = 0;
    // The opacity of the waves Tab adds and of their badges, as autotab fades them.
    var opacity = 1;
    // Sudden deaths so far, and in a replay how many the game has in all (null: not known).
    var suddenNow = 0;
    var suddenAll = null;
    // The wave icons loaded out of sight, by source.
    var preloaded = {};
    // In a game played: whether a click signals a wave, the first wave it can signal, and whether
    // the wave under the mouse is told. hovered is the one last told.
    var signals = false;
    var next = 0;
    var hovers = false;
    var hovered = 0;
    var votes = play && play.votes ? play.votes.create(doc, spot, play.later) : null;

    function el(tag, className, text) {
      var e = doc.createElement(tag);
      if (className) { e.className = className; }
      if (text !== undefined) { e.textContent = text; }
      return e;
    }

    function remove(id) {
      var old = doc.getElementById(id);
      if (old && old.parentNode) { old.parentNode.removeChild(old); }
    }

    function bodyClass(name, on) {
      var body = doc.body;
      var others = (body.className || '').split(' ').filter(function (c) { return c && c !== name; });
      body.className = (on ? others.concat([name]) : others).join(' ');
    }

    // Where the bar draws a wave's icon, or null while it does not show the wave (none while a
    // menu covers the game, which takes the waves back).
    function spot(number) {
      var list = all.length ? containers() : [];
      for (var i = 0; i < shownList.length; i++) {
        var w = shownList[i];
        if ((w.wave || w.waveNumber) !== number || w.repeat || w.empty || !list[i]) { continue; }
        var pic = list[i].querySelector ? list[i].querySelector('img.waves-bar-icon') : null;
        return (pic || list[i]).getBoundingClientRect();
      }
      return null;
    }

    // The waves as the game draws them, their tooltips with ProLeak's chart of types.
    function draw(list) {
      if (!real) { return; }
      var types = play && play.types;
      real.call(holder, !types ? list : list.map(function (w) {
        var text = types.tooltip(w.wave || w.waveNumber, w.tooltipText);
        if (text === w.tooltipText) { return w; }
        return { icon: w.icon, waveNumber: w.waveNumber, mythiumReceived: w.mythiumReceived, tooltipText: text };
      }));
    }

    function expanded() { return Object.keys(plugins).some(function (o) { return plugins[o].expanded; }); }

    function labelled() { return Object.keys(plugins).some(function (o) { return Object.keys(plugins[o].labels).length > 0; }); }

    function isOpen() { return all.length > 0 && ((watching && (mouse || advanced || player !== 0)) || ((debug || signals || hovers) && mouse) || expanded()); }

    // Every wave, as the game's own entries, with the mythium the game showed for the waves it
    // had; on a player's name the badges show theirs, above the waves.
    function full() { return rounds(); }

    // Every round of the game, as the game's own entries: each wave, then wave 21 again for each
    // sudden death. A round's waveNumber is what the game marks it by (the current one as the
    // wave the game is at, those before as past, those after as to come); wave is the wave it
    // plays, repeat which sudden death it is (0 for none).
    function rounds() {
      var mine = {};
      own.forEach(function (w) { mine[w.waveNumber] = w.mythiumReceived; });
      var out = all.map(function (w) {
        var mythium = !player && mine[w.waveNumber] >= 0 ? mine[w.waveNumber] : -1;
        return { icon: w.icon, waveNumber: w.waveNumber, tooltipText: w.tooltipText || '', mythiumReceived: mythium, wave: w.waveNumber, repeat: 0 };
      });
      var last = out.filter(function (w) { return w.wave === LastWave; })[0];
      if (!last) { return out; }
      var repeats = Math.max(suddenNow, suddenAll || 0);
      for (var k = 1; k <= repeats; k++) {
        out.push({ icon: last.icon, waveNumber: LastWave, tooltipText: renamed(last.tooltipText, LastWave + k), mythiumReceived: -1, wave: LastWave, repeat: k });
      }
      // In sudden death the game is at wave 21 for every round: only the one playing is current.
      if (repeats > 0) {
        out.forEach(function (w) {
          if (w.wave !== LastWave) { return; }
          w.waveNumber = w.repeat === suddenNow ? LastWave : w.repeat < suddenNow ? LastWave - 1 : LastWave + 1;
        });
      }
      return out;
    }

    // Wave 21's tooltip for a sudden death: the game's header counts on through them (wave 22, 23),
    // so its title takes that number; the rest is wave 21's, whose units it sends. The title's
    // number is the first 21 standing alone (never part of a colour or of another number).
    function renamed(text, number) {
      return String(text || '').replace(/(^|[^0-9a-fA-F#])21(?![0-9])/, function (all, before) { return before + number; });
    }

    // The round the game is at: its place among rounds(), or -1 when not known.
    function playing(list) {
      var at = wave ? Number(wave()) : 0;
      if (!(at >= 1)) { return -1; }
      for (var i = 0; i < list.length; i++) {
        if (list[i].wave === at && (at !== LastWave || list[i].repeat === suddenNow)) { return i; }
      }
      return -1;
    }

    // The game's five places while watching: two rounds before the current one, it, two after,
    // the places past the last round left empty so the rounds keep where they stand.
    function closed() {
      var list = rounds();
      var at = playing(list);
      if (at < 0) { return own; }
      var from = Math.max(0, at - 2);
      var shown = list.slice(from, from + Places);
      while (shown.length < Places) {
        shown.push({ icon: list[list.length - 1].icon, waveNumber: LastWave + 1, tooltipText: '', mythiumReceived: -1, wave: 0, repeat: 0, empty: true });
      }
      return shown;
    }

    // What the bar shows closed: the five places while watching, else the game's own.
    function base() { return watching && all.length ? closed() : far() || own; }

    // The game's five and the waves the team's signals lead to that come after them; null when the
    // game's own five have them all.
    function far() {
      if (!votes || !own.length) { return null; }
      var last = own[own.length - 1].waveNumber;
      var voted = votes.waves().filter(function (w) { return w > last; });
      var further = voted.length ? rounds().filter(function (w) { return voted.indexOf(w.wave) >= 0 && !w.repeat; }) : [];
      return further.length ? own.concat(further) : null;
    }

    // Mythium as the game writes it on a wave: up to 999, then in thousands.
    function amount(n) { return n < 1000 ? String(n) : (n / 1000).toFixed(1) + 'k'; }

    function containers() {
      return doc.querySelectorAll ? Array.prototype.slice.call(doc.querySelectorAll('#Masthead .waves-bar .waves-bar-icon-container')) : [];
    }

    // Over the waves shown: the player's results (a tick, or the percent leaked) and the mythium
    // sent to them above the wave, each plugin's text on the wave, one line each, and the padlock
    // on the current wave while debug mode locks it.
    function badges() {
      if (isOpen()) {
        hold();
        markExtras();
      }
      remove(BadgesId);
      var shown = isOpen() && player;
      var lockAt = debug && locked && !watching && wave ? Number(wave()) : 0;
      if (!shown && !labelled() && !(lockAt >= 1)) { return; }
      var layer = el('div', 'proleak-waves-badges');
      layer.style.opacity = String(opacity);
      layer.id = BadgesId;
      containers().forEach(function (c, i) {
        // A sudden death's round carries no results of its own.
        var entry = shownList[i];
        var wave = entry && !entry.repeat && !entry.empty ? (entry.wave || entry.waveNumber) : -1;
        var result = shown ? results[wave] : undefined;
        var mythium = shown && received[wave] >= 0 ? received[wave] : -1;
        var texts = Object.keys(plugins).sort().filter(function (o) { return plugins[o].labels[wave] !== undefined; });
        var padlock = lockAt >= 1 && wave === lockAt;
        if ((result === undefined || result < 0) && mythium < 0 && !texts.length && !padlock) { return; }
        // On the wave's own icon: its container holds more than the icon (its frame, its margin).
        var pic = c.querySelector ? c.querySelector('img.waves-bar-icon') : null;
        var on = pic && pic.getBoundingClientRect ? pic : c;
        var r = on.getBoundingClientRect ? on.getBoundingClientRect() : null;
        if (!r) { return; }
        var badge = el('div', 'proleak-waves-badge');
        badge.style.left = r.left + 'px';
        badge.style.top = r.top + 'px';
        badge.style.width = r.width + 'px';
        badge.style.height = r.height + 'px';
        if (result === 0) {
          var tick = el('img', 'proleak-waves-cleared');
          tick.setAttribute('src', Cleared);
          badge.appendChild(tick);
        } else if (result > 0) {
          badge.appendChild(el('span', 'proleak-waves-leak', result + '%'));
        }
        if (mythium >= 0) { badge.appendChild(el('span', 'proleak-waves-mythium', amount(mythium))); }
        if (padlock) { badge.appendChild(el('img', 'proleak-waves-lock')).setAttribute('src', Padlock); }
        if (texts.length) {
          var lines = badge.appendChild(el('div', 'proleak-waves-labels'));
          texts.forEach(function (o) {
            var line = lines.appendChild(el('div', 'proleak-waves-label', plugins[o].labels[wave]));
            if (plugins[o].color) { line.style.color = plugins[o].color; }
          });
        }
        layer.appendChild(badge);
      });
      doc.body.appendChild(layer);
    }

    // The bar opens: the first wave it shows now is the one to keep in place.
    function keep() {
      var first = containers()[0];
      var r = first && first.getBoundingClientRect ? first.getBoundingClientRect() : null;
      anchor = r && shownList[0] ? { wave: key(shownList[0]), left: r.left } : null;
    }

    // The game's wave icons set only their height: an icon takes its width once loaded. Every wave's
    // icon loads, out of sight, as the game's waves arrive, so the open bar is laid out at its full
    // width the first time it shows.
    function preload(waves) {
      var box = doc.getElementById(IconsId);
      if (!box) {
        box = el('div', IconsId);
        box.id = IconsId;
        doc.body.appendChild(box);
        preloaded = {};
      }
      waves.forEach(function (w) {
        var src = 'hud/img/' + w.icon;
        if (!w.icon || preloaded[src]) { return; }
        preloaded[src] = true;
        box.appendChild(el('img')).setAttribute('src', src);
      });
    }

    // An icon in the open bar loaded after the bar was laid out: the bar is held again.
    function reholdOnLoad(list) {
      list.forEach(function (c) {
        var pic = c.querySelector ? c.querySelector('img.waves-bar-icon') : null;
        if (!pic || pic.complete !== false || !pic.addEventListener || pic.proleakHeld) { return; }
        pic.proleakHeld = true;
        pic.addEventListener('load', function () { if (isOpen()) { badges(); } });
      });
    }

    // The open bar moved so the kept wave is where it was.
    function hold() {
      var list = containers();
      reholdOnLoad(list);
      var at = anchor ? shownList.map(key).indexOf(anchor.wave) : -1;
      var box = at >= 0 ? list[at] : null;
      if (!box || !box.getBoundingClientRect || !box.parentNode) { return; }
      if (moved !== box.parentNode) { release(); }
      moved = box.parentNode;
      shift += anchor.left - box.getBoundingClientRect().left;
      moved.style.marginLeft = shift + 'px';
    }

    // A round, told from the others: its wave and which sudden death.
    function key(w) { return (w.wave || w.waveNumber) + '/' + (w.repeat || 0) + (w.empty ? '/empty' : ''); }

    function release() {
      if (moved) { moved.style.marginLeft = ''; }
      moved = null;
      shift = 0;
    }

    // The waves the open bar adds to the game's five, marked for autotab's fade.
    function markExtras() {
      var five = base().map(key);
      containers().forEach(function (c, i) {
        var w = shownList[i];
        var extra = isOpen() && !!w && five.indexOf(key(w)) < 0;
        var others = (c.className || '').split(' ').filter(function (n) { return n && n !== ExtraClass; });
        c.className = (extra ? others.concat([ExtraClass]) : others).join(' ');
        c.style.opacity = extra ? String(opacity) : '';
        // An empty place keeps its room, unseen.
        c.style.visibility = w && w.empty ? 'hidden' : '';
      });
    }

    function show() {
      var open = isOpen();
      var opening = open && anchor === null;
      if (opening) { keep(); }
      if (!open) {
        anchor = null;
        release();
      }
      bodyClass(OpenClass, open);
      bodyClass(FarClass, !open && !watching && !!far());
      shownList = open ? full() : base();
      draw(shownList);
      if (open) { hold(); }
      markExtras();
      badges();
      if (votes) { votes.place(); }
      looking = open || labelled() || (debug && locked);
    }

    // The game draws its top bar's waves again: the badges go back over them.
    if (redraw) { redraw.after(['Wave'], function () {
      if (looking) { badges(); }
      if (votes) { votes.place(); }
    }); }

    // The game assigns its own function each time its top bar mounts: ProLeak hears every call.
    function relay(waves) {
      own = waves || [];
      if (isOpen() || (watching && all.length) || far()) { show(); } else {
        bodyClass(FarClass, false);
        shownList = own;
        draw(own);
        if (votes) { votes.place(); }
      }
    }
    if (holder) {
      var current = holder.refreshMastheadWavesBar;
      real = typeof current === 'function' ? current : null;
      try {
        Object.defineProperty(holder, 'refreshMastheadWavesBar', {
          configurable: true,
          get: function () { return relay; },
          set: function (fn) { real = typeof fn === 'function' ? fn : null; },
        });
      } catch (e) { real = null; }
    }

    function within(node, className) {
      for (var n = node; n; n = n.parentNode) {
        if ((' ' + (n.className || '') + ' ').indexOf(' ' + className + ' ') >= 0) { return n; }
      }
      return null;
    }

    // The wave of the bar a node is in, as the bar's entry, or null.
    function entryAt(node) {
      var box = within(node, 'waves-bar-icon-container');
      var index = box && within(box, 'waves-bar') ? containers().indexOf(box) : -1;
      return index >= 0 ? shownList[index] || null : null;
    }

    function tellHover(number) {
      if (number === hovered) { return; }
      hovered = number;
      play.hover(number);
    }

    function over(e) {
      if (!watching && !debug && !signals && !hovers) { return; }
      var on = !!within(e && e.target, 'waves-bar');
      // Read before the bar opens, which draws other waves in these places. Between two waves the
      // last one stays.
      var entry = on ? entryAt(e.target) : null;
      if (hovers && (!on || entry)) { tellHover(entry && !entry.empty ? entry.wave || entry.waveNumber : 0); }
      if (on === mouse) { return; }
      mouse = on;
      show();
    }

    // A wave already fought keeps the game's ping, which tells the mythium received on it.
    function signal(e, button) {
      var entry = entryAt(e.target);
      var name = ['send', 'save', 'expect'][button];
      var number = entry && !entry.repeat && !entry.empty ? entry.wave || entry.waveNumber : 0;
      if (!name || !next || number < next) { return; }
      play.signal(name, number);
      if (e.stopPropagation) { e.stopPropagation(); }
      if (e.preventDefault) { e.preventDefault(); }
    }

    // A left click on a wave: the replay goes to the build phase before it, or in debug mode the wave
    // is asked for, in place of the game's ping. In debug mode a right click locks the wave. In a
    // game played otherwise, a click signals the wave to the team.
    function press(e) {
      if ((!watching && !debug && !signals) || !e) { return; }
      // The game's page names the button by which (1: left, 3: right), else by button (0, 2).
      var button = e.which !== undefined ? e.which - 1 : e.button !== undefined ? e.button : 0;
      if (!watching && !debug) {
        signal(e, button);
        return;
      }
      var locks = debug && !watching && button === 2;
      if (button !== 0 && !locks) { return; }
      var box = within(e.target, 'waves-bar-icon-container');
      if (!box || !within(box, 'waves-bar')) { return; }
      var index = containers().indexOf(box);
      var entry = index >= 0 ? shownList[index] : null;
      // A sudden death's round, or an empty place, goes nowhere and pings nothing.
      if (entry && (entry.repeat || entry.empty)) {
        if (e.stopPropagation) { e.stopPropagation(); }
        if (e.preventDefault) { e.preventDefault(); }
        return;
      }
      var wave = entry ? entry.wave || entry.waveNumber : 0;
      if (!watching) {
        if (cheat && locks) { cheat('lock'); } else if (wave && cheat) { cheat(wave); }
        if (e.stopPropagation) { e.stopPropagation(); }
        if (e.preventDefault) { e.preventDefault(); }
        return;
      }
      if (wave && seek(wave)) {
        if (e.stopPropagation) { e.stopPropagation(); }
        if (e.preventDefault) { e.preventDefault(); }
      }
    }

    if (doc.addEventListener) {
      doc.addEventListener('mouseover', over);
      doc.addEventListener('mousedown', press, true);
    }

    return {
      // Every wave of the game: [{ waveNumber, icon, tooltipText }]; none once the game is left,
      // which ends every plugin's wish.
      waves: function (m) {
        all = (m.waves || []).slice();
        preload(all);
        if (play && play.types) { play.types.waves(all); }
        if (!all.length && Object.keys(plugins).length) {
          plugins = {};
          show();
          return;
        }
        if (isOpen() || watching) { show(); } else if (own.length) { relay(own); }
      },
      // What ProLeak's settings and the game allow: signals and the first wave they can name,
      // hover, and the types beside the timer and in the tooltips.
      looks: function (m) {
        signals = !!m.signals;
        next = signals ? Number(m.next) || 0 : 0;
        hovers = !!m.hover;
        if (!hovers) { hovered = 0; }
        if (play && play.types) { play.types.looks(m); }
        if (!signals && !hovers && !debug && !watching) { mouse = false; }
        if (own.length || watching) { show(); }
      },
      // The waves the team's signals lead to (ProLeakWaveVotes.set).
      vote: function (m) {
        if (!votes) { return; }
        votes.set(m);
        show();
      },
      // Sudden deaths so far, and in a replay how many the game has in all (null: not known).
      suddenDeath: function (now, total) {
        var n = now >= 0 ? Math.floor(now) : 0;
        var t = total >= 0 ? Math.floor(total) : null;
        if (n === suddenNow && t === suddenAll) { return; }
        suddenNow = n;
        suddenAll = t;
        if (watching) { show(); }
      },
      watching: function (on) {
        if (watching === on) { return; }
        watching = on;
        if (!on) {
          mouse = false;
          advanced = false;
          player = 0;
          all = [];
          suddenNow = 0;
          suddenAll = null;
        }
        show();
      },
      // The game's debug mode turned on or off, in a game played, and whether its wave is locked.
      debug: function (on, lock) {
        if (debug === !!on && locked === !!lock) { return; }
        debug = !!on;
        locked = debug && !!lock;
        if (!debug && !watching) { mouse = false; }
        show();
      },
      // The player on the name (0: none), the waves they cleared (0) or leaked (percent), and the mythium sent to them.
      focus: function (p, r, mythium) {
        player = p || 0;
        results = r || {};
        received = mythium || {};
        show();
      },
      advanced: function (on) {
        advanced = !!on;
        show();
      },
      // How far autotab has faded in the waves Tab adds (0 to 1).
      fade: function (level) {
        opacity = level;
        markExtras();
        var layer = doc.getElementById(BadgesId);
        if (layer) { layer.style.opacity = String(opacity); }
      },
      // A plugin's wish (m.id: '<plugin>/waves'): every wave shown, and a short text on some.
      set: function (m) {
        var owner = String(m.id || '').split('/')[0];
        if (!owner) { return; }
        var labels = {};
        Object.keys(m.labels || {}).forEach(function (w) {
          if (/^[0-9]{1,2}$/.test(w)) { labels[Number(w)] = String(m.labels[w]).slice(0, 12); }
        });
        if (!m.expanded && !Object.keys(labels).length) { delete plugins[owner]; } else {
          plugins[owner] = { expanded: !!m.expanded, labels: labels, color: Color.test(m.color || '') ? m.color : '' };
        }
        show();
      },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakWaves; }
