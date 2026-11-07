// Plugins' additions to the game's own HUD, in the game's own looks: a thin bar under a king's
// life bar (each side's, one per plugin), buttons under the top bar's pause button (the look of
// the replay's wave buttons), parts of the HUD hidden while a plugin asks (the Ready button, the
// bottom bar's fighter buttons), and a button on a game screen (the weekly challenge's). A click
// on a button goes back to its plugin as hud.click. Each time the game draws its top bar again,
// the bars and buttons are put back where they belong. Leaving the game takes the bars, the
// buttons and the hidden parts away; the screens' buttons stay.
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

    function placeButtons() {
      var masthead = doc.getElementById('Masthead');
      if (box && masthead && box.parentNode !== masthead) { masthead.appendChild(box); }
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

    function look() {
      placeBars();
      placeButtons();
    }

    if (redraw) { redraw.after(['Masthead', 'Kings', 'Wave'], look); }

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

    function left() {
      Object.keys(bars).forEach(function (id) {
        var b = bars[id];
        if (b.outer && b.outer.parentNode) { b.outer.parentNode.removeChild(b.outer); }
      });
      bars = {};
      buttons = {};
      hidden = {};
      drawButtons();
      drawHidden();
    }

    return { kingBar: kingBarSet, buttons: buttonsSet, hide: hideSet, screen: screenSet, look: look, left: left };
  }

  return { create: create, Parts: Object.keys(Parts), Screens: Object.keys(Screens) };
})();

if (typeof module !== 'undefined') { module.exports = ProLeakHud; }
