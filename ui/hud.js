// Plugins' additions to the game's own HUD, in the game's own looks: a thin bar under a king's
// life bar (each side's, one per plugin), buttons under the top bar's pause button (the look of
// the replay's wave buttons), parts of the HUD hidden while a plugin asks (the Ready button, the
// bottom bar's fighter buttons), a button on a game screen (the weekly challenge's), lines and
// buttons in the game's Objectives panel after its own, and the game's own Ready button. The
// game's debug links stand in a row under the top bar, above the Ready button, and the plugins'
// buttons under them. A click on a button goes back to its plugin as hud.click. Each time the game
// draws its top bar or its Objectives panel again, the bars, buttons and objectives are put back
// where they belong. Leaving the game takes the bars, the buttons, the objectives and the hidden
// parts away; the screens' buttons stay.
var ProLeakHud = (function () {
  'use strict';
  var ButtonsId = 'proleak-hud-buttons';
  var Gold = 'hud/img/hudv2/lifebar_gold.png';
  // The HUD parts a plugin may hide, and the rule that hides each however often the game draws it.
  var Parts = {
    ready_button: '#ReadyButton { visibility: hidden !important; pointer-events: none !important; }',
    fighter_buttons: '#DashboardWindow ul { visibility: hidden !important; }',
  };
  // The game screens a plugin may add a button to, by the game's view class.
  var Screens = { weekly_challenge: 'WeeklyChallengeView' };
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
    var bars = {};      // id -> { side, value, image, outer, fill }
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

    function kingBar(side) {
      var cover = doc.getElementById(side === 'west' ? 'LeftKingGlowCover' : 'RightKingGlowCover');
      return cover && cover.parentNode && cover.parentNode.querySelector ? cover.parentNode.querySelector('.progress-container') : null;
    }

    function makeBar(b) {
      b.outer = doc.createElement('div');
      b.outer.style.cssText = 'position: absolute; height: 6px; background: rgba(0, 0, 0, 0.6); border-radius: 2px;'
        + ' pointer-events: none; overflow: hidden;';
      b.fill = doc.createElement('div');
      b.fill.style.cssText = 'position: absolute; top: 0; bottom: 0; background-size: 100% 100%;'
        + (b.side === 'west' ? ' right: 0;' : ' left: 0;');
      b.outer.appendChild(b.fill);
    }

    // Like the kings' bars, the west one empties from the left and the east one from the right;
    // a second plugin's bar of the same side goes under the first.
    function placeBars() {
      var below = { west: 0, east: 0 };
      Object.keys(bars).sort().forEach(function (id) {
        var b = bars[id];
        var under = kingBar(b.side);
        var at = under ? under.getBoundingClientRect() : null;
        if (!at || at.width === 0) {
          if (b.outer) { b.outer.style.display = 'none'; }
          return;
        }
        if (!b.outer) { makeBar(b); }
        if (b.outer.parentNode !== under.parentNode) { under.parentNode.appendChild(b.outer); }
        b.outer.style.display = '';
        var host = (b.outer.offsetParent || doc.body).getBoundingClientRect();
        b.outer.style.left = (at.left - host.left) + 'px';
        // Up against the king's bar, clear of the King upgrades under it.
        b.outer.style.top = (at.bottom - 4 + 7 * below[b.side] - host.top) + 'px';
        b.outer.style.width = at.width + 'px';
        b.fill.style.backgroundImage = 'url("' + b.image + '")';
        b.fill.style.width = (100 * Math.max(0, Math.min(1, b.value))) + '%';
        below[b.side] += 1;
      });
    }

    // The game's debug links (Start, Clear, Lock and the rest), which it draws left of the top bar
    // while its debug mode is on: the top bar's child whose first child is one of them.
    function debugRow(masthead) {
      var kids = masthead.children || [];
      for (var i = 0; i < kids.length; i++) {
        var first = kids[i].children && kids[i].children[0];
        if (kids[i] !== box && first && first.className && String(first.className).indexOf('debug-link') >= 0) { return kids[i]; }
      }
      return null;
    }

    // The debug links go in a row under the top bar, above the Ready button, and the plugins'
    // buttons under them.
    function placeButtons() {
      var masthead = doc.getElementById('Masthead');
      if (!masthead) { return; }
      var row = debugRow(masthead);
      if (row) {
        row.style.left = '50%';
        row.style.top = '100%';
        row.style.transform = 'translateX(-50%)';
        row.style.marginTop = '2px';
        row.style.whiteSpace = 'nowrap';
        row.style.textAlign = 'center';
        var links = row.children || [];
        for (var i = 0; i < links.length; i++) { links[i].style.display = 'inline-block'; }
      }
      if (!box) { return; }
      if (box.parentNode !== masthead) { masthead.appendChild(box); }
      box.style.marginTop = (row ? row.getBoundingClientRect().height + 4 : 2) + 'px';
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

    function drawHidden() {
      var css = [];
      Object.keys(Parts).forEach(function (part) {
        var on = Object.keys(hidden).some(function (id) { return hidden[id].indexOf(part) >= 0; });
        if (on) { css.push(Parts[part]); }
      });
      if (css.length === 0) {
        if (rule && rule.parentNode) { rule.parentNode.removeChild(rule); }
        rule = null;
        return;
      }
      if (!rule) {
        rule = doc.createElement('style');
        (doc.head || doc.body).appendChild(rule);
      }
      rule.textContent = css.join('\n');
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
      if (readyHolder() === null || !view || !view.state || (view.state.enabled && !view.state.active)) { return; }
      (win.setTimeout || setTimeout)(showReady, 0);
    }

    function look() {
      placeBars();
      placeButtons();
    }

    if (redraw) {
      redraw.after(['Masthead', 'Kings', 'Wave'], look);
      redraw.after(['Objectives'], lookObjectives);
      redraw.after(['ReadyButton'], lookReady);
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
      if (parts.length === 0) { delete hidden[m.id]; } else { hidden[m.id] = parts; }
      drawHidden();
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

    function left() {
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
      var hadReady = readyHolder() !== null;
      ready = {};
      if (hadReady && win.bindings && typeof win.bindings.hideReadyButton === 'function') { win.bindings.hideReadyButton(); }
      drawButtons();
      drawHidden();
    }

    return { kingBar: kingBarSet, buttons: buttonsSet, hide: hideSet, screen: screenSet, objectives: objectivesSet, ready: readySet,
      look: look, left: left };
  }

  return { create: create, Parts: Object.keys(Parts), Screens: Object.keys(Screens) };
})();

if (typeof module !== 'undefined') { module.exports = ProLeakHud; }
