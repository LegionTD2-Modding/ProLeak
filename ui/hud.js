// Plugins' additions to the game's own HUD, in the game's own looks: a thin bar under a king's life
// bar (each side's, one per plugin), buttons under the top bar's pause button (the look of the
// replay's wave buttons), parts of the HUD hidden while a plugin asks (the Ready button, the bottom
// bar's fighter buttons), a button on a game screen (the weekly challenge's), lines and buttons in
// the game's Objectives panel after its own, and the game's own Ready button. The game's debug
// links stay hidden, unless the debug_controls setting is off: then the game keeps its own debug
// links and none of the tiles below show. While debug mode is on, five tiles stand on the top
// bar's pause button in its place: Start, Clear, Pause, Lock and Help (Pause and Lock toggled while the game is paused or the
// wave locked, each lit while the mouse is on it). Under them the replay's speed slider stands for
// the game's plus and minus, its knob on the game's speed, and the Ready button and the plugins'
// buttons go under it. A click on a plugin's button goes
// back to its plugin as hud.click. Each time the game draws its top bar or its Objectives panel
// again, the bars, buttons and objectives are put back where they belong. Leaving the game takes
// the bars, the buttons, the objectives and the hidden parts away. The screens' buttons stay. A
// mode's cooldowns on unit lines show on the build bar's and upgrade buttons as they count down. In
// continuous play the build bar keeps its build phase look during the fight. A plugin's announcement
// shows in the game's own announcer, its image popup in the popup of the game's unlocked trophies. A mode's unit spells stand on the bottom bar while a fighter that
// takes them is selected. A plugin's end banner takes the place of Victory and Defeat.
var ProLeakHud = (function () {
  'use strict';
  var ButtonsId = 'proleak-hud-buttons';
  var Gold = 'hud/img/hudv2/lifebar_gold.png';
  // The HUD parts a plugin may hide, and the rule that hides each however often the game draws it.
  var Parts = {
    ready_button: '#ReadyButton { visibility: hidden !important; pointer-events: none !important; }',
    fighter_buttons: '#DashboardWindow ul { visibility: hidden !important; }',
    announcements: '',   // the game's calls to its announcer are skipped (hookAnnouncer)
    west_king: '',       // a king's place in the top bar has no name of its own (placeKings)
    east_king: '',
  };
  // The game grays the build bar's and the upgrade buttons out during a fight (.inactive). In
  // continuous play they keep their build phase look: what cannot be paid for stays gray.
  var ContinuousStyle = ['#DashboardWindow', '#LeftboxWindow'].map(function (panel) {
    var icon = panel + '.inactive img.icon';
    return icon + ':not(.grayed-out) { -webkit-filter: none; border-color: #a79b85 #615b4a #615b4a #a79b85 !important; }\n'
      + icon + '.recommended:not(.grayed-out) { border-color: #8ff110 !important; }\n'
      + icon + ':hover { outline: 4px solid #ffcc00; }\n'
      + icon + ':active { outline: 4px solid #fff1ba; }';
  }).join('\n');
  // The announcer's looks: the game's pictures over and under the text.
  var AnnouncerLooks = ['battle', 'defend'];
  // The game screens a plugin may add a button to, by the game's view class.
  var Screens = { weekly_challenge: 'WeeklyChallengeView' };
  // The debug tiles, left to right: Pause and Lock show toggled while the game is paused or
  // its wave locked.
  var SandboxButtons = ['start', 'clear', 'pause', 'lock', 'help'];
  var SandboxButtonsId = 'proleak-sandbox-buttons';
  var EndLineId = 'proleak-end-line';
  var UnitSpellsId = 'proleak-unit-spells';
  // How far around a king bar the mouse still counts as on it, in px.
  var BarReach = 5;
  // The bottom bar's six places, in px at UI scale 1: the first one's left, the step between two, and
  // where the first one stands in the bar's window. The game puts a selected fighter's upgrades from the first and its sale at the last.
  var Places = 6;
  var FirstPlace = 24;
  var PlaceStep = 71;
  var RowLeft = 22;
  var RowTop = 70;
  // Every look of the debug tiles (proleak.css), each with its hover look: loaded out of sight
  // as the page opens, so the first game draws them at once.
  var SandboxLooks = ['start', 'clear', 'pause', 'pause-on', 'unlock', 'lock', 'help'];
  var SandboxTilesId = 'proleak-sandbox-tiles';
  // Where the game draws its pause button at its smallest UI scale, while it has not drawn it yet:
  // its height in px, and how far its bottom stands under the Wave view's.
  var PauseHeight = 19;
  var PauseBelow = 3;
  var SandboxSpeedId = 'proleak-sandbox-speed';
  // The game's debug links stay hidden, whenever the game draws them.
  var LinksStyle = '#Masthead .debug-link { display: none !important; }';
  // While debug mode is on the pause button gives way to the tiles. It keeps its place, unseen:
  // the tiles stand on it.
  var SandboxStyle = '#Masthead .Wave img.pause { visibility: hidden !important; pointer-events: none !important; }';
  // The speed slider (speed.js).
  var Speed = typeof ProLeakSpeed !== 'undefined' ? ProLeakSpeed : require('./speed.js');
  // A plugin's objective button runs this action, followed by its id and key as JSON; the
  // panel's line and button are told apart by their total (-1 a line, -2 a button).
  var Action = 'proleak:';
  var Line = -1;
  var Button = -2;

  function escapeHtml(text) {
    return String(text).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
  }

  // send(message) reaches ProLeak; redraw is a ProLeakRedraw.
  function create(doc, win, send, redraw) {
    // The game's log keeps the page's console.
    function log(line) {
      if (win.console && win.console.log) { win.console.log(line); }
    }
    var bars = {};      // id -> { side, value, image, tipText, outer, fill, tip }
    var endLines = {};  // id -> the plugin's line under the end screen's title
    var buttons = {};   // id -> [{ key, label }]
    var hidden = {};    // id -> [part]
    var screens = {};   // id -> { screen, label }
    var box = null;
    var rule = null;
    var patched = {};   // screen -> the view's own render
    var objectives = {};      // id -> [{ key, text, button }]
    var gameObjectives = [];  // the game's own list, as it last sent it
    var objectivesHooked = false;
    var ready = {};           // id -> the text over the Ready button
    var continuous = false;   // waves come on a timer: players build during the fight
    var announcer = null;     // the game's own announcer functions, once its HUD is drawn
    var announced = null;     // the id of the plugin's announcement now shown
    var announceTimer = null;
    var spellsAlone = false;  // a teammate's fighter is selected: its spells replace the build buttons
    var sandboxShown = false; // the debug tiles stand on the pause button
    // The game's debug mode, as ProLeak last told it, and whether ProLeak's debug controls stand in
    // for the game's own (the debug_controls setting).
    var debug = { locked: false, paused: false, rate: 1, rates: [], sandbox: false, controls: true };
    var sandboxButtons = null;
    var sandboxToggles = {};  // name -> the Pause and Lock buttons, drawn toggled or not
    var sandboxSpeed = null;
    var shownNotch = null;    // the rates and notch the slider was drawn with
    var slider = Speed.create(doc, function (rate) {
      if (rate !== debug.rates[Speed.nearest(debug.rates, debug.rate)]) { send({ op: 'waves.cheat', id: 'core/waves', rate: rate }); }
    });
    if (doc.addEventListener) {
      doc.addEventListener('mousemove', function (e) { slider.move(e); });
      doc.addEventListener('mouseup', function () { slider.release(); });
    }

    // A king's part of the top bar: portrait, life bar, King upgrades and tooltip.
    function kingPart(side) {
      var cover = doc.getElementById(side === 'west' ? 'LeftKingGlowCover' : 'RightKingGlowCover');
      return cover ? cover.parentNode : null;
    }

    function kingBar(side) {
      var part = kingPart(side);
      return part && part.querySelector ? part.querySelector('.progress-container') : null;
    }

    function placeKings() {
      ['west', 'east'].forEach(function (side) {
        var part = kingPart(side);
        var shown = hides(side + '_king') ? 'none' : '';
        if (part && part.style && (part.style.display || '') !== shown) { part.style.display = shown; }
      });
    }

    function makeBar(b) {
      b.outer = doc.createElement('div');
      b.outer.style.cssText = 'position: absolute; pointer-events: none;';
      b.line = doc.createElement('div');
      b.line.style.cssText = 'position: absolute; left: 0; right: 0; height: 6px; background: rgba(0, 0, 0, 0.6); border-radius: 2px;';
      b.outer.appendChild(b.line);
      b.fill = doc.createElement('div');
      b.fill.style.cssText = 'position: absolute; top: 0; bottom: 0; background-size: 100% 100%; border-radius: 2px;'
        + (b.side === 'west' ? ' right: 0;' : ' left: 0;');
      b.line.appendChild(b.fill);
    }

    // The bar's tooltip, in the game's own look, shown below it on hover.
    function tipBar(b) {
      if (b.tipText) {
        if (!b.tip) {
          b.tip = doc.createElement('span');
          b.tip.className = 'tooltiptext';
          b.outer.appendChild(b.tip);
        }
        b.tip.textContent = b.tipText;
      } else if (!b.tipText && b.tip) {
        b.outer.removeChild(b.tip);
        b.tip = null;
      }
      b.outer.className = b.tip ? 'simple-tooltip tab-tooltip-below' : '';
      b.outer.style.pointerEvents = b.tip ? 'auto' : 'none';
    }

    // Like the kings' bars, the west one empties from the left and the east one from the right;
    // a second plugin's bar of the same side goes under the first. The bars stand in the top bar, over
    // the king's part and outside it: the mouse on one, or on the few pixels around it, has left the
    // king for the game, so only the bar's tooltip shows.
    function placeBars() {
      var below = { west: 0, east: 0 };
      var ids = Object.keys(bars).sort();
      ids.forEach(function (id, i) {
        var b = bars[id];
        var under = kingBar(b.side);
        var at = under ? under.getBoundingClientRect() : null;
        if (!at || at.width === 0 || !doc.getElementById('Masthead')) {
          if (b.outer) { b.outer.style.display = 'none'; }
          return;
        }
        if (!b.outer) { makeBar(b); }
        var masthead = doc.getElementById('Masthead');
        if (b.outer.parentNode !== masthead) { masthead.appendChild(b.outer); }
        b.outer.style.display = '';
        var host = (b.outer.offsetParent || doc.body).getBoundingClientRect();
        b.outer.style.left = (at.left - host.left) + 'px';
        // Up against the king's bar, clear of the King upgrades under it.
        var last = !ids.slice(i + 1).some(function (next) { return bars[next].side === b.side; });
        var above = below[b.side] === 0 ? BarReach : 0;
        b.outer.style.top = (at.bottom - 4 + 7 * below[b.side] - above - host.top) + 'px';
        b.outer.style.height = (above + (last ? 6 + BarReach : 7)) + 'px';
        b.line.style.top = above + 'px';
        b.outer.style.width = at.width + 'px';
        b.fill.style.backgroundImage = 'url("' + b.image + '")';
        b.fill.style.width = (100 * Math.max(0, Math.min(1, b.value))) + '%';
        tipBar(b);
        below[b.side] += 1;
      });
    }

    // The game's debug links (Start, Clear, Lock and the rest), which its Wave view draws left of
    // the top bar while its debug mode is on: the element in the top bar, its views' roots
    // included, whose first child is one of them.
    function debugRow(masthead, depth) {
      var kids = masthead.children || [];
      for (var i = 0; i < kids.length; i++) {
        if (kids[i] === box) { continue; }
        var first = kids[i].children && kids[i].children[0];
        if (first && first.className && String(first.className).indexOf('debug-link') >= 0) { return kids[i]; }
        var deeper = (depth || 0) < 1 ? debugRow(kids[i], (depth || 0) + 1) : null;
        if (deeper) { return deeper; }
      }
      return null;
    }

    // The plugins' buttons go under the top bar, or under the speed slider while debug mode is on.
    // The game's debug links stay hidden (the tiles stand on the pause button in their place) unless
    // ProLeak's debug controls are off, when the game shows them as its own.
    function placeButtons() {
      var masthead = doc.getElementById('Masthead');
      if (!masthead) { return; }
      var row = debugRow(masthead);
      var sandbox = debug.sandbox;
      if (row) { row.style.display = debug.controls ? 'none' : ''; }
      var wave = sandbox && doc.querySelector ? doc.querySelector('#Masthead .Wave') : null;
      if (sandbox !== sandboxShown) {
        sandboxShown = sandbox;
        log('ProLeak debug tiles: ' + (sandbox ? (wave ? 'shown' : 'no top bar wave view') : 'hidden'));
      }
      placeSandbox(wave, masthead);
      placeReady();
      if (!box) { return; }
      if (box.parentNode !== masthead) { masthead.appendChild(box); }
      var below = 2;
      if (sandboxSpeed) {
        below = Math.max(2, sandboxSpeed.getBoundingClientRect().bottom - masthead.getBoundingClientRect().bottom + 2);
      }
      box.style.marginTop = below + 'px';
    }

    function drop(node) {
      if (node && node.parentNode) { node.parentNode.removeChild(node); }
      return null;
    }

    function sandboxClass(name) {
      var look = name;
      if (name === 'lock') { look = debug.locked ? 'lock' : 'unlock'; }
      if (name === 'pause') { look = debug.paused ? 'pause-on' : 'pause'; }
      return 'proleak-sandbox-button proleak-sandbox-' + look;
    }

    // Each tile at the size of the game's pause button, the gaps growing with it.
    function sizeSandbox(width, height) {
      var w = Math.round(width) + 'px';
      var h = Math.round(height) + 'px';
      var gap = Math.round(3 * width / 20) + 'px';
      sandboxButtons.style.height = h;
      var tiles = sandboxButtons.children || [];
      for (var i = 0; i < tiles.length; i++) {
        var st = tiles[i].style;
        if (st.width === w && st.height === h) { continue; }
        st.width = w;
        st.height = h;
        st.backgroundSize = w + ' ' + h;
        st.marginLeft = gap;
        st.marginRight = gap;
      }
    }

    // A press: Pause is the game's own pause button, the others its debug commands, sent through
    // ProLeak so the chat stays clear of them.
    function pressSandbox(name) {
      if (name === 'pause') {
        if (win.engine && typeof win.engine.call === 'function') { win.engine.call('OnTogglePauseGame'); }
      } else if (name === 'lock') {
        send({ op: 'waves.cheat', id: 'core/waves', lock: true });
      } else {
        send({ op: 'waves.cheat', id: 'core/waves', command: name });
      }
    }

    // The Sandbox's buttons, centred on the top bar's pause button in place of it. The row stands in
    // the top bar, outside the game's Wave view, so the mouse on it (gaps included) leaves the wave's
    // tooltip shut.
    function drawSandboxButtons() {
      var row = doc.createElement('div');
      row.id = SandboxButtonsId;
      row.className = SandboxButtonsId;
      sandboxToggles = {};
      SandboxButtons.forEach(function (name) {
        var button = doc.createElement('span');
        button.className = sandboxClass(name);
        if (name === 'lock' || name === 'pause') { sandboxToggles[name] = button; }
        button.addEventListener('mousedown', function (e) {
          if (e && e.stopPropagation) { e.stopPropagation(); }
          pressSandbox(name);
        });
        row.appendChild(button);
      });
      return row;
    }

    // The speed slider, drawn again when the game's speed reaches another notch (unless a drag
    // goes on): the knob stays put while the game is paused.
    function drawSandboxSpeed(masthead) {
      var notch = debug.rates.join(',') + '@' + Speed.nearest(debug.rates, debug.rate);
      if (sandboxSpeed && (notch === shownNotch || slider.dragging())) { return; }
      sandboxSpeed = drop(sandboxSpeed);
      shownNotch = notch;
      if (debug.rates.length === 0) { return; }
      sandboxSpeed = doc.createElement('div');
      sandboxSpeed.id = SandboxSpeedId;
      sandboxSpeed.className = SandboxSpeedId;
      sandboxSpeed.appendChild(slider.draw(debug.rates, debug.rate));
      masthead.appendChild(sandboxSpeed);
    }

    function placeSandbox(wave, masthead) {
      if (!wave) {
        sandboxButtons = drop(sandboxButtons);
        sandboxSpeed = drop(sandboxSpeed);
        shownNotch = null;
        return;
      }
      if (!sandboxButtons) { sandboxButtons = drawSandboxButtons(); }
      Object.keys(sandboxToggles).forEach(function (name) {
        if (sandboxToggles[name].className !== sandboxClass(name)) { sandboxToggles[name].className = sandboxClass(name); }
      });
      if (sandboxButtons.parentNode !== masthead) { masthead.appendChild(sandboxButtons); }
      drawSandboxSpeed(masthead);
      if (sandboxSpeed && sandboxSpeed.parentNode !== masthead) { masthead.appendChild(sandboxSpeed); }
      if (!wave.getBoundingClientRect || !masthead.getBoundingClientRect) { return; }
      // On the game's pause button, at its size (it grows with the UI scale), and the slider right
      // under the Wave view.
      var top = masthead.getBoundingClientRect().top;
      var bottom = wave.getBoundingClientRect().bottom - top;
      var pause = wave.querySelector ? wave.querySelector('img.pause') : null;
      var at = pause && pause.getBoundingClientRect ? pause.getBoundingClientRect() : null;
      if (at && at.height > 0) {
        sandboxButtons.style.top = (at.top - top) + 'px';
        sizeSandbox(at.width, at.height);
      } else {
        sandboxButtons.style.top = (bottom + PauseBelow - PauseHeight) + 'px';
      }
      if (sandboxSpeed) { sandboxSpeed.style.top = bottom + 'px'; }
    }

    // The game's Ready button stands under the speed slider while it shows, where the game puts it
    // otherwise.
    function placeReady() {
      var button = doc.getElementById('ReadyButton');
      if (!button || !button.style) { return; }
      var margin = 0;
      if (sandboxSpeed && button.getBoundingClientRect && sandboxSpeed.getBoundingClientRect) {
        var shifted = parseFloat(button.style.marginTop) || 0;
        var top = button.getBoundingClientRect().top - shifted;
        margin = Math.max(0, Math.ceil(sandboxSpeed.getBoundingClientRect().bottom + 2 - top));
      }
      var wanted = margin > 0 ? margin + 'px' : '';
      if (button.style.marginTop !== wanted) { button.style.marginTop = wanted; }
    }

    function drawButtons() {
      if (box && box.parentNode) { box.parentNode.removeChild(box); }
      box = null;
      var ids = Object.keys(buttons).sort();
      if (ids.length === 0) { return; }
      box = doc.createElement('div');
      box.id = ButtonsId;
      box.style.cssText = 'position: absolute; top: 100%; left: 50%; transform: translateX(-50%); margin-top: 2px; z-index: 40; '
        + 'white-space: nowrap; text-align: center; line-height: normal;';
      ids.forEach(function (id) {
        buttons[id].forEach(function (b) {
          var span = doc.createElement('span');
          span.className = 'debug-link';
          span.style.cssText = 'display: inline-block; margin: 2px; padding: 3px 8px; font-size: 13px; line-height: normal; white-space: nowrap;';
          span.textContent = b.label;
          span.addEventListener('mousedown', function (e) {
            if (e && e.stopPropagation) { e.stopPropagation(); }
            send({ op: 'hud.click', id: id, key: b.key });
          });
          box.appendChild(span);
        });
      });
      placeButtons();
    }

    function hides(part) {
      return Object.keys(hidden).some(function (id) { return hidden[id].indexOf(part) >= 0; });
    }

    function drawHidden() {
      var css = debug.controls ? [LinksStyle] : [];
      Object.keys(Parts).forEach(function (part) {
        if (hides(part) && Parts[part]) { css.push(Parts[part]); }
      });
      if (spellsAlone && !hides('fighter_buttons')) { css.push(Parts.fighter_buttons); }
      if (debug.sandbox) { css.push(SandboxStyle); }
      if (continuous) { css.push(ContinuousStyle); }
      if (!rule) {
        rule = doc.createElement('style');
        (doc.head || doc.body).appendChild(rule);
      }
      rule.textContent = css.join('\n');
      placeKings();
    }

    // A screen's view draws the plugins' buttons after its own children, at the bottom middle, as
    // the game's emphasized button (the weekly challenge's Start Challenge, big and yellow).
    function patchScreen(screen) {
      var View = win[Screens[screen]];
      var React = win.React;
      if (patched[screen] || !View || !View.prototype || typeof View.prototype.render !== 'function' || !React) { return; }
      var original = View.prototype.render;
      patched[screen] = original;
      View.prototype.render = function () {
        var shown = original.apply(this, arguments);
        var ids = Object.keys(screens).filter(function (id) { return screens[id].screen === screen; }).sort();
        if (!shown || ids.length === 0) { return shown; }
        var children = React.Children.toArray(shown.props.children);
        ids.forEach(function (id, i) {
          var click = function () { send({ op: 'hud.click', id: id, key: 'screen' }); };
          var label = screens[id].label;
          // The game's button writes its displayName into the page as HTML.
          var button = win.EmphasizedMenuButton
            ? React.createElement(win.EmphasizedMenuButton, { name: label, displayName: escapeHtml(label), behavior: click })
            : React.createElement('div', { className: 'button big em', onMouseDown: click }, label);
          children.push(React.createElement('div', {
            key: 'proleak-screen-' + id,
            className: 'mission-select',
            style: { position: 'absolute', bottom: (4 + 9 * i) + 'vh', left: '50%', transform: 'translateX(-50%)', margin: 0,
              pointerEvents: 'all', zIndex: 10 },
          }, button));
        });
        return React.cloneElement(shown, {}, children);
      };
    }

    function objectiveList() {
      var list = gameObjectives.slice();
      Object.keys(objectives).sort().forEach(function (id) {
        objectives[id].forEach(function (o) {
          list.push({ key: 'proleak/' + id + '/' + o.key, name: escapeHtml(o.text), current: 0, total: o.button ? Button : Line,
            actionString: o.button ? Action + JSON.stringify([id, o.key]) : '' });
        });
      });
      return list;
    }

    function showObjectives() {
      var b = win.bindings;
      if (b && typeof b.refreshObjectives === 'function') { b.refreshObjectives(objectiveList()); }
    }

    // The game's list comes first: each time it sends one, the plugins' items follow it again. A
    // click on a plugin's button goes to the plugin, never to the game. The panel takes its buttons
    // away on a click; a plugin's stay until the plugin changes them.
    function hookObjectives() {
      var engine = win.engine;
      if (objectivesHooked || !engine) { return; }
      objectivesHooked = true;
      if (typeof engine.on === 'function') {
        engine.on('refreshObjectives', function (list) {
          gameObjectives = Array.isArray(list) ? list.filter(function (o) {
            return !(o && typeof o.key === 'string' && o.key.indexOf('proleak/') === 0);
          }) : [];
          if (Object.keys(objectives).length > 0) { showObjectives(); }
        });
      }
      var call = engine.call;
      if (typeof call !== 'function') { return; }
      engine.call = function (name, action) {
        // A press of a plugin's Ready button goes to the plugin, which decides what it starts.
        if ((name === 'OnReady' || name === 'OnReadyCancel') && readyHolder() !== null) {
          send({ op: 'hud.click', id: readyHolder(), key: 'ready' });
          (win.setTimeout || setTimeout)(showReady, 0);
          return undefined;
        }
        if (name !== 'OnClickObjectivesButton' || typeof action !== 'string' || action.indexOf(Action) !== 0) {
          return call.apply(engine, arguments);
        }
        var at = null;
        try { at = JSON.parse(action.slice(Action.length)); } catch (e) { at = null; }
        if (Array.isArray(at) && objectives[at[0]]) { send({ op: 'hud.click', id: String(at[0]), key: String(at[1]) }); }
        (win.setTimeout || setTimeout)(showObjectives, 0);
        return undefined;
      };
    }

    // The panel drawn without the plugins' items (it has just come into the game's HUD) gets them.
    function lookObjectives(view) {
      if (!view || !view.state || !Array.isArray(view.state.objectives) || Object.keys(objectives).length === 0) { return; }
      var shown = view.state.objectives.map(function (o) { return o && o.key; });
      var missing = objectiveList().some(function (o) { return shown.indexOf(o.key) < 0; });
      if (missing) { showObjectives(); }
    }

    // The plugin whose id sorts first holds the Ready button.
    function readyHolder() {
      var ids = Object.keys(ready).sort();
      return ids.length > 0 ? ids[0] : null;
    }

    // The game's Ready button, standing and unpressed, with the holder's text over it and a count
    // of one player.
    function showReady() {
      var b = win.bindings;
      var id = readyHolder();
      if (!b || id === null) { return; }
      if (typeof b.showReadyButton === 'function') { b.showReadyButton(escapeHtml(ready[id])); }
      if (typeof b.updateReadyPlayers === 'function') { b.updateReadyPlayers({ message: '', active: false, readyPlayers: 0, totalPlayers: 1 }); }
    }

    // The button the game took away, or drew before it could take the plugin's text, stands again.
    function lookReady(view) {
      placeReady();
      if (readyHolder() === null || !view || !view.state || (view.state.enabled && !view.state.active)) { return; }
      (win.setTimeout || setTimeout)(showReady, 0);
    }

    function look() {
      placeKings();
      placeBars();
      placeButtons();
    }

    function preloadSandbox() {
      if (!doc.body || doc.getElementById(SandboxTilesId)) { return; }
      var box = doc.createElement('div');
      box.id = SandboxTilesId;
      box.className = SandboxTilesId;
      SandboxLooks.forEach(function (name) {
        ['', '-hover'].forEach(function (hover) {
          box.appendChild(doc.createElement('img')).setAttribute('src', 'proleak/debug/sandbox-' + name + hover + '.png');
        });
      });
      doc.body.appendChild(box);
    }
    preloadSandbox();
    drawHidden();

    if (redraw) {
      redraw.after(['Masthead', 'Kings', 'Wave'], look);
      redraw.after(['Objectives'], lookObjectives);
      redraw.after(['ReadyButton'], lookReady);
      redraw.after(['PostGameOverview'], function () {
        drawEndLine();
        drawEndBanner();
      });
      redraw.after(['PopupView'], drawEndBanner);
      redraw.after(['Dashboard'], drawUnitSpells);
      redraw.after(['Announcement'], hookAnnouncer);
    }
    hookObjectives();

    function kingBarSet(m) {
      var old = bars[m.id];
      if (typeof m.value !== 'number' || (m.side !== 'west' && m.side !== 'east')) {
        if (old && old.outer && old.outer.parentNode) { old.outer.parentNode.removeChild(old.outer); }
        delete bars[m.id];
      } else {
        var b = old && old.side === m.side ? old : { side: m.side };
        if (old && old !== b && old.outer && old.outer.parentNode) { old.outer.parentNode.removeChild(old.outer); }
        b.value = m.value;
        b.image = typeof m.image === 'string' && m.image ? m.image : Gold;
        b.tipText = typeof m.tooltip === 'string' && m.tooltip ? m.tooltip : null;
        bars[m.id] = b;
      }
      placeBars();
    }

    function buttonsSet(m) {
      var list = Array.isArray(m.buttons) ? m.buttons.filter(function (b) { return b && typeof b.key === 'string' && typeof b.label === 'string'; }) : [];
      if (list.length === 0) { delete buttons[m.id]; } else { buttons[m.id] = list; }
      drawButtons();
    }

    function hideSet(m) {
      var parts = Array.isArray(m.parts) ? m.parts.filter(function (p) { return Object.prototype.hasOwnProperty.call(Parts, p); }) : [];
      var shown = !hides('announcements');
      if (parts.length === 0) { delete hidden[m.id]; } else { hidden[m.id] = parts; }
      // The game's announcement now on screen goes too: its own end is skipped from here on.
      if (shown && hides('announcements') && announced === null && announcer) { announcer.enabled(false); }
      drawHidden();
      placeBars();
    }

    function screenSet(m) {
      if (!Object.prototype.hasOwnProperty.call(Screens, m.screen) || typeof m.label !== 'string' || !m.label) {
        delete screens[m.id];
        return;
      }
      screens[m.id] = { screen: m.screen, label: m.label };
      patchScreen(m.screen);
    }

    function objectivesSet(m) {
      var list = Array.isArray(m.items) ? m.items.filter(function (o) { return o && typeof o.key === 'string' && typeof o.text === 'string'; })
        .map(function (o) { return { key: o.key, text: o.text, button: o.button === true }; }) : [];
      var had = Object.prototype.hasOwnProperty.call(objectives, m.id);
      if (list.length === 0) { delete objectives[m.id]; } else { objectives[m.id] = list; }
      if (list.length > 0 || had) { showObjectives(); }
    }

    function readySet(m) {
      var had = readyHolder() !== null;
      if (typeof m.text === 'string') { ready[m.id] = m.text; } else { delete ready[m.id]; }
      if (readyHolder() !== null) {
        showReady();
      } else if (had && win.bindings && typeof win.bindings.hideReadyButton === 'function') {
        win.bindings.hideReadyButton();
      }
    }

    // A mode's cooldowns on unit lines (core/cooldowns). Every build bar button of a cooling line,
    // and every upgrade button when the cooldown holds upgrades too, looks as when the gold is short,
    // with the whole seconds left in a ring that loses its arc as they pass. The server reports the time left and its clock's rate
    // (0 while paused), and the HUD counts down from there until the next report.
    var cooldownLines = [];
    var cooldownTimer = null;
    var CooldownClass = 'proleak-cooldown';
    var CoolingClass = 'proleak-cooling';
    var RingShare = 0.8;  // the ring's part of the icon's shorter side
    var RingFallback = 48;

    function clock() {
      return win.performance && typeof win.performance.now === 'function' ? win.performance.now() : Date.now();
    }

    function cooldownsSet(m) {
      var data = null;
      try { data = typeof m.data === 'string' ? JSON.parse(m.data) : null; } catch (e) { data = null; }
      var at = clock();
      var rate = data && typeof data.rate === 'number' && data.rate >= 0 ? data.rate : 1;
      var lines = data && Array.isArray(data.lines) ? data.lines : [];
      cooldownLines = lines.filter(function (l) {
        return l && Array.isArray(l.icons) && typeof l.left === 'number' && l.left > 0;
      }).map(function (l) {
        return {
          icons: l.icons.filter(function (i) { return typeof i === 'string' && i.length > 0; }),
          left: l.left, length: typeof l.length === 'number' && l.length > 0 ? l.length : l.left,
          upgrade: l.upgrade !== false, at: at, rate: rate,
        };
      });
      drawCooldowns();
    }

    function within(n, holder) {
      for (var p = n; p; p = p.parentNode) {
        if (p === holder) { return true; }
      }
      return false;
    }

    function childOf(n, test) {
      var list = n.children || [];
      for (var i = 0; i < list.length; i++) {
        if (test(list[i])) { return list[i]; }
      }
      return null;
    }

    function endsWithIcon(src, icon) {
      return src.length > icon.length && src.slice(-icon.length) === icon && src.charAt(src.length - icon.length - 1) === '/';
    }

    // The ring, whole at a share of 1, losing its arc clockwise from the top. The game draws a canvas
    // at its own size whatever its CSS says, so the canvas is as large as the ring shows.
    function drawRing(canvas, share, size) {
      var ctx = typeof canvas.getContext === 'function' ? canvas.getContext('2d') : null;
      if (!ctx) { return; }
      if (canvas.width !== size) {
        canvas.width = canvas.height = size;
        canvas.style.width = canvas.style.height = size + 'px';
      }
      var middle = size / 2;
      var line = size * 0.1;
      var radius = middle - line;
      var top = -Math.PI / 2;
      function arc(radius, from) {
        ctx.beginPath();
        ctx.arc(middle, middle, radius, from, top + 2 * Math.PI, false);
      }
      ctx.clearRect(0, 0, size, size);
      arc(middle, top);
      ctx.fillStyle = 'rgba(0, 0, 0, 0.6)';
      ctx.fill();
      ctx.lineWidth = line;
      arc(radius, top);
      ctx.strokeStyle = 'rgba(255, 255, 255, 0.15)';
      ctx.stroke();
      arc(radius, top + 2 * Math.PI * (1 - share));
      ctx.strokeStyle = '#ffcc00';
      ctx.stroke();
    }

    function showCooldown(li, cooldown) {
      var shown = childOf(li, function (c) { return c.className === CooldownClass; });
      var cooling = (' ' + li.className + ' ').indexOf(' ' + CoolingClass + ' ') >= 0;
      if (!cooldown) {
        if (shown) { li.removeChild(shown); }
        if (cooling) { li.className = li.className.replace(' ' + CoolingClass, ''); }
        return;
      }
      if (!cooling) { li.className += ' ' + CoolingClass; }
      if (!shown) {
        shown = doc.createElement('div');
        shown.className = CooldownClass;
        var ring = doc.createElement('canvas');
        ring.className = 'proleak-cooldown-ring';
        shown.appendChild(ring);
        var seconds = doc.createElement('div');
        seconds.className = 'proleak-cooldown-seconds';
        shown.appendChild(seconds);
        li.appendChild(shown);
      }
      var img = cooldown.img;
      var size = RingFallback;
      if (img && img.offsetWidth > 0) {
        shown.style.left = img.offsetLeft + 'px';
        shown.style.top = img.offsetTop + 'px';
        shown.style.width = img.offsetWidth + 'px';
        shown.style.height = img.offsetHeight + 'px';
        size = Math.round(Math.min(img.offsetWidth, img.offsetHeight) * RingShare);
        shown.children[0].style.left = Math.round((img.offsetWidth - size) / 2) + 'px';
        shown.children[0].style.top = Math.round((img.offsetHeight - size) / 2) + 'px';
      }
      var share = Math.min(1, cooldown.left / cooldown.line.length);
      drawRing(shown.children[0], share, size);
      shown.children[1].textContent = String(Math.ceil(cooldown.left / 1000));
    }

    function drawCooldowns() {
      var now = clock();
      var live = [];
      cooldownLines.forEach(function (l) {
        var left = l.left - (now - l.at) * l.rate;
        if (left > 0) { live.push({ line: l, left: left }); }
      });
      cooldownLines = live.map(function (c) { return c.line; });
      var bar = doc.getElementById('DashboardWindow');
      var actions = typeof doc.getElementsByClassName === 'function' ? doc.getElementsByClassName('Action') : [];
      for (var i = 0; i < actions.length; i++) {
        var li = actions[i];
        var img = childOf(li, function (c) { return c.tagName === 'IMG'; });
        var src = img && typeof img.src === 'string' ? img.src : '';
        var onBar = bar !== null && within(li, bar);
        var hit = null;
        for (var j = 0; j < live.length && !hit && src; j++) {
          var c = live[j];
          if ((onBar || c.line.upgrade) && c.line.icons.some(function (icon) { return endsWithIcon(src, icon); })) {
            hit = { line: c.line, left: c.left, img: img };
          }
        }
        showCooldown(li, hit);
      }
      if (live.length > 0 && cooldownTimer === null && typeof win.setInterval === 'function') {
        cooldownTimer = win.setInterval(drawCooldowns, 100);
      } else if (live.length === 0 && cooldownTimer !== null) {
        win.clearInterval(cooldownTimer);
        cooldownTimer = null;
      }
    }

    // The announcer's upper picture while a plugin's own stands there, and the game's to put back.
    // The game only sets it again when its look changes.
    var topPicture = null;

    function putTopBack() {
      if (topPicture) { topPicture.img.setAttribute('src', topPicture.src); }
      topPicture = null;
    }

    function putTop(look, picture) {
      var box = doc.getElementById('Announcement');
      var img = box && box.getElementsByTagName ? box.getElementsByTagName('img')[0] : null;
      if (!img) { return; }
      topPicture = { img: img, src: 'hud/img/announcement/' + look + '/top.png' };
      img.setAttribute('src', picture);
    }

    // The game's calls to its announcer pass through here. They are skipped while a plugin hides
    // the announcements or one of a plugin's is shown. The announcer sets its functions again each
    // time it comes into the HUD.
    function hookAnnouncer() {
      var b = win.bindings;
      if (!b || typeof b.refreshAnnouncement !== 'function' || typeof b.refreshAnnouncementEnabled !== 'function'
        || b.refreshAnnouncement.proleak) {
        return;
      }
      var text = b.refreshAnnouncement;
      var enabled = b.refreshAnnouncementEnabled;
      announcer = { text: text, enabled: enabled };
      function passed(fn) {
        return function () {
          return announced !== null || hides('announcements') ? undefined : fn.apply(this, arguments);
        };
      }
      b.refreshAnnouncement = passed(function () {
        putTopBack();
        return text.apply(this, arguments);
      });
      b.refreshAnnouncement.proleak = true;
      b.refreshAnnouncementEnabled = passed(enabled);
    }

    function endAnnouncement() {
      if (announceTimer !== null) { (win.clearTimeout || clearTimeout)(announceTimer); }
      announceTimer = null;
      if (announced !== null && announcer) { announcer.enabled(false); }
      announced = null;
    }

    // A plugin's announcement: the newest one replaces the one shown.
    function announceSet(m) {
      hookAnnouncer();
      if (typeof m.text !== 'string' || !m.text) {
        if (announced === m.id) { endAnnouncement(); }
        return;
      }
      if (!announcer) { return; }
      endAnnouncement();
      announced = m.id;
      var look = AnnouncerLooks.indexOf(m.look) >= 0 ? m.look : AnnouncerLooks[0];
      putTopBack();
      announcer.text(escapeHtml(m.text), look);
      if (typeof m.top === 'string' && m.top) { putTop(look, m.top); }
      announcer.enabled(true);
      announceTimer = (win.setTimeout || setTimeout)(endAnnouncement, (typeof m.seconds === 'number' && m.seconds > 0 ? m.seconds : 3) * 1000);
    }

    // A plugin's image popup: the game's for an unlocked trophy, closed by its Ok button.
    function imagePopupSet(m) {
      if (typeof m.image !== 'string' || !m.image || !win.engine || typeof win.engine.trigger !== 'function') { return; }
      function plain(text) { return typeof text === 'string' ? escapeHtml(text) : ''; }
      win.engine.trigger('showImagePopup', {
        image: '../../' + m.image, title: plain(m.title),
        header: '<span style="color: #ffcc00">' + plain(m.header) + '</span>', description: plain(m.text),
      });
    }

    function continuousSet() {
      continuous = true;
      drawHidden();
    }

    // The plugins' lines under the end screen's title, one each in plugin order, in the look of
    // the game's own subtitle there. They outlast the game (its end screen comes after it) until
    // the next game loads.
    function drawEndLine() {
      var result = doc.querySelector ? doc.querySelector('.postgame-main .gameresult') : null;
      var shown = doc.getElementById(EndLineId);
      var ids = Object.keys(endLines).sort();
      if (shown && (ids.length === 0 || shown.parentNode !== result)) {
        shown.parentNode.removeChild(shown);
        shown = null;
      }
      if (!result || ids.length === 0) { return; }
      if (!shown) {
        shown = doc.createElement('div');
        shown.id = EndLineId;
        shown.className = 'subtitle';
        result.appendChild(shown);
      }
      while (shown.children.length > 0) { shown.removeChild(shown.children[0]); }
      ids.forEach(function (id) {
        var line = doc.createElement('div');
        line.textContent = endLines[id];
        shown.appendChild(line);
      });
    }

    function endLineSet(m) {
      if (typeof m.text === 'string' && m.text) { endLines[m.id] = m.text; } else { delete endLines[m.id]; }
      drawEndLine();
    }

    // The plugins' banners in place of Victory and Defeat, by plugin: the first one shows. The game
    // draws its own again whenever its popup does, and each is dressed again then. A banner taken
    // back leaves the game's as the game next draws it.
    var endBanners = {};

    function headerOf(title) {
      for (var n = title.parentNode, up = 0; n && up < 4; n = n.parentNode, up++) {
        if ((' ' + (n.className || '') + ' ').indexOf(' header ') >= 0) { return n; }
      }
      return null;
    }

    function faded(color, alpha) {
      return 'rgba(' + [1, 3, 5].map(function (i) { return parseInt(color.substr(i, 2), 16); }).join(', ') + ', ' + alpha + ')';
    }

    // A banner's text keeps its line breaks.
    function writeLines(title, text) {
      if (title.style) { title.style.whiteSpace = 'pre-line'; }
      if (title.textContent !== text) { title.textContent = text; }
    }

    function drawEndBanner() {
      var ids = Object.keys(endBanners).sort();
      if (ids.length === 0 || !doc.querySelectorAll) { return; }
      var b = endBanners[ids[0]];
      var titles = doc.querySelectorAll('div.victory, div.defeat');
      for (var i = 0; i < titles.length; i++) {
        var header = headerOf(titles[i]);
        if (!header || !header.style) { continue; }
        // The game's places for its emblem and the glow under it.
        header.style.background = (b.image ? 'url("' + b.image + '") no-repeat, ' : '')
          + 'radial-gradient(ellipse 50% 50% at 50% 50%, ' + faded(b.color, 0.7) + ' 0%, ' + faded(b.color, 0) + ' 100%) no-repeat';
        header.style.backgroundPosition = (b.image ? 'center, ' : '') + 'center 30vh';
        header.style.backgroundSize = (b.image ? '39.0625vw 13.02vw, ' : '') + '39.0625vw 12vh';
        header.style.textShadow = '0 0 20px ' + b.color;
        writeLines(titles[i], b.text);
      }
      var title = doc.querySelector('.postgame-main .gameresult .header');
      if (title) { writeLines(title, b.text); }
    }

    function endBannerSet(m) {
      if (typeof m.text === 'string' && m.text) {
        endBanners[m.id] = { text: m.text, image: typeof m.image === 'string' && m.image ? m.image : null,
          color: /^#[0-9a-fA-F]{6}$/.test(m.color) ? m.color : '#8a4fff' };
      } else {
        delete endBanners[m.id];
      }
      drawEndBanner();
    }

    // The game's view changed: a game loading leaves the last end screen's lines and banner behind.
    function viewSet(view) {
      if (view !== 'loading') { return; }
      endBanners = {};
      if (Object.keys(endLines).length === 0) { return; }
      endLines = {};
      drawEndLine();
    }

    // A mode's unit spells (core/unit_spells): the selected fighter's, on the bottom bar, in the look
    // of the game's action buttons with the price on top. The server says which can be cast. The
    // player's own fighter has its upgrades and its sale there (the game's), and the spells take the
    // last free places. A teammate's has the spells alone, in place of the build buttons. Spells that
    // find no free place stand over the bar.
    var unitSpells = { unit: -1, spells: [] };
    // What the row on the page was drawn from.
    var spellsLook = '';

    function unitSpellsSet(m) {
      var data = null;
      try { data = typeof m.data === 'string' ? JSON.parse(m.data) : null; } catch (e) { data = null; }
      unitSpells = data && typeof data.unit === 'number' && Array.isArray(data.spells) ? data : { unit: -1, spells: [] };
      drawUnitSpells();
    }

    function spellButton(spell, unit) {
      var gray = spell.ready ? '' : ' grayed-out';
      var item = doc.createElement('div');
      item.className = 'proleak-unit-spell';
      item.setAttribute('data-key', spell.key);
      item.innerHTML = '<img class="big icon' + gray + '" src="hud/img/' + escapeHtml(spell.image) + '">'
        + '<div class="proleak-unit-spell-price' + gray + '">' + escapeHtml(spell.gold) + '<img src="hud/img/icons/Gold.png"></div>'
        + '<div class="tooltip above left"><div class="content"><div class="header">' + escapeHtml(spell.title) + '</div>'
        + '<div class="subheader"><img src="hud/img/icons/Gold.png"> ' + escapeHtml(spell.gold) + '</div>'
        + '<div class="text">' + escapeHtml(spell.text) + '</div></div></div>';
      item.addEventListener('mousedown', function (e) {
        if (e && e.stopPropagation) { e.stopPropagation(); }
        if (e && e.button) { return; }
        if (spell.ready) { send({ op: 'hud.spell', id: 'core/unit_spells', key: spell.key, unit: unit }); }
      });
      return item;
    }

    // The scale the game gives its buttons' places (its root font size is rounded).
    function uiScale() {
      return typeof win.getUiScale === 'function' ? win.getUiScale() : 1;
    }

    // The bar's places the game's buttons leave free, from 1.
    function freePlaces(bar) {
      var taken = {};
      var scale = uiScale();
      var actions = typeof doc.getElementsByClassName === 'function' ? doc.getElementsByClassName('Action') : [];
      for (var i = 0; i < actions.length; i++) {
        if (within(actions[i], bar)) { taken[Math.round((parseFloat(actions[i].style.left) / scale - FirstPlace) / PlaceStep) + 1] = true; }
      }
      var free = [];
      for (var n = 1; n <= Places; n++) {
        if (!taken[n]) { free.push(n); }
      }
      return free;
    }

    function spellPlaces(bar) {
      var count = unitSpells.spells.length;
      if (unitSpells.own === false) { return unitSpells.spells.map(function (s, i) { return i + 1; }); }
      var free = freePlaces(bar);
      return free.length >= count ? free.slice(free.length - count) : null;
    }

    function drawUnitSpells() {
      var shown = doc.getElementById(UnitSpellsId);
      var bar = doc.getElementById('DashboardWindow');
      var places = bar && unitSpells.spells.length > 0 ? spellPlaces(bar) : null;
      var alone = unitSpells.spells.length > 0 && unitSpells.own === false;
      if (alone !== spellsAlone) {
        spellsAlone = alone;
        drawHidden();
      }
      var look = JSON.stringify([unitSpells, places, uiScale()]);
      if (shown && bar && shown.parentNode === bar && spellsLook === look) { return; }
      if (shown && shown.parentNode) { shown.parentNode.removeChild(shown); }
      if (!bar || unitSpells.spells.length === 0) { return; }
      var row = doc.createElement('div');
      row.id = UnitSpellsId;
      row.className = places ? '' : 'over';
      if (places) {
        row.style.left = Math.round(RowLeft * uiScale()) + 'px';
        row.style.top = Math.round(RowTop * uiScale()) + 'px';
      }
      spellsLook = look;
      unitSpells.spells.forEach(function (s, i) {
        var button = row.appendChild(spellButton(s, unitSpells.unit));
        if (places) { button.style.left = Math.round(PlaceStep * (places[i] - 1) * uiScale()) + 'px'; }
      });
      bar.appendChild(row);
    }

    function left() {
      if (cooldownLines.length > 0) {
        cooldownLines = [];
        drawCooldowns();
      }
      unitSpells = { unit: -1, spells: [] };
      drawUnitSpells();
      var hadObjectives = Object.keys(objectives).length > 0;
      objectives = {};
      if (hadObjectives) { showObjectives(); }
      Object.keys(bars).forEach(function (id) {
        var b = bars[id];
        if (b.outer && b.outer.parentNode) { b.outer.parentNode.removeChild(b.outer); }
      });
      bars = {};
      buttons = {};
      hidden = {};
      continuous = false;
      endAnnouncement();
      sandboxShown = false;
      debug = { locked: false, rate: 1, rates: [], sandbox: false, controls: true };
      sandboxButtons = drop(sandboxButtons);
      sandboxSpeed = drop(sandboxSpeed);
      shownNotch = null;
      var hadReady = readyHolder() !== null;
      ready = {};
      if (hadReady && win.bindings && typeof win.bindings.hideReadyButton === 'function') { win.bindings.hideReadyButton(); }
      drawButtons();
      drawHidden();
    }

    // The game's debug mode (waves.debug): whether it is on, whether its wave is
    // locked, its speed and the speeds its plus and minus step through. A speed of 0 (paused)
    // leaves the knob where it was.
    function debugSet(m) {
      var on = !!m.on;
      debug.controls = m.controls !== false;
      debug.sandbox = on;
      debug.locked = on && !!m.locked;
      debug.paused = on && m.rate === 0;
      debug.rates = on && Array.isArray(m.rates) ? m.rates.filter(function (r) { return typeof r === 'number' && r > 0; }) : [];
      if (typeof m.rate === 'number' && m.rate > 0) { debug.rate = m.rate; }
      log('ProLeak debug mode: ' + (on ? 'on' : 'off') + (debug.locked ? ', wave locked' : '') + (debug.controls ? '' : ', the game\'s own controls'));
      drawHidden();
      placeButtons();
    }

    return { kingBar: kingBarSet, buttons: buttonsSet, hide: hideSet, screen: screenSet, objectives: objectivesSet, ready: readySet,
      debug: debugSet, cooldowns: cooldownsSet, look: look, left: left, announce: announceSet, continuous: continuousSet, endLine: endLineSet, view: viewSet,
      endBanner: endBannerSet, imagePopup: imagePopupSet, unitSpells: unitSpellsSet };
  }

  return { create: create, Parts: Object.keys(Parts), Screens: Object.keys(Screens) };
})();

if (typeof module !== 'undefined') { module.exports = ProLeakHud; }
