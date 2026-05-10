// The HUD of a watched game (a replay, or a game spectated). ProLeak's boards take the place of the
// game's scoreboard and power scores: one under each pane of the overview, one in the seam of two
// panes stacked in a column (the upper pane's players above the column titles, the lower pane's
// below), or one across the bottom of the screen in the standard view. Read top to bottom, a board
// lists the players as their lanes stand left to right. A line holds how the player sends, their
// name, rank and shutdown bounty flame, legion and fighters, then the resources and the rerolls; Q
// puts the legion spells (after the fighters), the leak totals (in the resources' place) and the
// power score. The name, legion and fighters columns have no title. The mouse on a legion shows every
// spell its player chose; on the legion spell's title, the spells everyone chose from; on a line's
// fighters, how many of each kind stand on the player's lane. A replay leaves out the columns the
// recording never fills (the rerolls unless it knows every player's); a game watched live shows the
// rerolls while every player's are known. Each column is as wide as the widest of its entries so far
// this game, on every board; a replay makes it as wide as its widest entry of the whole recording
// from the start. The mouse on a line, or Tab for every line at once, shows the player's fighters
// over their lane, opens their line in full and shows, either side, what they send and the king
// upgrades they buy with an arrow in the colour of the player they send to (left), and an arrow in
// the colour of the player sending to them with what that player sends (right). While the overview
// shows, the minimap, the teammates block and the Ready button's line go, and the game's end banner
// in the middle is hidden: each side shows its own. A thin bar in the boards' title colour parts the
// left panes from the right ones, under everything else on the page.
var ProLeakOverview = (function () {
  'use strict';
  // The end popup's banner: its title sits this far down, over the emblem its header draws.
  var BannerTop = '35.18vh';
  var BannerArt = 'img/victory/';
  var LookEvery = 250;
  // How long autotab fades the lanes in or out, and how often a fade steps, in milliseconds.
  var FadeMs = 500;
  var FadeStep = 25;
  // A line shows this many fighters, then how many more; open, it shows them all.
  var MostFighters = 8;
  // The bottom right menu buttons stay clear of the right boards.
  var MenuRoom = 48;
  // The queues whose ranks a player can hide (the game's stackrank).
  var Classic = ['Classic', 'ClassicNoob', 'ClassicSortaNoob', 'Pve'];
  // A send decision as the game's teammates block marks it: nothing to save, a green tick for
  // sending for income, a red one for sending for power.
  var Decisions = { 2: ['hud/img/ui/accept-check.png', 'income'], 3: ['hud/img/ui/accept-check-red.png', 'power'] };
  var Stats = [
    ['hud/img/icons/Gold.png', 'gold'], ['hud/img/icons/Mythium.png', 'mythium'], ['hud/img/icons/Worker.png', 'workers'],
    ['hud/img/icons/Income.png', 'income'], ['hud/img/icons/Value32.png', 'value'],
    [['net_worth', 'Net Worth', 'Worth'], 'netWorth'], [['lost_to_leaks', 'Lost To Leaks', 'Lost'], 'lostToLeaks'],
    [['gained_from_leaks', 'Gained from Leaks', 'Gained'], 'gainedFromLeaks'], [['leak_value', 'Leak Value', 'Leak'], 'leakValue'],
    [['catch_value', 'Catch Value', 'Catch'], 'catchValue'], [['total_mythium', 'Total Mythium', 'Total'], 'totalMythium'],
  ];
  // Every board's columns, each at a width set ahead (pixels), so a board never moves as its numbers
  // change and the boards of a game are all one size; text aligns left only in the name and the
  // fighters.
  var Columns = [
    ['legion', 22], ['name', 134, 'left'], ['fighters', 18 * MostFighters + 30, 'left'],
    ['gold', 42], ['mythium', 42], ['workers', 42], ['income', 42], ['value', 48],
    ['netWorth', 52], ['lostToLeaks', 52], ['gainedFromLeaks', 52], ['leakValue', 52], ['catchValue', 52], ['totalMythium', 52],
    ['power', 78],
  ];
  // The standard view's one board is this much larger: its columns, text and icons.
  var Larger = 1.4;
  var Arrow = '\u2192';
  var Color = /^(#[0-9a-fA-F]{3,8}|rgba?\([0-9., ]+\))$/;
  var Path = /^(?!.*\.\.)[A-Za-z0-9_ .\/-]+$/;
  var BoardsId = 'proleak-overview-boards';
  var FightersId = 'proleak-board-all-fighters';

  // hooks: text(key, fallback) for the game's words, simpleRatingImage(rating, classic), queue(),
  // number(value) as the game writes a power score, focus(player, results, received) and
  // advanced(on) while the top bar shows every wave for Tab, width() and height() of the screen in pixels,
  // later(fn, ms) to run something once after a while.
  function create(doc, send, engine, every, stop, hooks) {
    var game = hooks || {};
    var watching = false;
    var shown = false;
    var timer = null;
    var panes = [];
    var standard = false;
    var info = null;
    var leaks = null;
    var stackrank = [];
    var players = {};
    var hovered = 0;
    var fightersOf = 0;
    var fightersAt = null;
    var advanced = false;
    // What shows every lane (advanced): with autotab on (-autotab), each build phase of the
    // overview (auto) and Tab while held; with it off, Tab, which toggles. Autotab fades the lanes
    // in and out (fade: their opacity now).
    var autotabOn = false;
    var build = false;
    var held = false;
    var toggled = false;
    var auto = false;
    var fade = 1;
    var fading = 0;
    // The strips either side of the lines drawn now, which autotab fades.
    var linkNames = [];

    function text(key, fallback) { return game.text ? game.text(key, fallback) : fallback; }

    function el(tag, className, content) {
      var e = doc.createElement(tag);
      if (className) { e.className = className; }
      if (content !== undefined) { e.textContent = content; }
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

    // The popup's header that holds a title (an h1 holds the title, the header the h1), or the title's parent.
    function headerOf(title) {
      for (var n = title.parentNode, up = 0; n && up < 4; n = n.parentNode, up++) {
        if ((' ' + (n.className || '') + ' ').indexOf(' header ') >= 0) { return n; }
      }
      return title.parentNode;
    }

    // The game draws its banner again whenever the popup redraws: it is hidden each time. The
    // banner is the popup's header, its emblem the header's background: the whole header hides.
    function hideBanner() {
      var titles = doc.querySelectorAll ? doc.querySelectorAll('div.victory, div.defeat') : [];
      for (var i = 0; i < titles.length; i++) {
        var title = titles[i];
        var header = headerOf(title);
        var art = header && header.style && String(header.style.background || '').indexOf(BannerArt) >= 0;
        var marked = header && header.getAttribute && header.getAttribute('data-proleak-banner') !== null;
        if (!(title.style && title.style.paddingTop === BannerTop) && !art && !marked) { continue; }
        if (!header || !header.style) { continue; }
        header.setAttribute('data-proleak-banner', '');
        header.style.visibility = 'hidden';
      }
    }

    function restoreBanner() {
      var headers = doc.querySelectorAll ? doc.querySelectorAll('[data-proleak-banner]') : [];
      for (var i = 0; i < headers.length; i++) {
        headers[i].style.visibility = '';
        headers[i].removeAttribute('data-proleak-banner');
      }
    }

    function rowsByPlayer() {
      var rows = {};
      if (!info) { return rows; }
      (info.westRows || []).concat(info.eastRows || []).forEach(function (r) { rows[r.key] = r; });
      return rows;
    }

    function rankOf(player) {
      for (var i = 0; i < stackrank.length; i++) { if (stackrank[i] && stackrank[i].number === player) { return stackrank[i]; } }
      return null;
    }

    // A player's own colour, as the game gives each player; white for one the page cannot trust.
    function colorOf(player) {
      var data = players[player];
      return data && Color.test(String(data.color || '')) ? String(data.color) : '#ffffff';
    }

    function plain(html) {
      return String(html || '').replace(/<[^>]*>/g, '').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"')
        .replace(/&#39;/g, "'").replace(/&amp;/g, '&').trim();
    }

    // The name alone (the game's carries a flag), as text: a recording can come from anyone.
    function nameOf(player) {
      var data = players[player];
      if (data && data.name) { return String(data.name); }
      var row = rowsByPlayer()[player];
      return row ? plain(row.name) : '';
    }

    function icon(src, className) {
      var img = el('img', className || 'proleak-board-icon');
      img.setAttribute('src', src);
      return img;
    }

    // A cell of the black board, in column `key`, at least as wide as that column has been.
    function cell(row, content, className) {
      var column = Columns[row.children.length] || ['', 0];
      var td = el('td', 'proleak-board-cell proleak-board-in' + (className ? ' ' + className : ''));
      td.style.width = td.style.minWidth = td.style.maxWidth = Math.round(column[1] * (standard ? Larger : 1)) + 'px';
      td.style.textAlign = column[2] || 'center';
      if (content && content.nodeType) { td.appendChild(content); } else { td.textContent = content === undefined || content === null ? '' : String(content); }
      row.appendChild(td);
      return td;
    }

    function open(player) { return advanced || (hovered !== 0 && hovered === player); }

    function baseName(path) { return String(path || '').split('/').pop(); }

    function openers(row) {
      var opening = {};
      (row.opening || []).forEach(function (o) { if (o && o.count > 0) { opening[baseName(o.icon)] = true; } });
      return opening;
    }

    function fighter(r, opening) {
      return icon('hud/img/' + r, 'proleak-board-icon' + (opening[baseName(r)] ? ' proleak-board-opener' : ''));
    }

    // The fighters, the opening ones outlined: the latest ones (those still played), after how
    // many older ones the line leaves out. The mouse on them shows them all over the board.
    function fighters(row) {
      var box = el('span', 'proleak-board-fighters');
      var opening = openers(row);
      var rolls = row.rolls || [];
      rolls.slice(Math.max(0, rolls.length - MostFighters)).forEach(function (r) { box.appendChild(fighter(r, opening)); });
      if (rolls.length > MostFighters) { box.appendChild(el('span', 'proleak-board-more', '+' + (rolls.length - MostFighters))); }
      return box;
    }

    function legion(data) {
      var box = el('span', 'proleak-board-legion');
      if (data.legion && Path.test(String(data.legion))) { box.appendChild(icon('hud/img/' + data.legion)); }
      return box;
    }

    // The fighters of the player whose line's fighters are under the mouse, in a box over the
    // board (nothing below moves): each fighter of their roll with how many stand on their lane,
    // each upgrade on the lane right after the fighter it comes from, with its own icon (as it
    // shows now) and count; a fighter of the roll with none on the lane is faint. Without the
    // lane's counts yet, the roll as the line has it.
    function drawFighters() {
      remove(FightersId);
      var row = fightersOf ? rowsByPlayer()[fightersOf] : null;
      var at = fightersAt;
      if (!watching || !row || !at || (row.rolls || []).length <= MostFighters) { return; }
      var box = el('div', 'proleak-board-all-fighters');
      box.id = FightersId;
      var opening = openers(row);
      (row.rolls || []).forEach(function (r) { box.appendChild(fighter(r, opening)); });
      box.style.left = at.left + 'px';
      box.style.bottom = ((game.height ? game.height() : 0) - at.top + 2) + 'px';
      doc.body.appendChild(box);
    }

    // The player's rank at the game's start (the loading screen's, else the game's scores), as
    // the loading screen's simple icon, its rating shown under the mouse; nothing where the player
    // hides it.
    function rank(player) {
      var entry = rankOf(player);
      var data = players[player] || {};
      var rating = data.rating > 0 ? data.rating : entry ? entry.rating : 0;
      var box = el('span', 'proleak-board-rank');
      if (!(rating > 0)) { return box; }
      var classic = Classic.indexOf(game.queue ? game.queue() : '') >= 0;
      var hidden = data.showRanks === false || (entry && entry.clientOnlyExtras && entry.clientOnlyExtras.showRanks === 'False');
      if (classic && hidden) { return box; }
      // The game says which icon: the page's own when it has the game's picker, else what the game sent.
      var src = (game.simpleRatingImage && game.simpleRatingImage(rating, classic)) || (data.rating > 0 ? data.rankIcon : '');
      if (!src || !Path.test(String(src))) { return box; }
      box.appendChild(icon(src));
      box.appendChild(el('span', 'proleak-board-elo', String(Math.round(rating))));
      return box;
    }

    function power(player) {
      var entry = rankOf(player);
      var box = el('span', 'proleak-board-score');
      if (!entry) { return box; }
      box.appendChild(el('span', '', game.number ? game.number(entry.score) : String(Math.round(entry.score))));
      box.appendChild(el('span', 'proleak-board-ratio', ' (' + entry.leakRatioFirstNumber + '/' + entry.leakRatioSecondNumber + ')'));
      return box;
    }

    function decision(data) {
      var box = el('span', 'proleak-board-send');
      var d = data && Decisions[data.decision];
      if (!d) { return box; }
      box.className += ' proleak-board-' + d[1];
      box.appendChild(icon(d[0]));
      box.appendChild(el('span', '', text('autosend', 'AUTO')));
      return box;
    }

    // Who sends to the player, or whom the player sends to, named in their colour with an arrow.
    function link(player, toward) {
      var box = el('span', 'proleak-board-link proleak-board-link-' + (toward ? 'to' : 'from'));
      box.style.opacity = String(fade);
      linkNames.push(box);
      if (!player) { return box; }
      var color = colorOf(player);
      var name = el('span', 'proleak-board-link-name', nameOf(player));
      name.style.color = color;
      var arrow = el('span', 'proleak-board-arrow', toward ? Arrow + ' ' : ' ' + Arrow);
      arrow.style.color = color;
      if (toward) { box.appendChild(arrow); box.appendChild(name); } else { box.appendChild(name); box.appendChild(arrow); }
      return box;
    }

    function header(table) {
      var tr = el('tr', 'proleak-board-head');
      cell(tr, '');
      cell(tr, '');
      cell(tr, text('fighters', 'Fighters'), 'proleak-board-fighters-head');
      Stats.forEach(function (s) {
        if (typeof s[0] === 'string') {
          cell(tr, icon(s[0]));
          return;
        }
        // One short line each; the game's own words under the mouse.
        cell(tr, s[0][2]).setAttribute('title', text(s[0][0], s[0][1]));
      });
      cell(tr, 'Power').setAttribute('title', text('power_score', 'Power Score'));
      table.appendChild(tr);
      return tr;
    }

    // Outside the board, either side of the line, as tall as it: what the player sends and to whom
    // on the left, who sends to the player and what on the right. They never count in its width.
    function outside(td, side, content) {
      var edge = el('div', 'proleak-board-edge');
      var out = edge.appendChild(el('div', 'proleak-board-outside proleak-board-outside-' + side));
      content.forEach(function (c) { out.appendChild(c); });
      td.appendChild(edge);
      return out;
    }

    function line(table, player, row) {
      var data = players[player] || {};
      var all = open(player);
      var tr = el('tr', 'proleak-board-row' + (all ? ' open' : ''));
      tr.setAttribute('data-proleak-player', String(player));
      var first = cell(tr, legion(data), 'proleak-board-legion-cell');
      // The sends and king upgrades lie on the ground under the lane (Tab), not on the board.
      outside(first, 'left', all ? [link(data.attacker, false)] : []);
      var name = cell(tr, el('span', 'proleak-board-name-text', nameOf(player)), 'proleak-board-name');
      name.children[0].style.color = colorOf(player);
      var ranked = rank(player);
      if (ranked.children.length) { name.appendChild(ranked); }
      var crew = cell(tr, fighters(row), 'proleak-board-fighters-cell');
      crew.setAttribute('data-proleak-fighters', String(player));
      Stats.forEach(function (s) {
        var c = cell(tr, s[1] === 'workers' ? Math.round(row.workers * 10) / 10 : row[s[1]]);
        if (s[1] === 'value') { c.style.color = valueColor(row.value, data.recommended); }
      });
      var last = cell(tr, power(player), 'proleak-board-power-cell');
      var sends = [decision(data)];
      outside(last, 'right', all ? sends.concat([link(data.defender, true)]) : sends);
      table.appendChild(tr);
    }

    // A value as the game colours the recommended value: green near it, yellow a little off, red
    // far off; white without a recommendation.
    function valueColor(value, r) {
      if (!r || !(r.greenMax > 0)) { return '#ffffff'; }
      if (value >= r.greenMin && value <= r.greenMax) { return '#8ff110'; }
      if (value >= r.yellowMin && value <= r.yellowMax) { return '#ffff33'; }
      return '#ff3333';
    }

    // One board per pane, across its foot; its columns as wide as they have been this game.
    // The bar between the left panes and the right ones, from the foot of the top of the page
    // down, first on the page so all else covers it; none in the standard view, or without panes
    // either side of the middle.
    function draw() {
      drawFighters();
      remove(BoardsId);
      linkNames = [];
      if (!watching || !panes.length || !info) { return; }
      var rows = rowsByPlayer();
      var holder = el('div', 'proleak-overview-boards');
      holder.id = BoardsId;
      doc.body.appendChild(holder);
      var width = Columns.reduce(function (sum, c) { return sum + Math.round(c[1] * (standard ? Larger : 1)); }, 0);
      panes.forEach(function (pane) {
        var players = (pane.players || []).filter(function (p) { return rows[p]; });
        if (!players.length) { return; }
        var a = pane.area;
        var board = el('div', 'proleak-board' + (standard ? ' proleak-board-standard' : ''));
        board.style.left = (a[0] * 100) + 'vw';
        var right = a[0] + a[2] >= 0.999 ? MenuRoom : 0;
        board.style.width = 'calc(' + (a[2] * 100) + 'vw - ' + right + 'px)';
        board.style.bottom = ((1 - a[1] - a[3]) * 100) + 'vh';
        var table = el('table', 'proleak-board-table');
        table.style.width = width + 'px';
        header(table);
        players.forEach(function (p) { line(table, p, rows[p]); });
        board.appendChild(table);
        holder.appendChild(board);
      });
    }

    // The player whose name is under the mouse: a line of a board.
    function playerAt(target) {
      for (var node = target; node && node !== doc.body; node = node.parentNode) {
        if (node.getAttribute && node.getAttribute('data-proleak-player') !== null) { return parseInt(node.getAttribute('data-proleak-player'), 10); }
      }
      return 0;
    }

    // The waves the player cleared (0) or leaked (the percent), from the game's leaks table.
    function results(player) {
      var out = {};
      if (!leaks || !leaks.players || !leaks.rows) { return out; }
      var column = leaks.players.map(function (p) { return p.key; }).indexOf(player);
      if (column < 0) { return out; }
      leaks.rows.forEach(function (w) {
        var p = (w.percents || [])[column];
        if (p >= 0) { out[w.key] = p; }
      });
      return out;
    }

    function focus() {
      if (!game.focus) { return; }
      if (hovered) { game.focus(hovered, results(hovered), (players[hovered] || {}).received || {}); } else { game.focus(0, {}, {}); }
    }

    // auto: every lane shows through autotab (the game then marks a player under the mouse as for
    // a lone player); fadeTo: 'in' or 'out' while autotab fades the lanes, nothing for what shows at once.
    function ask(fadeTo) {
      var m = { op: 'overview.hover', id: 'core/overview', player: hovered, all: advanced };
      if (advanced && auto) { m.auto = true; }
      if (fadeTo) { m.fade = fadeTo; }
      send(m);
    }

    function now() { return game.now ? game.now() : Date.now(); }

    function later(fn, ms) { (game.later || setTimeout)(fn, ms); }

    // What autotab fades: the names either side of each line, and through the game, the waves Tab adds.
    function applyFade() {
      linkNames.forEach(function (n) { n.style.opacity = String(fade); });
      if (game.fade) { game.fade(fade); }
    }

    // Fades the lanes from their opacity now to `to` over FadeMs; done() runs once there.
    function fadeTo(to, done) {
      var run = ++fading;
      var from = fade;
      var start = now();
      function step() {
        if (run !== fading) { return; }
        var t = Math.min(1, (now() - start) / FadeMs);
        fade = from + (to - from) * t;
        applyFade();
        if (t < 1) { later(step, FadeStep); } else if (done) { done(); }
      }
      step();
    }

    // Every lane shows, or goes, as Tab and autotab now ask.
    function sync() {
      var forced = shown && autotabOn && build;
      var on = autotabOn ? forced || held : toggled;
      var byAutotab = forced !== auto && !held;
      auto = forced;
      if (on === advanced) {
        if (on) { ask(); }
        return;
      }
      if (on) {
        fading++;
        fade = byAutotab ? 0 : 1;
        advanced = true;
        ask(byAutotab ? 'in' : '');
        draw();
        if (game.advanced) { game.advanced(true); }
        if (byAutotab) { fadeTo(1); } else { applyFade(); }
        return;
      }
      if (byAutotab && watching) {
        // The lanes stay while they fade out, then go.
        auto = true;
        ask('out');
        auto = false;
        fadeTo(0, function () {
          if (!(autotabOn ? (shown && autotabOn && build) || held : toggled)) { setAdvanced(false); }
        });
        return;
      }
      fading++;
      fade = 1;
      setAdvanced(false);
    }

    // The line whose fighters are under the mouse, and where that cell stands.
    function fightersUnder(target) {
      for (var node = target; node && node !== doc.body; node = node.parentNode) {
        if (node.getAttribute && node.getAttribute('data-proleak-fighters') !== null) {
          return { player: parseInt(node.getAttribute('data-proleak-fighters'), 10), at: node.getBoundingClientRect ? node.getBoundingClientRect() : null };
        }
      }
      return { player: 0, at: null };
    }

    function over(e) {
      if (!watching) { return; }
      var crew = fightersUnder(e && e.target);
      if (crew.player !== fightersOf) {
        fightersOf = crew.player;
        fightersAt = crew.at;
        drawFighters();
      }
      var player = playerAt(e && e.target) || 0;
      if (player === hovered) { return; }
      hovered = player;
      ask();
      draw();
      focus();
    }

    function setAdvanced(on) {
      if (advanced === on) { return; }
      advanced = on;
      fade = 1;
      if (watching) { ask(); }
      draw();
      applyFade();
      if (game.advanced) { game.advanced(on); }
    }

    if (engine && engine.on) {
      engine.on('refreshSpectatorScoreboard', function (i) { info = i; draw(); });
      engine.on('refreshSpectatorLeaks', function (l) { leaks = l; if (hovered) { focus(); } });
      engine.on('refreshPlayerStackrank', function (r) { stackrank = r || []; draw(); });
    }
    // A left click on a line: the camera goes to that player's lane; on a strip beside a line, the
    // mouse goes to the line of the player its sends go to or come from.
    function press(e) {
      if (!watching || !e || (e.button !== undefined && e.button !== 0)) { return; }
      var player = playerAt(e.target);
      if (player) { send({ op: 'overview.go', id: 'core/overview', player: player }); }
    }

    if (doc.addEventListener) {
      doc.addEventListener('mouseover', over);
      doc.addEventListener('mousedown', press);
    }

    return {
      // m: { shown, watching }: a game is watched; the overview shows.
      state: function (m) {
        var was = shown;
        watching = !!m.watching;
        shown = watching && !!m.shown;
        bodyClass('proleak-watching', watching);
        bodyClass('proleak-overview', shown);
        if (shown && timer === null) {
          hideBanner();
          timer = (every || setInterval)(hideBanner, LookEvery);
        } else if (!shown && timer !== null) {
          (stop || clearInterval)(timer);
          timer = null;
          if (was) { restoreBanner(); }
        }
        autotabOn = !!m.autotab;
        build = !!m.build;
        if (!watching) {
          hovered = 0;
          fightersOf = 0;
          players = {};
          held = false;
          toggled = false;
          auto = false;
          fading++;
          setAdvanced(false);
          focus();
        } else {
          sync();
        }
        draw();
      },
      layout: function (m) {
        panes = m.panes || [];
        standard = !!m.standard;
        draw();
      },
      players: function (m) {
        players = {};
        (m.players || []).forEach(function (p) { players[p.player] = p; });
        draw();
      },
      // Tab pressed ('tab') or let go ('tab-up'): with autotab on, every lane shows while it is held;
      // with it off, each press shows them or hides them. Q ('q') puts the leak totals in place of
      // the resources, and back.
      key: function (m) {
        if (!watching) { return; }
        if (m.key === 'tab') {
          held = autotabOn;
          if (!autotabOn) { toggled = !toggled; }
        } else if (m.key === 'tab-up') {
          held = false;
        } else {
          return;
        }
        sync();
      },
      advanced: function () { return advanced; },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakOverview; }
