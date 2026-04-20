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
    [['net_worth', 'Net Worth'], 'netWorth'], [['lost_to_leaks', 'Lost To Leaks'], 'lostToLeaks'],
    [['gained_from_leaks', 'Gained from Leaks'], 'gainedFromLeaks'], [['leak_value', 'Leak Value'], 'leakValue'],
    [['catch_value', 'Catch Value'], 'catchValue'], [['total_mythium', 'Total Mythium'], 'totalMythium'],
  ];
  var Arrow = '\u2192';
  var Color = /^(#[0-9a-fA-F]{3,8}|rgba?\([0-9., ]+\))$/;
  var BoardsId = 'proleak-overview-boards';
  var HoverId = 'proleak-overview-hover';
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
    var info = null;
    var leaks = null;
    var stackrank = [];
    var players = {};
    var lanes = [];
    var hovered = 0;
    var fightersOf = 0;
    var fightersAt = null;
    var advanced = false;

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

    // The game draws its banner again whenever the popup redraws: it is hidden each time. The
    // banner is the popup's header, its emblem the header's background: the whole header hides.
    function hideBanner() {
      var titles = doc.querySelectorAll ? doc.querySelectorAll('div.victory, div.defeat') : [];
      for (var i = 0; i < titles.length; i++) {
        var title = titles[i];
        var header = title.parentNode;
        var art = header && header.style && String(header.style.background || '').indexOf(BannerArt) >= 0;
        var marked = header && header.getAttribute && header.getAttribute('data-proleak-banner') !== null;
        if (!(title.style && title.style.paddingTop === BannerTop) && !art && !marked) { continue; }
        if (header && header.style && !marked) {
          header.setAttribute('data-proleak-banner', header.style.background || '');
        }
        title.style.visibility = 'hidden';
        if (header && header.style) { header.style.background = 'none'; }
      }
    }

    function restoreBanner() {
      var headers = doc.querySelectorAll ? doc.querySelectorAll('[data-proleak-banner]') : [];
      for (var i = 0; i < headers.length; i++) {
        headers[i].style.background = headers[i].getAttribute('data-proleak-banner');
        headers[i].removeAttribute('data-proleak-banner');
        for (var c = 0; c < headers[i].children.length; c++) { headers[i].children[c].style.visibility = ''; }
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
      var td = el('td', 'proleak-board-cell' + (/proleak-board-out/.test(className || '') ? '' : ' proleak-board-in') + (className ? ' ' + className : ''));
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
      if (rolls.length > MostFighters) { box.appendChild(el('span', 'proleak-board-more', '+' + (rolls.length - MostFighters))); }
      rolls.slice(Math.max(0, rolls.length - MostFighters)).forEach(function (r) { box.appendChild(fighter(r, opening)); });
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

    // Icons with how many of each, those still queued faded, as the game's teammates block shows them.
    function icons(list, className) {
      var box = el('span', className);
      (list || []).forEach(function (m) {
        var one = el('span', 'proleak-board-count' + (m.queued ? ' queued' : ''));
        one.appendChild(icon('hud/img/' + m.image));
        if (m.amount > 1) { one.appendChild(el('span', 'proleak-board-amount', String(m.amount))); }
        box.appendChild(one);
      });
      return box;
    }

    // The player's rank at the game's start (the loading screen's, else the game's scores), as
    // the loading screen's simple icon, its rating shown under the mouse; nothing where the player
    // hides it.
    function rank(player) {
      var entry = rankOf(player);
      var box = el('span', 'proleak-board-rank');
      if (!entry || !(entry.rating > 0) || !game.ratingImage) { return box; }
      var classic = Classic.indexOf(game.queue ? game.queue() : '') >= 0;
      if (classic && entry.clientOnlyExtras && entry.clientOnlyExtras.showRanks === 'False') { return box; }
      var src = game.ratingImage(entry.rating, classic);
      if (!src) { return box; }
      box.appendChild(icon(src));
      box.appendChild(el('span', 'proleak-board-elo', String(Math.round(entry.rating))));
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
      cell(tr, '', 'proleak-board-out proleak-board-out-left');
      cell(tr, '');
      cell(tr, '');
      cell(tr, text('fighters', 'Fighters'), 'proleak-board-fighters-head');
      Stats.forEach(function (s) { cell(tr, typeof s[0] === 'string' ? icon(s[0]) : text(s[0][0], s[0][1])); });
      cell(tr, text('power_score', 'Power Score'));
      cell(tr, '');
      cell(tr, '', 'proleak-board-out proleak-board-out-right');
      table.appendChild(tr);
      return tr;
    }

    function line(table, player, row) {
      var data = players[player] || {};
      var all = open(player);
      var tr = el('tr', 'proleak-board-row' + (all ? ' open' : ''));
      tr.setAttribute('data-proleak-player', String(player));
      var first = cell(tr, '', 'proleak-board-out proleak-board-out-left');
      var inner = el('div', 'proleak-board-edge');
      if (all) { inner.appendChild(link(data.attacker, false)); }
      inner.appendChild(icons(data.king, 'proleak-board-icons'));
      first.appendChild(inner);
      cell(tr, rank(player), 'proleak-board-rank-cell');
      var name = cell(tr, nameOf(player), 'proleak-board-name');
      name.style.color = colorOf(player);
      var crew = cell(tr, fighters(row), 'proleak-board-fighters-cell');
      crew.setAttribute('data-proleak-fighters', String(player));
      Stats.forEach(function (s) {
        var c = cell(tr, s[1] === 'workers' ? Math.round(row.workers * 10) / 10 : row[s[1]]);
        if (s[1] === 'value') { c.style.color = valueColor(row.value, data.recommended); }
      });
      cell(tr, power(player));
      cell(tr, decision(data));
      var last = cell(tr, '', 'proleak-board-out proleak-board-out-right');
      var edge = el('div', 'proleak-board-edge');
      edge.appendChild(icons(data.mercenaries, 'proleak-board-icons'));
      if (all) { edge.appendChild(link(data.defender, true)); }
      last.appendChild(edge);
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

    // The boards: one per pane, or one per column of two stacked panes (in their seam).
    function groups() {
      var used = [];
      var out = [];
      panes.forEach(function (pane, i) {
        if (used[i]) { return; }
        var a = pane.area;
        var below = -1;
        panes.forEach(function (other, j) {
          var b = other.area;
          if (j === i || used[j] || below >= 0) { return; }
          if (Math.abs(b[0] - a[0]) < 0.001 && Math.abs(b[2] - a[2]) < 0.001 && Math.abs(b[1] - (a[1] + a[3])) < 0.001) { below = j; }
        });
        used[i] = true;
        if (below >= 0) {
          used[below] = true;
          out.push({ left: a[0], width: a[2], seam: a[1] + a[3], top: pane.players || [], bottom: panes[below].players || [] });
        } else {
          out.push({ left: a[0], width: a[2], foot: a[1] + a[3], top: pane.players || [], bottom: null });
        }
      });
      return out;
    }

    // A board's place: across the bottom of its pane, or with its titles on the seam.
    function place(board, g, head) {
      board.style.left = (g.left * 100) + 'vw';
      var right = g.left + g.width >= 0.999 ? MenuRoom : 0;
      board.style.width = 'calc(' + (g.width * 100) + 'vw - ' + right + 'px)';
      if (g.bottom === null) {
        board.style.bottom = ((1 - g.foot) * 100) + 'vh';
        return;
      }
      var height = game.height ? game.height() : 0;
      var b = board.getBoundingClientRect ? board.getBoundingClientRect() : null;
      var h = head.getBoundingClientRect ? head.getBoundingClientRect() : null;
      var shift = b && h ? (h.top - b.top) + h.height / 2 : 0;
      board.style.top = (g.seam * height - shift) + 'px';
    }

    function draw() {
      drawFighters();
      remove(BoardsId);
      if (!watching || !panes.length || !info) { return; }
      var rows = rowsByPlayer();
      var holder = el('div', 'proleak-overview-boards');
      holder.id = BoardsId;
      doc.body.appendChild(holder);
      groups().forEach(function (g) {
        var top = g.top.filter(function (p) { return rows[p]; });
        var bottom = (g.bottom || []).filter(function (p) { return rows[p]; });
        if (!top.length && !bottom.length) { return; }
        var board = el('div', 'proleak-board' + (g.bottom === null ? '' : ' proleak-board-seam'));
        var table = el('table', 'proleak-board-table');
        var head;
        if (g.bottom === null) {
          head = header(table);
          top.forEach(function (p) { line(table, p, rows[p]); });
        } else {
          top.forEach(function (p) { line(table, p, rows[p]); });
          head = header(table);
          bottom.forEach(function (p) { line(table, p, rows[p]); });
        }
        board.appendChild(table);
        holder.appendChild(board);
        place(board, g, head);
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

    function ask() {
      send({ op: 'overview.hover', id: 'core/overview', player: hovered, all: advanced });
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

    // Under each lane asked for (its fighters are laid on the ground: ground.js), how the player
    // sends and what.
    function drawHover() {
      remove(HoverId);
      if (!watching || !lanes.length) { return; }
      var layer = el('div', 'proleak-overview-hover');
      layer.id = HoverId;
      lanes.forEach(function (lane) {
        (lane.cells || []).forEach(function (c) {
          var img = icon('hud/img/' + c.image, 'proleak-hover-fighter');
          img.style.left = (c.x * 100) + 'vw';
          img.style.top = (c.y * 100) + 'vh';
          img.style.width = (c.w * 100) + 'vw';
          img.style.height = (c.h * 100) + 'vh';
          layer.appendChild(img);
        });
        var data = players[lane.player];
        if (!lane.label || !data) { return; }
        var label = el('div', 'proleak-hover-label');
        label.style.left = (lane.label.x * 100) + 'vw';
        label.style.top = (lane.label.y * 100) + 'vh';
        label.style.fontSize = (lane.label.w * 50) + 'vw';
        label.appendChild(decision(data));
        label.appendChild(icons(data.mercenaries, 'proleak-board-icons'));
        layer.appendChild(label);
      });
      doc.body.appendChild(layer);
    }

    function setAdvanced(on) {
      if (advanced === on) { return; }
      advanced = on;
      if (watching) { ask(); }
      draw();
      if (game.advanced) { game.advanced(on); }
    }

    if (engine && engine.on) {
      engine.on('refreshSpectatorScoreboard', function (i) { info = i; draw(); });
      engine.on('refreshSpectatorLeaks', function (l) { leaks = l; if (hovered) { focus(); } });
      engine.on('refreshPlayerStackrank', function (r) { stackrank = r || []; draw(); });
    }
    if (doc.addEventListener) { doc.addEventListener('mouseover', over); }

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
        if (!watching) {
          hovered = 0;
          fightersOf = 0;
          lanes = [];
          players = {};
          remove(HoverId);
          setAdvanced(false);
          focus();
        }
        draw();
      },
      layout: function (m) {
        panes = m.panes || [];
        draw();
      },
      players: function (m) {
        players = {};
        (m.players || []).forEach(function (p) { players[p.player] = p; });
        draw();
        drawHover();
      },
      hover: function (m) {
        lanes = m.lanes || [];
        drawHover();
      },
      key: function (m) {
        if (watching && m.key === 'tab') { setAdvanced(!advanced); }
      },
      advanced: function () { return advanced; },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakOverview; }
