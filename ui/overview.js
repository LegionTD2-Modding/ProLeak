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
  var Decisions = { 1: ['hud/img/smartping/save.png', 'save'], 2: ['hud/img/ui/accept-check.png', 'income'], 3: ['hud/img/ui/accept-check-red.png', 'power'] };
  // The resources (by their icons), and the leak totals Q shows in their place (one short word
  // each, the game's words under the mouse).
  var Resources = [
    ['hud/img/icons/Gold.png', 'gold'], ['hud/img/icons/Mythium.png', 'mythium'], ['hud/img/icons/Worker.png', 'workers'],
    ['hud/img/icons/Income.png', 'income'], ['hud/img/icons/Value32.png', 'value'],
  ];
  var Totals = [
    [['net_worth', 'Net Worth', 'Worth'], 'netWorth'], [['gained_from_leaks', 'Gained from Leaks', 'Gained'], 'gainedFromLeaks'],
    [['leak_value', 'Leak Value', 'Leak'], 'leakValue'], [['catch_value', 'Catch Value', 'Catch'], 'catchValue'],
    [['total_mythium', 'Total Mythium', 'Total'], 'totalMythium'],
  ];
  var Arrow = '\u2190';
  var Color = /^(#[0-9a-fA-F]{3,8}|rgba?\([0-9., ]+\))$/;
  var Path = /^(?!.*\.\.)[A-Za-z0-9_ .\/-]+$/;
  var BoardsId = 'proleak-overview-boards';
  var FightersId = 'proleak-board-all-fighters';
  var DividerId = 'proleak-overview-divider';
  // What the divider stays under at the top of the page, and how far below a part the next one
  // may start and still hang from it (pixels).
  var HeaderParts = ['#Masthead', '#Masthead *', '#proleak-timeline'];
  var HeaderGap = 16;
  // The mark of a player worth a shutdown bounty, as the game's power scores show it, and the
  // power score's own icon.
  var Fire = 'hud/img/small-icons/fire.png';
  var PowerIcon = 'hud/img/small-icons/powerscore.png';
  // The legion spell column's title, as the game's spectator scoreboard marks it.
  var SpellIcon = 'hud/img/spectator/LegionSpell.png';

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
    // Q: the leak totals in place of the resources.
    var more = false;
    // A replay's widest entry of each column over the whole recording (BoardWidest), and the
    // columns it never fills; null for a game watched live.
    var widest = null;
    var empty = null;
    // Each column's width (pixels) so far this game, by view: it only grows.
    var widths = { standard: {}, overview: {} };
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
    // Whether the top bar shows every wave for Tab (never for autotab alone).
    var wavesOpen = false;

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
    function cell(row, key, content, className) {
      var td = el('td', 'proleak-board-cell proleak-board-in' + (className ? ' ' + className : ''));
      td.setAttribute('data-proleak-column', key);
      var known = widths[standard ? 'standard' : 'overview'][key];
      if (known) { td.style.minWidth = known + 'px'; }
      td.style.textAlign = key === 'name' || key === 'fighters' ? 'left' : 'center';
      if (content && content.nodeType) { td.appendChild(content); } else { td.textContent = content === undefined || content === null ? '' : String(content); }
      row.appendChild(td);
      return td;
    }

    // Each column as wide as its widest cell so far: measured on every board drawn, then given
    // to every cell of that column, so the boards of a game line up and never shrink.
    function fit(holder) {
      var known = widths[standard ? 'standard' : 'overview'];
      var cells = all(holder).filter(function (n) { return n.getAttribute && n.getAttribute('data-proleak-column') !== null; });
      cells.forEach(function (td) {
        var r = td.getBoundingClientRect ? td.getBoundingClientRect() : null;
        var key = td.getAttribute('data-proleak-column');
        if (r && r.width > (known[key] || 0)) { known[key] = Math.ceil(r.width); }
      });
      cells.forEach(function (td) {
        var w = known[td.getAttribute('data-proleak-column')];
        if (w) { td.style.minWidth = w + 'px'; }
      });
    }

    function all(n) {
      var out = [n];
      var kids = n.children || [];
      for (var i = 0; i < kids.length; i++) { out = out.concat(all(kids[i])); }
      return out;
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
      if (!watching || !row || !at) { return; }
      var lane = ((players[fightersOf] || {}).lane || []).filter(function (c) { return c && Path.test(String(c.icon || '')); });
      if (!lane.length && !(row.rolls || []).length) { return; }
      var box = el('div', 'proleak-board-all-fighters');
      box.id = FightersId;
      var opening = openers(row);
      if (lane.length) {
        var group = null;
        lane.forEach(function (c) {
          if (c.first || !group) { group = box.appendChild(el('span', 'proleak-board-lane-group')); }
          var one = group.appendChild(el('span', 'proleak-board-lane' + (c.count > 0 ? '' : ' proleak-board-lane-none')));
          one.appendChild(icon(String(c.icon), 'proleak-board-icon' + (opening[baseName(c.icon)] ? ' proleak-board-opener' : '')));
          one.appendChild(el('span', 'proleak-board-count', String(c.count)));
        });
      } else {
        (row.rolls || []).forEach(function (r) { box.appendChild(fighter(r, opening)); });
      }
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
      box.setAttribute('title', String(Math.round(rating)));
      return box;
    }

    function score(value) { return game.number ? game.number(value) : String(Math.round(value)); }

    // The power score as the game's power scores show it: the score, then the leak ratio in gold.
    function power(player) {
      var entry = rankOf(player);
      var box = el('span', 'proleak-board-score');
      if (!entry) { return box; }
      box.appendChild(el('span', '', score(entry.score)));
      box.appendChild(el('span', 'proleak-board-ratio', ' (' + entry.leakRatioFirstNumber + '/' + entry.leakRatioSecondNumber + ')'));
      return box;
    }

    // The flame the game's power scores show for a player worth a shutdown bounty, or nothing.
    function fire(player) {
      var entry = rankOf(player);
      return entry && entry.shutdownBounty > 0 ? icon(Fire, 'proleak-board-icon proleak-board-fire') : null;
    }

    // How the player sends, as the game's teammates block marks it, the mark alone: the Mythium
    // to save, a green tick for sending for income, a red one for power.
    function decision(data) {
      var box = el('span', 'proleak-board-send');
      var d = data && Decisions[data.decision];
      if (!d) { return box; }
      box.className += ' proleak-board-' + d[1];
      box.appendChild(icon(d[0]));
      return box;
    }

    function spell(row) {
      var box = el('span', 'proleak-board-spell');
      if (row.legionSpell && Path.test(String(row.legionSpell))) { box.appendChild(icon('hud/img/' + row.legionSpell)); }
      return box;
    }

    // A legion spell as the tooltips list it: its icon, then its name, read from the icon's file name.
    function spellLine(path) {
      var line = el('div', 'proleak-board-choice');
      line.appendChild(icon('hud/img/' + path));
      line.appendChild(el('span', '', ' ' + baseName(path).replace(/\.[a-z]+$/i, '').replace(/([a-z])([A-Z])/g, '$1 $2')));
      return line;
    }

    // The workers, and those queued after them, smaller and grey: "3 +2".
    function workers(row, data) {
      var box = el('span', 'proleak-board-workers', String(Math.round(row.workers * 10) / 10));
      if (data.queuedWorkers > 0) { box.appendChild(el('span', 'proleak-board-queued', ' +' + data.queuedWorkers)); }
      return box;
    }

    // Sends or king upgrades: each icon with its count over its bottom right corner; those queued faded.
    function icons(list) {
      return (list || []).filter(function (i) { return i && Path.test(String(i.image || '')) && i.amount > 0; }).map(function (i) {
        var box = el('span', 'proleak-board-sent' + (i.queued ? ' proleak-board-queued' : ''));
        box.appendChild(icon('hud/img/' + i.image));
        box.appendChild(el('span', 'proleak-board-count', String(i.amount)));
        return box;
      });
    }

    // A strip beside the board, drawn as its lines are: sends (and king upgrades), and when
    // `named`, `player`'s name and an arrow pointing left, both in that player's colour: before the
    // icons on the left of the board, after them on its right. A click on it takes the mouse to
    // that player's line. Null with nothing to show.
    function strip(player, bought, left, named) {
      var mark = [];
      if (named && player) {
        var who = el('span', 'proleak-board-strip-name', nameOf(player));
        var arrow = el('span', 'proleak-board-arrow', Arrow);
        who.style.color = arrow.style.color = colorOf(player);
        mark = left ? [who, arrow] : [arrow, who];
      }
      if (!mark.length && !bought.length) { return null; }
      var box = el('span', 'proleak-board-strip');
      if (player) { box.setAttribute('data-proleak-link', String(player)); }
      (left ? mark.concat(bought) : bought.concat(mark)).forEach(function (c) { box.appendChild(c); });
      return box;
    }

    // The legion spells every player chose from (icon paths), as the game's spectator scoreboard
    // shows them over its spell column; each named from its icon.
    function choices() {
      var box = el('div', 'proleak-board-choices');
      ((info && info.legionSpellChoices) || []).filter(function (c) { return Path.test(String(c || '')); }).forEach(function (c) {
        box.appendChild(spellLine(c));
      });
      return box;
    }

    // The spells a player chose, over their legion while the mouse is on it; null before they chose.
    function chosen(row) {
      if (!row.legionSpell || !Path.test(String(row.legionSpell))) { return null; }
      var box = el('div', 'proleak-board-choices');
      box.appendChild(spellLine(row.legionSpell));
      return box;
    }

    function stats() { return more ? Totals : Resources; }

    // The titles: none over the name, the legion and the fighters (their cells stand empty, as if
    // not there); with Q, the legion spell's icon, the spells everyone chose from under the mouse.
    function header(table, rerolls) {
      var tr = el('tr', 'proleak-board-head');
      cell(tr, 'name', '', 'proleak-board-blank');
      cell(tr, 'legion', '', 'proleak-board-blank');
      cell(tr, 'fighters', '', 'proleak-board-blank proleak-board-fighters-head');
      if (more) {
        var spells = cell(tr, 'spell', icon(SpellIcon), 'proleak-board-tip-cell');
        var offered = choices();
        if (offered.children.length) { spells.appendChild(offered); } else { spells.setAttribute('title', text('legion_spell', 'Legion Spell')); }
      }
      stats().forEach(function (s) {
        if (typeof s[0] === 'string') {
          cell(tr, s[1], icon(s[0]));
          return;
        }
        cell(tr, s[1], s[0][2]).setAttribute('title', text(s[0][0], s[0][1]));
      });
      if (rerolls) { cell(tr, 'rerolls', icon('hud/img/icons/Reroll.png')).setAttribute('title', text('rerolls', 'Rerolls')); }
      if (more) { cell(tr, 'power', icon(PowerIcon)).setAttribute('title', text('power_score', 'Power Score')); }
      sizers(tr);
      table.appendChild(tr);
      return tr;
    }

    // The widest entry a column will take, as the line shows it (a replay's, over the whole
    // recording), or null when not known.
    function widestOf(key) {
      if (key === 'fighters') { return null; }
      if (!widest) { return null; }
      var w = widest;
      if (key === 'power') {
        if (!(w.score >= 0)) { return null; }
        // A score of a thousand or more is written shorter than one just under it (1.5k, 999).
        var samples = [score(w.score), score(Math.min(w.score, 999))].sort(function (a, b) { return b.length - a.length; });
        return { text: samples[0] + ' (' + (w.ratioFirst || 0) + '/' + (w.ratioSecond || 0) + ')', icons: 0 };
      }
      if (key === 'rerolls') { return w.rerolls > 0 ? { text: w.rerolls + '/' + w.rerolls, icons: 0 } : null; }
      // The spell column waits empty until the spells are chosen, already wide enough for one, and
      // as wide as the most any player has chosen.
      if (key === 'spell') { return { text: '', icons: 1 }; }
      if (!(w[key] >= 0)) { return null; }
      // The workers then those queued: '12 +3'.
      if (key === 'workers') { return { text: String(Math.round(w[key] * 10) / 10) + ' +9', icons: 0 }; }
      return { text: String(Math.round(w[key])), icons: 0 };
    }

    // Under each title, an unseen line as wide as the column's widest entry: the column takes that
    // width from the start. The fighters always make room for a line's most.
    function sizers(tr) {
      var cells = tr.children;
      for (var i = 0; i < cells.length; i++) {
        var key = cells[i].getAttribute('data-proleak-column');
        var sample = key === 'fighters' ? { text: '+99', icons: MostFighters } : widestOf(key);
        if (!sample) { continue; }
        var sizer = el('span', 'proleak-board-sizer');
        for (var n = 0; n < (key === 'fighters' || key === 'spell' ? sample.icons : 0); n++) { sizer.appendChild(el('span', 'proleak-board-icon proleak-board-room')); }
        sizer.appendChild(el('span', '', sample.text));
        cells[i].appendChild(sizer);
      }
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

    // A line of the board; its sides (sends, and open, whom the player sends to and who sends to
    // them) wait in `sides` until the board's empty columns are gone.
    function line(table, player, row, rerolls, sides) {
      var data = players[player] || {};
      var all = open(player);
      var tr = el('tr', 'proleak-board-row' + (all ? ' open' : ''));
      tr.setAttribute('data-proleak-player', String(player));
      // How the player sends, then the name, the rank and the flame of a shutdown bounty.
      var label = el('span', 'proleak-board-name-text', nameOf(player));
      label.style.color = colorOf(player);
      var name = cell(tr, 'name', decision(data), 'proleak-board-name');
      name.appendChild(label);
      name.appendChild(rank(player));
      var flame = fire(player);
      if (flame) { name.appendChild(flame); }
      var legionCell = cell(tr, 'legion', legion(data), 'proleak-board-legion-cell proleak-board-tip-cell');
      var picked = chosen(row);
      if (picked) { legionCell.appendChild(picked); }
      var crew = cell(tr, 'fighters', fighters(row), 'proleak-board-fighters-cell');
      crew.setAttribute('data-proleak-fighters', String(player));
      if (more) { cell(tr, 'spell', spell(row), 'proleak-board-spell-cell'); }
      stats().forEach(function (s) {
        var c = cell(tr, s[1], s[1] === 'workers' ? workers(row, data) : row[s[1]]);
        if (s[1] === 'value') { c.style.color = valueColor(row.value, data.recommended); }
      });
      if (rerolls) { cell(tr, 'rerolls', row.rerollsRemaining + '/' + row.rerollsMax); }
      if (more) { cell(tr, 'power', power(player), 'proleak-board-power-cell'); }
      // The mouse on it, left: the name of the player it sends to and an arrow, in that player's
      // colour, then what the player sends and the king upgrades they buy; right: what the player
      // sending to them sends, then an arrow and that player's name, in their colour. Open by Tab
      // or autotab alone, what the player sends, on the left.
      var left = [];
      var right = null;
      var mouseOn = hovered !== 0 && hovered === player;
      if (all) {
        var sent = strip(data.defender, icons(data.mercenaries).concat(icons(data.king)), true, mouseOn);
        if (sent) { left.push(sent); }
        var from = mouseOn ? strip(data.attacker, icons((players[data.attacker] || {}).mercenaries), false, true) : null;
        if (from) { right = [from]; }
      }
      sides.push({ row: tr, left: left, right: right });
      table.appendChild(tr);
    }

    // A replay's columns the recording never fills go from every board, their titles too.
    function dropColumns(tables, keys) {
      if (!keys || !keys.length) { return; }
      tables.forEach(function (t) {
        all(t).forEach(function (td) {
          var key = td.getAttribute && td.getAttribute('data-proleak-column');
          if (key !== null && key !== undefined && keys.indexOf(key) >= 0 && td.parentNode) { td.parentNode.removeChild(td); }
        });
      });
    }

    // The sides of each line, against its first and last cells as they stand.
    function placeSides(sides) {
      sides.forEach(function (s) {
        var cells = s.row.children;
        if (!cells.length) { return; }
        if (s.left.length) {
          var first = cells[0];
          first.className += ' proleak-board-end';
          linkNames.push(outside(first, 'left', s.left));
        }
        if (s.right) {
          var last = cells[cells.length - 1];
          last.className += ' proleak-board-end';
          linkNames.push(outside(last, 'right', s.right));
        }
      });
    }

    // A value as the game colours the recommended value: green near it, yellow a little off, red
    // far off; white without a recommendation.
    function valueColor(value, r) {
      if (!r || !(r.greenMax > 0)) { return '#ffffff'; }
      if (value >= r.greenMin && value <= r.greenMax) { return '#8ff110'; }
      if (value >= r.yellowMin && value <= r.yellowMax) { return '#ffff33'; }
      return '#ff3333';
    }

    // Where the top of the page ends, in pixels: the foot of the lowest of the top bar, what hangs
    // from it (the wave's phase pictures, the play button) and the timeline standing there, each
    // part counted when it starts within HeaderGap of the parts above it. Tooltips never count.
    function headerFoot() {
      if (!doc.querySelectorAll) { return 0; }
      var parts = [];
      HeaderParts.forEach(function (selector) {
        var found = doc.querySelectorAll(selector) || [];
        for (var i = 0; i < found.length; i++) {
          var n = found[i];
          if (!n || !n.getBoundingClientRect || /(^| )tooltip( |$)/.test(String(n.className || ''))) { continue; }
          var r = n.getBoundingClientRect();
          if (r && r.height > 0) { parts.push({ top: r.top, foot: r.top + r.height }); }
        }
      });
      parts.sort(function (a, b) { return a.top - b.top; });
      var foot = 0;
      parts.forEach(function (r) { if (r.top <= foot + HeaderGap) { foot = Math.max(foot, r.foot); } });
      return Math.ceil(foot);
    }

    // One board per pane, across its foot; its columns as wide as they have been this game.
    // The bar between the left panes and the right ones, from the foot of the top of the page
    // down, first on the page so all else covers it; none in the standard view, or without panes
    // either side of the middle.
    function divide() {
      remove(DividerId);
      var parted = !standard && panes.some(function (p) { return p.area && Math.abs(p.area[0] - 0.5) < 0.001; });
      if (!watching || !parted) { return; }
      var bar = el('div', 'proleak-overview-divider');
      bar.id = DividerId;
      bar.style.top = headerFoot() + 'px';
      var first = doc.body.children && doc.body.children.length ? doc.body.children[0] : null;
      if (first && doc.body.insertBefore) { doc.body.insertBefore(bar, first); } else { doc.body.appendChild(bar); }
    }

    function draw() {
      drawFighters();
      divide();
      remove(BoardsId);
      linkNames = [];
      if (!watching || !panes.length || !info) { return; }
      var rows = rowsByPlayer();
      // The rerolls show only when every player's are known: a replay knows from its recording.
      var present = [];
      panes.forEach(function (pane) { (pane.players || []).forEach(function (p) { if (rows[p] && present.indexOf(p) < 0) { present.push(p); } }); });
      var rerolls = empty ? empty.indexOf('rerolls') < 0
        : present.length > 0 && present.every(function (p) { return rows[p].rerollsMax > 0; });
      var tables = [];
      var sides = [];
      var holder = el('div', 'proleak-overview-boards');
      holder.id = BoardsId;
      doc.body.appendChild(holder);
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
        header(table, rerolls);
        players.forEach(function (p) { line(table, p, rows[p], rerolls, sides); });
        board.appendChild(table);
        holder.appendChild(board);
        tables.push(table);
      });
      dropColumns(tables, empty);
      placeSides(sides);
      fit(holder);
      linkNames.forEach(function (n) { n.style.opacity = String(fade); });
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

    // The top bar shows every wave while Tab shows every lane, never for autotab alone.
    function tellWaves() {
      var on = advanced && (held || !auto);
      if (on === wavesOpen) { return; }
      wavesOpen = on;
      if (game.advanced) { game.advanced(on); }
    }

    // Every lane shows, or goes, as Tab and autotab now ask.
    function sync() {
      move();
      tellWaves();
    }

    function move() {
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
      tellWaves();
    }

    if (engine && engine.on) {
      engine.on('refreshSpectatorScoreboard', function (i) { info = i; draw(); });
      engine.on('refreshSpectatorLeaks', function (l) { leaks = l; if (hovered) { focus(); } });
      engine.on('refreshPlayerStackrank', function (r) { stackrank = r || []; draw(); });
    }
    // The strip beside a line under the mouse: its player and the strip, or null.
    function linkAt(target) {
      for (var node = target; node && node !== doc.body; node = node.parentNode) {
        if (node.getAttribute && node.getAttribute('data-proleak-link') !== null) {
          return { player: parseInt(node.getAttribute('data-proleak-link'), 10), node: node };
        }
      }
      return null;
    }

    // The mouse goes to the name on `player`'s line, on the board holding `from` if it is there,
    // else on the board that has it; that line shows as under the mouse at once. The game moves
    // the mouse, given where as fractions of the screen from its bottom left.
    function pointAt(player, from) {
      var board = from;
      while (board && board !== doc.body && !/(^| )proleak-board-table( |$)/.test(board.className || '')) { board = board.parentNode; }
      function rowIn(n) {
        return n ? all(n).filter(function (r) { return r.getAttribute && r.getAttribute('data-proleak-player') === String(player); })[0] : null;
      }
      var row = (board && board !== doc.body ? rowIn(board) : null) || rowIn(doc.getElementById(BoardsId));
      var cells = row ? all(row).filter(function (n) { return n.getAttribute && n.getAttribute('data-proleak-column') === 'name'; }) : [];
      var w = game.width ? game.width() : 0;
      var h = game.height ? game.height() : 0;
      if (!cells.length || !cells[0].getBoundingClientRect || !(w > 0) || !(h > 0)) { return; }
      var at = cells[0].getBoundingClientRect();
      send({ op: 'overview.point', id: 'core/overview', x: (at.left + at.width / 2) / w, y: 1 - (at.top + at.height / 2) / h });
      if (hovered !== player) {
        hovered = player;
        ask();
        draw();
        focus();
      }
    }

    // A left click on a line: the camera goes to that player's lane; on a strip beside a line, the
    // mouse goes to the line of the player its sends go to or come from.
    function press(e) {
      // Left only: the game's page names the button by which (1: left), else by button (0).
      if (!watching || !e || (e.which !== undefined ? e.which !== 1 : e.button !== undefined && e.button !== 0)) { return; }
      var link = linkAt(e.target);
      if (link) {
        pointAt(link.player, link.node);
        return;
      }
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
        if (m.key === 'q') {
          more = !more;
          draw();
          return;
        }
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
      // A replay's widest entry of each column over the whole recording and the columns it never
      // fills (null for a game watched live, or while the recording is still being read).
      widest: function (w, never) {
        var next = w && typeof w === 'object' ? w : null;
        var gone = Array.isArray(never) ? never.map(String) : null;
        if (JSON.stringify([next, gone]) === JSON.stringify([widest, empty])) { return; }
        widest = next;
        empty = gone;
        draw();
      },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakOverview; }
