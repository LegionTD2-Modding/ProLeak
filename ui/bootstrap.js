// ProLeak's side of the game page: talks to C#, adds menu entries, shows pages and popups.
(function () {
  'use strict';
  // A card kept until closed: a day, in seconds, well inside the browser's longest timer.
  var CardDay = 86400;
  // The game's own red for a notification that reports an error (its friend request failures).
  var ErrorCard = { backgroundColor: 'rgba(144, 0, 0, 0.75)', border: '1px solid #ffbfbf' };
  var ErrorHeader = { backgroundColor: 'rgba(210, 85, 85, 0.75)', color: 'white' };
  // An update card: a bright green that reads as news rather than a fault, half again as wide
  // as the game's cards and growing to the left, so its text and button fit.
  var UpdateCard = { backgroundColor: 'rgba(22, 110, 56, 0.95)', border: '2px solid #7dffa8',
    boxShadow: '0 0 16px rgba(60, 220, 110, 0.85)', width: '600px', marginLeft: '-200px' };
  var UpdateHeader = { backgroundColor: 'rgba(46, 160, 67, 0.95)', color: 'white', fontSize: '1.3em' };
  // `back`: by page id, the page it was opened from, which Back goes to before the game's menu.
  var P = window.ProLeak = { menus: { main: [], game: [] }, pages: {}, open: null, opening: null, host: null, view: '',
    panels: {}, scripts: {}, back: {} };
  var Host = null;
  // How long the window's size stays put before an open page measures its lists again, in ms.
  var ResizeSettle = 200;
  // The logo shows on the Mods page and while a local game loads.
  var Logo = window.ProLeakLogo ? ProLeakLogo.create(window.document) : null;
  var LogoPage = 'core/mods';
  if (Logo) {
    // The loading screen's stickers are redrawn on these; the bot helmets follow them.
    ['refreshLoadingSticker', 'refreshLoadingStickerProgress'].forEach(function (name) {
      engine.on(name, function () { Logo.stickersChanged(); });
    });
    window.addEventListener('resize', function () { Logo.stickersChanged(); });
  }
  // Runs ProLeak's placements right after the game draws one of its views again.
  var Redraw = window.ProLeakRedraw ? ProLeakRedraw.create(window) : null;
  // The bar shown while a recording plays (in place of the game's sandbox bar).
  var Playbar = null;
  // The game menu in a match, over the match at the opacity the setting gives.
  var GameMenu = window.ProLeakGameMenu ? ProLeakGameMenu.create(window.document, function (m) { send(m); }) : null;
  // A watched game's top bar: every wave, a player's results on them, a click to go there; in debug
  // mode a click asks for the wave, and in another game played it signals the wave to the team.
  var Waves = window.ProLeakWaves ? ProLeakWaves.create(window.document, window.bindings, function (wave) {
    return Playbar ? Playbar.seekWave(wave) : false;
  }, Redraw, function () { return window.globalState ? globalState.waveNumber : 0; }, function (wave) {
    send(wave === 'lock' ? { op: 'waves.cheat', id: 'core/waves', lock: true } : { op: 'waves.cheat', id: 'core/waves', wave: wave });
  }, {
    signal: function (name, wave) { send({ op: 'waves.signal', id: 'core/waves', signal: name, wave: wave }); },
    hover: function (wave) { send({ op: 'waves.hover', id: 'core/waves', wave: wave }); },
    types: window.ProLeakWaveTypes ? ProLeakWaveTypes.create(window.document, Redraw, function () { return window.globalState ? globalState.waveNumber : 0; }) : null,
    votes: window.ProLeakWaveVotes,
    later: function (fn, ms) { window.setTimeout(fn, ms); },
  }) : null;
  // Sudden deaths so far (the game's count), and in a replay how many it has in all.
  var suddenNow = 0;
  var suddenAll = null;
  // Plugins' black boards, placed on the screen or in a pane of the overview.
  var Boards = window.ProLeakBoards ? ProLeakBoards.create(window.document, function () { return [window.innerWidth, window.innerHeight]; }) : null;
  // Plugins' additions to the game's HUD: king bars, top bar buttons, hidden parts, screen buttons.
  var Hud = window.ProLeakHud ? ProLeakHud.create(window.document, window, function (m) { send(m); }, Redraw) : null;
  // Plugins going to a place in the game's menus.
  var Navigate = window.ProLeakNavigate ? ProLeakNavigate.create(window, engine, Redraw) : null;
  // The HUD actions' tooltips, reported to plugins, which may open their extended text.
  var Tooltips = window.ProLeakTooltips ? ProLeakTooltips.create(engine, Redraw, function (m) { send(m); }, window.globalState, window.bindings) : null;
  // The list a right click on the bottom bar's fighters opens in debug mode.
  var BarPicker = window.ProLeakBarPicker ? ProLeakBarPicker.create(window.document, window, engine, function (m) { send(m); }) : null;
  // The players on profiles and loading screens, reported to plugins.
  if (window.ProLeakPlayers && Redraw) {
    ProLeakPlayers.create(Redraw, function () { return window.globalState ? globalState.matchmakerQueue : ''; }, function (m) { send(m); });
  }
  if (Boards) { window.addEventListener('resize', function () { Boards.resized(); }); }
  // The restart button on the card of an installed ProLeak update. The game's card has no
  // buttons, so the click is caught on its way down; the card then closes on the same click.
  window.addEventListener('mousedown', function (ev) {
    var t = ev.target;
    if (ev.button === 0 && t && (' ' + t.className + ' ').indexOf(' proleak-restart ') >= 0) { send({ op: 'core.restart', id: 'core/restart' }); }
  }, true);
  // A watched game's chat switch, over the menu buttons.
  // The game's own in-game chat empties when the switch hides it.
  function clearGameChat() {
    if (window.bindings && bindings.clearChat && window.ChatType && typeof bindings.clearChat[ChatType.ingame] === 'function') {
      bindings.clearChat[ChatType.ingame]();
    }
  }
  var HudChat = window.ProLeakHudChat ? ProLeakHudChat.create(window.document, Redraw, function (m) { send(m); }, clearGameChat) : null;
  // The replay (its game id) whose interface was last set as the replay settings say.
  var startedGame = null;
  // A watched game's HUD: ProLeak's boards in place of the game's scoreboards, a player's lane
  // under the mouse, every lane on Tab.
  var Overview = window.ProLeakOverview ? ProLeakOverview.create(window.document, function (m) { send(m); }, engine, Redraw, {
    text: function (key, fallback) { return typeof window.loc === 'function' ? String(window.loc(key, fallback)) : fallback; },
    // Looked up at each call: the game's scripts may define it after this one runs.
    simpleRatingImage: function (r, classic) {
      return typeof window.getRatingImageSimplified === 'function' ? window.getRatingImageSimplified(r, classic, true) : '';
    },
    queue: function () { return window.globalState ? globalState.matchmakerQueue : ''; },
    number: typeof window.nFormatter === 'function' ? function (n) { return String(window.nFormatter(n, 1)); } : null,
    width: function () { return window.innerWidth; },
    height: function () { return window.innerHeight; },
    focus: function (player, results, received) { if (Waves) { Waves.focus(player, results, received); } },
    fade: function (level) {
      if (Waves && Waves.fade) { Waves.fade(level); }
    },
    advanced: function (on) {
      if (Waves) { Waves.advanced(on); }
    },
  }) : null;
  // Developer mode's camera tool, in the 4v4 overview.
  var Cameras = window.ProLeakCameras ? ProLeakCameras.create(window.document, function (m) { send(m); }) : null;
  // Donors' name cards on loading screens.
  var Stickers = window.ProLeakStickers ? ProLeakStickers.create(window.document, Redraw) : null;
  if (Stickers) {
    ['refreshLoadingSticker', 'refreshLoadingStickerProgress'].forEach(function (name) {
      engine.on(name, function () { setTimeout(Stickers.changed, 0); });
    });
  }
  // ProLeak's loading popup: at the game's start, and while plugins' registered assets load.
  var Loading = null;
  // The Watch buttons on the match history's recorded games.
  var History = window.ProLeakHistory ? ProLeakHistory.create(window.document, function (m) { send(m); }, function () {
    return window.document.querySelectorAll('.match-history-container > li.match-history-row');
  }) : null;

  var call = engine.call;
  // The ProLeak lobby in the game's party bar, and official play locked while others are in it.
  var Party = window.ProLeakParty ? ProLeakParty.create(window, engine, function (m) { send(m); }) : null;
  var LobbyGame = window.ProLeakLobbyGame ? ProLeakLobbyGame.create(window, engine) : null;
  // The views whose menus hold official play, drawn again when the lock changes.
  var LockedViews = { play: true, training: true, bots: true, campaign: true };

  // A replay plays: the HUD leaves out what only a player needs (proleak.css).
  function replayClass(on) {
    var body = window.document && window.document.body;
    if (!body) { return; }
    var others = (body.className || '').split(' ').filter(function (c) { return c && c !== 'proleak-replay'; });
    body.className = (on ? others.concat(['proleak-replay']) : others).join(' ');
  }

  function send(msg) {
    try { call.call(engine, 'ProLeakCall', JSON.stringify(msg)); } catch (e) { /* binding not ready */ }
  }

  function registry() {
    return {
      StandardMenuButton: window.StandardMenuButton,
      EmphasizedMenuButton: window.EmphasizedMenuButton,
      TextMenuButton: window.TextMenuButton,
    };
  }

  function gameItem(menu, it) {
    return {
      after: it.after, before: it.before,
      item: {
        key: 'proleak-' + it.id, menuId: 'proleak-' + it.id, name: 'proleak:' + it.id,
        displayName: it.label, huge: !!it.huge, disabled: false, videobg: false,
        smallText: it.badge ? React.createElement('span', { className: 'smallText label' }, it.badge) : undefined,
        behavior: function () { send({ op: 'menu.click', id: it.id }); },
      },
    };
  }

  // The game assigns its menu functions again whenever it reloads its config (forceReloadView),
  // so wrap every function assigned to the name, not only the first one.
  function wrap(fnName, menu) {
    function withItems(original) {
      return function () {
        var items = original.apply(this, arguments);
        try { return ProLeakMenu.splice(items, P.menus[menu].map(function (it) { return gameItem(menu, it); })); }
        catch (e) { return items; }
      };
    }
    var current = window[fnName];
    var wrapped = typeof current === 'function' ? withItems(current) : current;
    try {
      Object.defineProperty(window, fnName, {
        configurable: true,
        get: function () { return wrapped; },
        set: function (fn) { wrapped = typeof fn === 'function' ? withItems(fn) : fn; },
      });
    } catch (e) {
      window[fnName] = wrapped;
    }
  }

  // The game modes' cards follow the game's own on its Solo & Co-op screen (the training view).
  P.modeCards = [];

  // The ProLeak Local card opens its setup window, and Play there starts the game with the choice.
  var Setup = null;
  function setupWindow(c) {
    if (typeof window.showFullScreenPopup !== 'function') { return; }
    if (!Setup) {
      var close = function () { engine.trigger('hideFullScreenPopup'); };
      Setup = ProLeakCards.setupClass(React, function () {
        return { EmphasizedMenuButton: window.EmphasizedMenuButton, StandardMenuButton: window.StandardMenuButton };
      }, function (choice, mode) {
        close();
        send({ op: 'modes.play', id: 'core/modes', mode: mode, setup: choice });
      }, close);
    }
    window.showFullScreenPopup(React.createElement(Setup, { setup: c.setup, mode: c.id, key: JSON.stringify(c.setup) }), false);
  }

  // A mode with options opens its options window, and Play there starts the mode with the values.
  var Options = null;
  function optionsWindow(c) {
    if (typeof window.showFullScreenPopup !== 'function') { return; }
    if (!Options) {
      var close = function () { engine.trigger('hideFullScreenPopup'); };
      Options = ProLeakCards.optionsClass(React, function () {
        return { EmphasizedMenuButton: window.EmphasizedMenuButton, StandardMenuButton: window.StandardMenuButton };
      }, function (values, mode) {
        close();
        send({ op: 'modes.play', id: 'core/modes', mode: mode, options: values });
      }, close);
    }
    window.showFullScreenPopup(React.createElement(Options, { title: c.title, rows: c.options, mode: c.id, key: c.id + JSON.stringify(c.options) }), false);
  }

  function cardItems() {
    if (!window.ProLeakCards) { return []; }
    return ProLeakCards.items(P.modeCards, function (c) {
      if (c.setup) { setupWindow(c); } else if (c.options) { optionsWindow(c); } else { send({ op: 'modes.play', id: 'core/modes', mode: c.id }); }
    }, function (c) {
      if (typeof window.showFullScreenPopup === 'function') { window.showFullScreenPopup(ProLeakCards.infoPopup(React, c), true); }
    }, function (c) {
      send({ op: 'modes.ask_install', id: 'core/modes', mode: c.id });
    });
  }

  function wrapCards(fnName) {
    function withCards(original) {
      return function () {
        var items = original.apply(this, arguments);
        try { return (Party ? Party.lock(items || []) : items || []).concat(cardItems()); } catch (e) { return items; }
      };
    }
    var current = window[fnName];
    var wrapped = typeof current === 'function' ? withCards(current) : current;
    try {
      Object.defineProperty(window, fnName, {
        configurable: true,
        get: function () { return wrapped; },
        set: function (fn) { wrapped = typeof fn === 'function' ? withCards(fn) : fn; },
      });
    } catch (e) {
      window[fnName] = wrapped;
    }
  }

  // A menu of official play: its items disabled while the lobby locks it.
  function wrapLocked(fnName) {
    function locked(original) {
      return function () {
        var items = original.apply(this, arguments);
        try { return Party ? Party.lock(items) : items; } catch (e) { return items; }
      };
    }
    var current = window[fnName];
    var wrapped = typeof current === 'function' ? locked(current) : current;
    try {
      Object.defineProperty(window, fnName, {
        configurable: true,
        get: function () { return wrapped; },
        set: function (fn) { wrapped = typeof fn === 'function' ? locked(fn) : fn; },
      });
    } catch (e) {
      window[fnName] = wrapped;
    }
  }

  // Menu changes arrive in batches (a plugin adding several items in one frame); reload the
  // shown menu once for the whole batch.
  var menuReload = null;

  function refreshMenu(menu) {
    if (menuReload !== null) { return; }
    menuReload = setTimeout(function () {
      menuReload = null;
      if ((P.view === 'launcher') || (P.view === 'gamemenu')) { engine.trigger('loadView', P.view); }
    }, 0);
  }

  // Pages live in the game's own tabbed frame: the credits view, whose Back returns to the menu
  // it was opened from. Opening a page swaps the credits tabs for the page during that load.
  function hostClass() {
    if (!Host) {
      Host = React.createClass({
        componentDidMount: function () { P.host = this; },
        componentWillUnmount: function () { if (P.host === this) { P.host = null; } },
        render: function () {
          var pg = P.pages[this.props.id];
          if (!pg) { return null; }
          pg.redraw = draw;
          return ProLeakRender.page(pg, send, React, registry());
        },
      });
    }
    return Host;
  }

  function draw() {
    if (P.open && P.host) { P.host.forceUpdate(); }
  }

  // A change of the window's size (the game's resolution) changes how many rows of a paged list
  // fit: a closed page forgets what it measured and measures again when it opens, and the open one
  // measures again once the size has settled.
  var refitDue = null;
  window.addEventListener('resize', function () {
    for (var id in P.pages) {
      if (Object.prototype.hasOwnProperty.call(P.pages, id) && id !== P.open) {
        P.pages[id].fits = {};
        P.pages[id].tallest = {};
        P.pages[id].fitAt = {};
      }
    }
    if (refitDue) { clearTimeout(refitDue); }
    refitDue = setTimeout(function () {
      refitDue = null;
      var pg = P.open ? P.pages[P.open] : null;
      if (pg && pg.refit) { pg.refit(); }
    }, ResizeSettle);
  });

  // A page opened from another page (a plugin's settings from the Mods page) goes back to it.
  function open(id, returning) {
    var pg = P.pages[id];
    if (!pg) { return; }
    if (!returning && P.open && P.open !== id && P.view === 'credits') {
      P.back[id] = P.open;
      wrapBack();
    }
    var credits = window.creditsMenu;
    window.creditsMenu = [{ key: 'proleak-page', menuId: 1, name: 'proleak', displayName: pg.title,
      content: React.createElement(hostClass(), { id: id }), narrow: true }];
    P.opening = id;
    try {
      engine.trigger('loadView', 'credits');
    } finally {
      window.creditsMenu = credits;
      P.opening = null;
    }
  }

  // The game's Back leaves the credits frame for its menu; from a page with a page to go back to,
  // it opens that page instead. Wrapped when first needed, and again when the game assigns its own anew.
  var gameBack = null;
  var ourBack = null;
  function wrapBack() {
    if (!window.bindings || typeof bindings.goBack !== 'function' || bindings.goBack === ourBack) { return; }
    gameBack = bindings.goBack;
    ourBack = bindings.goBack = function () {
      var to = P.view === 'credits' && P.open ? P.back[P.open] : null;
      if (to && P.pages[to]) {
        delete P.back[P.open];
        open(to, true);
        send({ op: 'page.shown', page: to });
        return;
      }
      return gameBack.apply(this, arguments);
    };
  }

  function close() {
    if (!P.open) { return; }
    var id = P.open;
    P.open = null;
    if (Logo && id === LogoPage) { Logo.hide('mods'); }
    send({ op: 'page.closed', page: id });
  }

  function findNode(node, wid) {
    if (!node) { return null; }
    if (node.wid === wid) { return node; }
    var kids = node.children || [];
    for (var i = 0; i < kids.length; i++) {
      var f = findNode(kids[i], wid);
      if (f) { return f; }
    }
    return null;
  }

  function escapeHtml(text) {
    return String(text).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
  }

  // The game's colour markup, |c(rrggbb):text|r, as the game's StyledText turns it into HTML, with
  // line breaks kept and the rest escaped: the game's notifications and feed read HTML.
  function styled(text) {
    return escapeHtml(text == null ? '' : text).replace(/\|c\(([a-zA-Z0-9]{6})\):([\s\S]*?)\|r/g, "<span style='color: #$1'>$2</span>")
      .replace(/\r?\n/g, '<br>');
  }

  var ops = {
    'menu.add': function (m) { P.menus[m.menu].push(m.item); refreshMenu(m.menu); },
    'menu.remove': function (m) {
      P.menus[m.menu] = P.menus[m.menu].filter(function (it) { return it.id !== m.id; });
      refreshMenu(m.menu);
    },
    'page.set': function (m) {
      var old = P.pages[m.id];
      // What the page measured (how many rows fit, the tallest row, the tab's size then) stays with
      // it, as its tabs and scroll.
      P.pages[m.id] = { id: m.id, title: m.title, tree: m.tree, tabs: old ? old.tabs : {}, scroll: old ? old.scroll : {},
        fits: old ? old.fits : {}, tallest: old ? old.tallest : {}, fitAt: old ? old.fitAt : {} };
      if (P.open === m.id) { draw(); }
    },
    // With a tab, the page opens on its first tab bar's tab of that label.
    'page.open': function (m) {
      if (m.tab && P.pages[m.id]) { P.pages[m.id].tabs.tabs0 = m.tab; }
      open(m.id);
    },
    'page.remove': function (m) {
      delete P.pages[m.id];
      if (P.open !== m.id) { return; }
      if (window.bindings && typeof bindings.goBack === 'function') { bindings.goBack(); } else { engine.trigger('loadView', 'launcher'); }
      close();
    },
    'widget.update': function (m) {
      var pg = P.pages[m.page];
      var node = pg && findNode(pg.tree, m.wid);
      if (!node) { return; }
      for (var k in m.props) { if (Object.prototype.hasOwnProperty.call(m.props, k)) { node.props[k] = m.props[k]; } }
      if (P.open === m.page) { draw(); }
    },
    'popup': function (m) {
      var items = (m.buttons || ['OK']).map(function (label, i) {
        return { key: 'proleak-' + i, menuId: 'proleak-' + i, name: 'proleak-' + i, displayName: escapeHtml(label), behavior: function () {
          P.popup = null;
          engine.trigger('hidePopup');
          send({ op: 'popup.result', id: m.id, index: i });
        } };
      });
      P.popup = m.id;
      // The game's popup reads HTML.
      engine.trigger('loadPopupExplicit', styled(m.title), styled(m.text), null, items, false, false, null);
    },
    'popup.remove': function (m) {
      if (P.popup !== m.id) { return; }
      P.popup = null;
      engine.trigger('hidePopup');
    },
    // The launcher shows client notifications; in a match only the game feed is on screen, with
    // the HUD image given beside the text. A card kept until closed stays a day (a click closes it;
    // the game's timer cannot wait much longer), an error card wears the game's own red and an
    // update card a bright green (a ProLeak update's card carries a button that restarts the game).
    'toast': function (m) {
      var header = styled(m.header), text = styled(m.text);
      var seconds = m.until_closed ? CardDay : m.seconds;
      if (window.globalState && globalState.isInGame) {
        if (m.image) { engine.trigger('displayGameTextWithImage', header, text, seconds * 1000, m.image); }
        else { engine.trigger('displayGameText', header, text, seconds * 1000); }
      }
      else if (m.tone === 'error') { engine.trigger('displayClientNotificationWithStyle', header, text, seconds, ErrorCard, ErrorHeader); }
      else if (m.tone === 'update') {
        var content = m.restart ? text + '<div class="proleak-card-actions"><div class="button proleak-small proleak-good proleak-restart">'
          + escapeHtml(m.restart) + '</div></div>' : text;
        engine.trigger('displayClientNotificationWithStyle', header, content, seconds, UpdateCard, UpdateHeader);
      }
      else { engine.trigger('displayClientNotification', header, text, seconds); }
    },
    // The game's own right-click menu, where the click was: x and y are fractions of the screen
    // from its bottom left. Labels are plain text; the game's menu reads HTML.
    'unitmenu.open': function (m) {
      if (typeof window.openContextMenu !== 'function') { return; }
      var actions = (m.items || []).map(function (it) {
        return { menuId: it.id, name: String(it.id), displayName: escapeHtml(it.label),
          behavior: function () { send({ op: 'unitmenu.pick', id: it.id }); } };
      });
      window.openContextMenu('', m.header, function () { return actions; },
        Math.round(m.x * window.innerWidth), Math.round((1 - m.y) * window.innerHeight), false);
    },
    // The cards, sent when the screen opens: shown at once, or the screen drawn again when they changed.
    'modes.cards': function (m) {
      var cards = (m.cards || []).slice();
      var changed = JSON.stringify(cards) !== JSON.stringify(P.modeCards);
      P.modeCards = cards;
      try { if (window.ProLeakCards) { ProLeakCards.applyHues(window.document, cards); } } catch (e) { /* the cards show in the game's colour */ }
      if (changed && P.view === 'training') { engine.trigger('loadView', 'training'); }
    },
    'overview.shown': function (m) {
      if (Overview) { Overview.state(m); }
      if (Cameras) { Cameras.set(m.watching && m.shown ? m.cameras : null); }
      if (Waves) { Waves.watching(!!m.watching); }
      if (HudChat) { HudChat.set(!!m.watching, !!m.shown); }
      if (Boards && !m.watching) { Boards.layout([]); }
    },
    'overview.players': function (m) {
      if (Overview) { Overview.players(m); }
      suddenNow = m.suddenDeath > 0 ? m.suddenDeath : 0;
      if (Waves && Waves.suddenDeath) { Waves.suddenDeath(suddenNow, suddenAll); }
    },
    'overview.waves': function (m) {
      if (Waves) { Waves.waves(m); }
    },
    'overview.key': function (m) {
      if (Overview) { Overview.key(m); }
    },
    'overview.layout': function (m) {
      if (Overview) { Overview.layout(m); }
      if (Boards) { Boards.layout(m.panes); }
    },
    'playback.bar': function (m) {
      if (!Playbar && window.ProLeakPlaybar) {
        Playbar = ProLeakPlaybar.create(window.document, send);
        if (P.view) { Playbar.view(P.view); }
      }
      if (Playbar) { Playbar.set(m); }
      // Once for each replay started: the interface as its setting has it.
      if (HudChat && m.show && m.game && typeof m.hide_interface === 'boolean' && m.game !== startedGame) {
        startedGame = m.game;
        HudChat.start(m.hide_interface);
      }
      if (Overview && m.show) { Overview.widest(m.widest || null, m.empty || null); }
      suddenAll = m.show && m.suddenDeaths >= 0 ? m.suddenDeaths : null;
      if (Waves && Waves.suddenDeath) { Waves.suddenDeath(suddenNow, suddenAll); }
      // A replay's HUD from the start: the bar is away until the match shows, the replay is not.
      replayClass(!!m.show || !!m.replay);
    },
    'logo.loading': function (m) {
      servedLoading = !!m.show;
      if (servedLoading) { noGuildWar(); }
      if (!Logo) { return; }
      if (m.show) { Logo.show('loading'); } else { Logo.hide('loading'); }
    },
    'loading': function (m) {
      if (!Loading && window.ProLeakLoading) {
        Loading = ProLeakLoading.create(function () { engine.trigger.apply(engine, arguments); },
          function () { return window.globalState; }, window.createCancelMenu);
      }
      if (Loading) { Loading.set(m); }
    },
    'board.set': function (m) { if (Boards) { Boards.set(m); } },
    'board.remove': function (m) { if (Boards) { Boards.remove(m); } },
    'waves.set': function (m) { if (Waves) { Waves.set(m); } },
    'waves.debug': function (m) {
      if (m.id !== 'core/waves') { return; }
      if (Waves) { Waves.debug(!!m.on, !!m.locked); }
      if (Hud) { Hud.debug(m); }
      if (BarPicker) { BarPicker.debug(!!m.on); }
    },
    'waves.looks': function (m) { if (Waves && m.id === 'core/waves') { Waves.looks(m); } },
    'waves.vote': function (m) { if (Waves && m.id === 'core/waves') { Waves.vote(m); } },
    'hud.king_bar': function (m) { if (Hud) { Hud.kingBar(m); } },
    'hud.buttons': function (m) { if (Hud) { Hud.buttons(m); } },
    'hud.objectives': function (m) { if (Hud) { Hud.objectives(m); } },
    'hud.hide': function (m) { if (Hud) { Hud.hide(m); } },
    'hud.screen': function (m) { if (Hud) { Hud.screen(m); } },
    'hud.ready': function (m) { if (Hud) { Hud.ready(m); } },
    'hud.cooldowns': function (m) { if (Hud && m.id === 'core/cooldowns') { Hud.cooldowns(m); } },
    'hud.unit_spells': function (m) { if (Hud && m.id === 'core/unit_spells') { Hud.unitSpells(m); } },
    'hud.continuous': function (m) { if (Hud && m.id === 'core/continuous') { Hud.continuous(); } },
    'hud.announce': function (m) { if (Hud) { Hud.announce(m); } },
    'hud.image_popup': function (m) { if (Hud) { Hud.imagePopup(m); } },
    'hud.left': function () {
      if (Hud) { Hud.left(); }
      if (BarPicker) { BarPicker.debug(false); }
    },
    'bar.units': function (m) { if (BarPicker && m.id === 'core/bar') { BarPicker.units(m); } },
    'bar.tip': function (m) { if (BarPicker && m.id === 'core/bar') { BarPicker.tip(m); } },
    'bar.close': function (m) { if (BarPicker && m.id === 'core/bar') { BarPicker.close(); } },
    'hud.end_line': function (m) { if (Hud) { Hud.endLine(m); } },
    'hud.end_banner': function (m) { if (Hud) { Hud.endBanner(m); } },
    'menu.go': function (m) { if (Navigate) { Navigate.go(m); } },
    'tooltip.extend': function (m) { if (Tooltips) { Tooltips.extend(m); } },
    'tooltip.detailed': function (m) { if (Tooltips && m.id === 'core/tooltip') { Tooltips.detailed(m); } },
    'panel.set': function (m) { ProLeakPanels.set(m, send); },
    'panel.remove': function (m) { ProLeakPanels.remove(m.id); },
    'panel.send': function (m) { ProLeakPanels.deliver(m.id, m.evt, m.data); },
    'script.load': function (m) { ProLeakPanels.loadScript(m, send); },
    'script.unload': function (m) { ProLeakPanels.unloadScript(m.id); },
  };

  ops['history.recordings'] = function (m) { if (History) { History.set(m); } };
  ops['stickers.donors'] = function (m) { if (Stickers) { Stickers.donors(m.donors); } };
  ops['gamemenu.backdrop'] = function (m) { if (GameMenu) { GameMenu.opacity(m.opacity); } };
  // Only the core speaks for the lobby: a plugin's message of the same name is ignored.
  ops['lobby.party'] = function (m) {
    if (m.id !== 'core/party') { return; }
    if (LobbyGame) { LobbyGame.set(m); }
    if (Party && Party.set(m) && LockedViews[P.view]) { engine.trigger('loadView', P.view); }
  };
  // React draws the party bar again on its own: the lobby's label follows every redraw.
  if (Party && window.MutationObserver) {
    var marking = false;
    new MutationObserver(function () {
      if (marking || !Party.active()) { return; }
      marking = true;
      setTimeout(function () { marking = false; Party.mark(); }, 50);
    }).observe(window.document.body, { childList: true, subtree: true });
  }

  // The match history page tells its rows whose history it shows through these two bindings,
  // which it assigns again each time it mounts: ProLeak hears every assignment's calls.
  function hearProfile(name, idOf) {
    var holder = window.bindings;
    if (!holder || !History) { return; }
    var current = holder[name];
    function heard(fn) {
      return function () {
        var r = fn.apply(this, arguments);
        try { History.show(idOf(arguments[0])); setTimeout(History.decorate, 0); } catch (e) { /* the page goes on */ }
        return r;
      };
    }
    try {
      Object.defineProperty(holder, name, {
        configurable: true,
        get: function () { return current; },
        set: function (fn) { current = typeof fn === 'function' ? heard(fn) : fn; },
      });
      if (typeof current === 'function') { current = heard(current); }
    } catch (e) { /* left as the game made it */ }
  }
  hearProfile('refreshMatchHistory', function (profile) { return profile && profile.playFabId; });
  hearProfile('forceSetProfilePlayFabId', function (id) { return id; });
  // React draws the rows again on its own; the buttons follow every redraw.
  if (History && window.MutationObserver) {
    var due = false;
    new MutationObserver(function () {
      if (due) { return; }
      due = true;
      setTimeout(function () { due = false; History.decorate(); }, 50);
    }).observe(window.document.body, { childList: true, subtree: true });
  }

  // A game ProLeak serves (a local game, a replay) is never a Guild War match: its loading
  // screen keeps the game's Guild War line off, whatever the game was told before.
  var servedLoading = false;
  function noGuildWar() { if (window.globalState) { globalState.guildWarActive = false; } }
  engine.on('refreshGuildWarActive', function () { if (servedLoading) { noGuildWar(); } });

  engine.on('proleak', function (json) {
    var m;
    try { m = JSON.parse(json); } catch (e) { return; }
    var fn = ops[m.op];
    if (fn) { try { fn(m); } catch (e) { console.log('ProLeak UI: ' + m.op + ': ' + e); } }
  });

  engine.on('loadView', function (v) {
    v = String(v).toLowerCase();
    var was = P.view;
    P.view = v;
    if (Playbar) { Playbar.view(v); }
    if (GameMenu) { GameMenu.view(v); }
    if (Hud) { Hud.view(v); }
    if (v === 'training' && was !== 'training') { send({ op: 'modes.want', id: 'core/modes' }); }
    if (v === 'credits' && P.opening) {
      if (P.open && P.open !== P.opening) { close(); }
      P.open = P.opening;
      if (Logo && P.open === LogoPage) { Logo.show('mods'); }
      return;
    }
    close();
    P.back = {};
  });

  // The game's frame mounts a page in a hidden tab, then shows the tab (TabbedView selects its
  // first tab once mounted) and keeps the same content, which React does not draw again: the
  // page's lists measured a hidden tab. Once the tab shows, the page draws again and measures.
  engine.on('activateSubmenu', function (menuId, active) {
    if (active && (P.open || P.opening)) { setTimeout(draw, 0); }
  });

  var gameTitle = window.getLocalizedMenuTitle;
  if (typeof gameTitle === 'function') {
    window.getLocalizedMenuTitle = function (view) {
      var id = P.opening || P.open;
      if (id && P.pages[id] && String(view).toLowerCase() === 'credits') { return P.pages[id].title; }
      return gameTitle.apply(this, arguments);
    };
  }

  // The game opens the last end screen only with a saved game id, which ProLeak leaves blank after
  // its own games: ProLeak hears the button too and opens the end screen it keeps.
  var gameCall = engine.call;
  engine.call = function (name) {
    if (name === 'OnTryShowPostGameStats') { send({ op: 'postgame.reopen' }); }
    // In a ProLeak lobby, the party bar's calls act on the lobby.
    if (Party && Party.call(name, Array.prototype.slice.call(arguments, 1))) { return undefined; }
    return gameCall.apply(engine, arguments);
  };
  var gameTrigger = engine.trigger;
  engine.trigger = function (name) {
    if (Party && Party.trigger(name)) { return undefined; }
    return gameTrigger.apply(engine, arguments);
  };

  // The game's options go back without asking when nothing was changed.
  if (window.ProLeakOptionsBack) { ProLeakOptionsBack.install(window, engine); }
  // The game's settings sliders stop once their page closes.
  if (window.ProLeakSliders) { ProLeakSliders.install(window); }
  wrapCards('getTrainingPlayMenu');
  wrapLocked('getPlayMenu');
  wrapLocked('getBotsPlayMenu');
  wrapLocked('getCampaignsMenu');
  // The card screens' menu keeps the game's regular layout once ProLeak's cards are on it.
  if (window.ProLeakCards && window.BillboardMenu) {
    window.BillboardMenu = ProLeakCards.menuClass(React, window.BillboardMenu, function () {
      return { BillboardMenuButton: window.BillboardMenuButton, StandardMenuButton: window.StandardMenuButton,
        back: typeof window.loc === 'function' ? window.loc('back', 'Back') : 'Back' };
    });
  }
  wrap('getLauncherMenu', 'main');
  wrap('getInGameMenu', 'game');
  send({ op: 'ready' });
}());
