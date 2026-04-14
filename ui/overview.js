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
  var MostFighters = 8;
  var LeakWaves = 6;
  // The bottom right menu buttons stay clear of the right boards.
  var MenuRoom = 48;
  // The send decisions as the game names and colours them: save, send for income, send for power.
  var Decisions = { 1: ['SAVE', 'save'], 2: ['AUTO', 'income'], 3: ['AUTO', 'power'] };
  var BoardsId = 'proleak-overview-boards';
  var HoverId = 'proleak-overview-hover';

  function create(doc, send, engine, every, stop) {
    var shown = false;
    var timer = null;
    var panes = [];
    var info = null;
    var leaks = null;
    var stackrank = [];
    var view = 0;
    var hovered = 0;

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

    function bodyClass(on) {
      var body = doc.body;
      var others = (body.className || '').split(' ').filter(function (c) { return c && c !== 'proleak-overview'; });
      body.className = (on ? others.concat(['proleak-overview']) : others).join(' ');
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

    function icon(src, className) {
      var img = el('img', className || 'proleak-board-icon');
      img.setAttribute('src', src);
      return img;
    }

    function cell(row, content) {
      var td = el('td', 'proleak-board-cell');
      if (content && content.nodeType) { td.appendChild(content); } else { td.textContent = content === undefined || content === null ? '' : String(content); }
      row.appendChild(td);
      return td;
    }

    function header(table) {
      var tr = el('tr', 'proleak-board-head');
      cell(tr, '');
      if (view === 0) {
        cell(tr, 'Fighters');
        ['Gold', 'Mythium', 'Worker', 'Income', 'Value32'].forEach(function (n) { cell(tr, icon('hud/img/icons/' + n + '.png')); });
      } else if (view === 1) {
        ['Net worth', 'Lost', 'Gained', 'Leaked', 'Caught', 'Mythium'].forEach(function (t) { cell(tr, t); });
      } else {
        lastWaves().forEach(function (w) { cell(tr, String(w.key)); });
      }
      table.appendChild(tr);
    }

    // A player's own colour, as the game gives each player; white for one the page cannot trust.
    function lastWaves() {
      if (!leaks || !leaks.rows) { return []; }
      var answered = leaks.rows.filter(function (w) { return (w.percents || []).some(function (p) { return p >= 0; }); });
      return answered.slice(Math.max(0, answered.length - LeakWaves));
    }

    function plain(html) {
      return String(html || '').replace(/<[^>]*>/g, '').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"')
        .replace(/&#39;/g, "'").replace(/&amp;/g, '&');
    }

    function fighters(row) {
      var box = el('span', 'proleak-board-fighters');
      var rolls = row.rolls || [];
      rolls.slice(0, MostFighters).forEach(function (r) { box.appendChild(icon('hud/img/' + r)); });
      if (rolls.length > MostFighters) { box.appendChild(el('span', 'proleak-board-more', '+' + (rolls.length - MostFighters))); }
      return box;
    }

    function line(table, player, row, pane) {
      var tr = el('tr', 'proleak-board-row');
      if (!pane.king) { tr.setAttribute('data-proleak-player', String(player)); }
      // The name alone (the game's carries a flag), as text: a recording can come from anyone.
      tr.appendChild(el('td', 'proleak-board-cell proleak-board-name', plain(row.name)));
      if (view === 0) {
        cell(tr, fighters(row));
        [row.gold, row.mythium, Math.round(row.workers * 10) / 10, row.income, row.value].forEach(function (v) { cell(tr, v); });
      } else if (view === 1) {
        [row.netWorth, row.lostToLeaks, row.gainedFromLeaks, row.leakValue, row.catchValue, row.totalMythium].forEach(function (v) { cell(tr, v); });
      } else {
        var column = leaks && leaks.players ? leaks.players.map(function (p) { return p.key; }).indexOf(player) : -1;
        lastWaves().forEach(function (w) {
          var p = column >= 0 ? (w.percents || [])[column] : -1;
          cell(tr, p > 0 ? p + '%' : p === 0 ? '\u2713' : '');
        });
      }
      table.appendChild(tr);
    }

    function draw() {
      remove(BoardsId);
      if (!shown || !panes.length || !info) { return; }
      var rows = rowsByPlayer();
      var boards = el('div', 'proleak-overview-boards');
      boards.id = BoardsId;
      panes.forEach(function (pane) {
        var players = (pane.players || []).filter(function (p) { return rows[p]; });
        if (!players.length) { return; }
        var a = pane.area;
        var board = el('div', 'proleak-board');
        board.style.left = (a[0] * 100) + 'vw';
        board.style.bottom = ((1 - a[1] - a[3]) * 100) + 'vh';
        var right = a[0] + a[2] >= 0.999 ? MenuRoom : 0;
        board.style.width = 'calc(' + (a[2] * 100) + 'vw - ' + right + 'px)';
        board.addEventListener('mousedown', function (e) {
          if (e && e.stopPropagation) { e.stopPropagation(); }
          cycle();
        });
        var table = el('table', 'proleak-board-table');
        header(table);
        players.forEach(function (p) { line(table, p, rows[p], pane); });
        board.appendChild(table);
        boards.appendChild(board);
      });
      doc.body.appendChild(boards);
    }

    function cycle() {
      view = (view + 1) % 3;
      draw();
    }

    // The player whose name is under the mouse: a line of a board.
    function playerAt(target) {
      for (var node = target; node && node !== doc.body; node = node.parentNode) {
        if (node.getAttribute && node.getAttribute('data-proleak-player') !== null) { return parseInt(node.getAttribute('data-proleak-player'), 10); }
        if (/(^| )player-row( |$)/.test(node.className || '') && node.parentNode && within(node, 'StackrankApp')) {
          var siblings = Array.prototype.filter.call(node.parentNode.children, function (c) { return /(^| )player-row( |$)/.test(c.className || ''); });
          var entry = stackrank[siblings.indexOf(node)];
          return entry ? entry.number : 0;
        }
      }
      return 0;
    }

    function within(node, id) {
      for (var n = node; n; n = n.parentNode) { if (n.id === id) { return true; } }
      return false;
    }

    function over(e) {
      if (!shown) { return; }
      var player = playerAt(e && e.target) || 0;
      if (player === hovered) { return; }
      hovered = player;
      send({ op: 'overview.hover', id: 'core/overview', player: player });
    }

    function drawHover(m) {
      remove(HoverId);
      if (!shown || !m.player) { return; }
      var layer = el('div', 'proleak-overview-hover');
      layer.id = HoverId;
      (m.cells || []).forEach(function (c) {
        var img = icon('hud/img/' + c.image, 'proleak-hover-fighter');
        img.style.left = (c.x * 100) + 'vw';
        img.style.top = (c.y * 100) + 'vh';
        img.style.width = img.style.height = Math.max(12, Math.round(c.size)) + 'px';
        layer.appendChild(img);
      });
      if (m.label) {
        var label = el('div', 'proleak-hover-label');
        label.style.left = (m.label.x * 100) + 'vw';
        label.style.top = (m.label.y * 100) + 'vh';
        var decision = Decisions[m.decision];
        if (decision) { label.appendChild(el('span', 'proleak-hover-decision proleak-hover-' + decision[1], decision[0])); }
        (m.mercenaries || []).forEach(function (merc) {
          var box = el('span', 'proleak-hover-merc' + (merc.queued ? ' queued' : ''));
          box.appendChild(icon('hud/img/' + merc.image));
          box.appendChild(el('span', 'proleak-hover-amount', String(merc.amount)));
          label.appendChild(box);
        });
        layer.appendChild(label);
      }
      doc.body.appendChild(layer);
    }

    if (engine && engine.on) {
      engine.on('refreshSpectatorScoreboard', function (i) { info = i; draw(); });
      engine.on('refreshSpectatorLeaks', function (l) { leaks = l; if (view === 2) { draw(); } });
      engine.on('refreshPlayerStackrank', function (r) { stackrank = r || []; });
      engine.on('toggleSpectatorScoreboardView', function () { if (shown) { cycle(); } });
    }
    if (doc.addEventListener) { doc.addEventListener('mouseover', over); }

    return {
      set: function (on) {
        shown = on;
        bodyClass(on);
        if (on && timer === null) {
          hideBanner();
          timer = (every || setInterval)(hideBanner, LookEvery);
        } else if (!on && timer !== null) {
          (stop || clearInterval)(timer);
          timer = null;
          restoreBanner();
        }
        if (!on) {
          hovered = 0;
          remove(HoverId);
        }
        draw();
      },
      layout: function (m) {
        panes = m.panes || [];
        draw();
      },
      hover: drawHover,
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakOverview; }
